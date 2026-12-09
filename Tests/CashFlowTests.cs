using Application.Handlers.CashFlow;
using Application.Handlers.Orders;
using Domain.Contracts.CashFlow;
using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Services;
using Infrastructure.Commands.Orders;
using Infrastructure.Data;
using Infrastructure.Repository;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public class CashFlowTests
{
    private sealed class StubCurrentUser : ICurrentUserService
    {
        public StubCurrentUser(int accountId) => AccountId = accountId;
        public int AccountId { get; }
        public string Username => "cashflow_tester";
        public string Email => "cashflow@example.com";
        public bool IsAuthenticated => true;
    }

    private static async Task<(DataContext Context, SqliteConnection Connection, Account Account)> CreateDbAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<DataContext>()
            .UseSqlite(connection)
            .Options;

        var context = new DataContext(options);
        await context.Database.MigrateAsync();

        var account = new Account
        {
            Username = "doceria_caixa",
            Email = "caixa@example.com",
            IsActive = true,
            EmailVerified = true
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return (context, connection, account);
    }

    [Fact]
    public async Task CashFlow_Crud_Summary_BulkImport_AndMultiTenancy()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var otherAccount = new Account
        {
            Username = "outra_doceria",
            Email = "outra_cf@example.com",
            IsActive = true,
            EmailVerified = true
        };
        context.Accounts.Add(otherAccount);
        await context.SaveChangesAsync();

        var currentUser = new StubCurrentUser(account.Id);
        var createHandler = new CreateCashFlowEntryHandler(context, currentUser);
        var getHandler = new GetCashFlowEntriesHandler(context, currentUser);
        var updateHandler = new UpdateCashFlowEntryHandler(context, currentUser);
        var deleteHandler = new DeleteCashFlowEntryHandler(context, currentUser);
        var summaryHandler = new GetCashFlowSummaryHandler(context, currentUser);
        var bulkHandler = new BulkImportCashFlowHandler(context, currentUser);

        var otherCreate = new CreateCashFlowEntryHandler(context, new StubCurrentUser(otherAccount.Id));
        await otherCreate.Handle(new SaveCashFlowEntryRequest
        {
            Date = new DateTime(2026, 5, 10),
            Description = "Venda Outra Conta",
            Type = "Entrada",
            Amount = 999m
        }, CancellationToken.None);

        var createIn = await createHandler.Handle(new SaveCashFlowEntryRequest
        {
            Date = new DateTime(2026, 5, 15),
            Description = "Bolo Festa",
            Type = "Entrada",
            Amount = 300m,
            Category = "Encomendas"
        }, CancellationToken.None);
        Assert.True(createIn.IsSuccess);

        var createOut = await createHandler.Handle(new SaveCashFlowEntryRequest
        {
            Date = new DateTime(2026, 5, 16),
            Description = "Compra Embalagens",
            Type = "Saida",
            Amount = 80m,
            Category = "Embalagens"
        }, CancellationToken.None);
        Assert.True(createOut.IsSuccess);

        // Bulk import skips <= 0 and imports valid items
        var bulkRes = await bulkHandler.Handle(new BulkImportCashFlowRequest
        {
            Entries = new List<BulkImportCashFlowItemRequest>
            {
                new() { Date = new DateTime(2026, 6, 2), Description = "Venda Importada", Type = "Entrada", Amount = 200m },
                new() { Date = new DateTime(2026, 6, 3), Description = "Ignorada Zero", Type = "Saida", Amount = 0m }
            }
        }, CancellationToken.None);
        Assert.Equal(1, bulkRes.Data!.ImportedCount);

        // Multi-tenancy: only 3 entries for account
        var listRes = await getHandler.Handle(2026, null, null, null, CancellationToken.None);
        Assert.Equal(3, listRes.Data!.Count);

        // Update & delete
        var updRes = await updateHandler.Handle(createOut.Data, new SaveCashFlowEntryRequest
        {
            Date = new DateTime(2026, 5, 16),
            Description = "Compra Embalagens Atualizada",
            Type = "Saida",
            Amount = 100m,
            Category = "Embalagens"
        }, CancellationToken.None);
        Assert.True(updRes.IsSuccess);

        var summaryRes = await summaryHandler.Handle(2026, CancellationToken.None);
        Assert.Equal(12, summaryRes.Data!.Months.Count);
        Assert.Equal(500m, summaryRes.Data.TotalIncome);
        Assert.Equal(100m, summaryRes.Data.TotalExpense);
        Assert.Equal(400m, summaryRes.Data.TotalBalance);

        var may = summaryRes.Data.Months.First(m => m.Month == 5);
        Assert.Equal(300m, may.Income);
        Assert.Equal(100m, may.Expense);
        Assert.Equal(200m, may.Balance);

        var delRes = await deleteHandler.Handle(createIn.Data, CancellationToken.None);
        Assert.True(delRes.IsSuccess);
    }

    [Fact]
    public async Task Orders_Completed_CreatesCashFlowEntry_AndCancelOrDelete_ReversesIt()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var client = new User
        {
            OwnerId = account.Id,
            Name = "Maria Silva",
            Email = "maria@example.com",
            Phone = "11999999999"
        };
        var recipe = new Recipe
        {
            OwnerId = account.Id,
            Name = "Bolo Brigadeiro",
            Cost = 30m,
            SuggestedPrice = 100m,
            FinalPrice = 100m,
            Yield = 1m
        };
        context.Users.Add(client);
        context.Recipes.Add(recipe);
        await context.SaveChangesAsync();

        var currentUser = new StubCurrentUser(account.Id);
        var orderRepo = new OrderRepository(context, currentUser);
        var createOrder = new CreateOrderHandler(orderRepo);
        var statusHandler = new UpdateOrderStatusHandler(orderRepo);
        var deleteOrder = new DeleteOrderHandler(orderRepo);

        // Pending order does NOT create CashFlowEntry
        var orderRes = await createOrder.Handle(new CreateOrderCommand
        {
            ClientId = client.Id,
            Status = "Pending",
            DeliveryFee = 15m,
            Items = new List<OrderItemInput>
            {
                new() { RecipeId = recipe.Id, Quantity = 2 }
            }
        }, CancellationToken.None);
        Assert.True(orderRes.IsSuccess);
        var orderId = orderRes.Data;
        Assert.Empty(await context.CashFlowEntries.Where(c => c.OrderId == orderId).ToListAsync());

        // Marking Completed creates 1 automatic Entrada (2 * 100 + 15 = 215)
        var completeRes = await statusHandler.Handle(new UpdateOrderStatusCommand { Id = orderId, Status = "Completed" }, CancellationToken.None);
        Assert.True(completeRes.IsSuccess);

        var entry = await context.CashFlowEntries.SingleAsync(c => c.OrderId == orderId);
        Assert.Equal("Pedido", entry.Source);
        Assert.Equal("Entrada", entry.Type);
        Assert.Equal(215m, entry.Amount);
        Assert.Contains("Maria Silva", entry.Description);

        // Manual deletion of order-linked entry is blocked
        var manualDel = await new DeleteCashFlowEntryHandler(context, currentUser).Handle(entry.Id, CancellationToken.None);
        Assert.False(manualDel.IsSuccess);

        // Cancelling order removes automatic CashFlowEntry
        await statusHandler.Handle(new UpdateOrderStatusCommand { Id = orderId, Status = "Cancelled" }, CancellationToken.None);
        Assert.Empty(await context.CashFlowEntries.Where(c => c.OrderId == orderId).ToListAsync());

        // Re-completing and deleting order also removes entry cleanly
        await statusHandler.Handle(new UpdateOrderStatusCommand { Id = orderId, Status = "Completed" }, CancellationToken.None);
        Assert.Single(await context.CashFlowEntries.Where(c => c.OrderId == orderId).ToListAsync());

        await deleteOrder.Handle(new DeleteOrderCommand { Id = orderId }, CancellationToken.None);
        Assert.Empty(await context.CashFlowEntries.Where(c => c.OrderId == orderId).ToListAsync());
    }
}
