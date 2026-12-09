using Application.Handlers.Recipes;
using Domain.Contracts.Common;
using Domain.Entities;
using Domain.Services;
using Infrastructure.Commands.Recipes;
using Infrastructure.Data;
using Infrastructure.Repository;
using Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public class SubRecipeAndCsvTests
{
    private sealed class StubCurrentUser : ICurrentUserService
    {
        public StubCurrentUser(int accountId) => AccountId = accountId;
        public int AccountId { get; }
        public string Username => "tester";
        public string Email => "tester@example.com";
        public bool IsAuthenticated => true;
    }

    private sealed class DummyImageStorage : IImageStorageService
    {
        public Task<ImageUploadResult> UploadImageAsync(
            Stream fileStream,
            string fileName,
            int ownerId,
            CancellationToken cancellationToken = default,
            string folder = "recipes") =>
            Task.FromResult(new ImageUploadResult($"https://example.com/{fileName}", "pub"));

        public Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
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
            Username = "confeitaria_sub",
            Email = "sub@example.com",
            IsActive = true,
            EmailVerified = true
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return (context, connection, account);
    }

    [Fact]
    public async Task SubRecipes_MultiLevelCascade_CycleBlocking_Explosion_UncheckAndDeleteGuard()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var currentUser = new StubCurrentUser(account.Id);
        var productRepo = new ProductRepository(context, currentUser);
        var recipeRepo = new RecipeRepository(context, currentUser, new DummyImageStorage());

        context.GlobalSettings.Add(new GlobalSettings
        {
            OwnerId = account.Id,
            AutoRecalculateRecipeCost = true,
            CompanyProfitPercentage = 50m,
            SalaryProfitPercentage = 50m
        });
        await context.SaveChangesAsync();

        var chocolateId = await productRepo.CreateProduct(new Product
        {
            OwnerId = account.Id,
            Name = "Chocolate Nobre",
            PackageQuantity = 1000,
            Price = 50m,
            Unit = "g"
        }, CancellationToken.None);

        var farinhaId = await productRepo.CreateProduct(new Product
        {
            OwnerId = account.Id,
            Name = "Farinha de Trigo",
            PackageQuantity = 1000,
            Price = 10m,
            Unit = "g"
        }, CancellationToken.None);

        var createHandler = new CreateRecipeHandler(recipeRepo);
        var updateHandler = new UpdateRecipeHandler(recipeRepo);
        var deleteHandler = new DeleteRecipeHandler(recipeRepo);

        // Level 1: Ganache (500g Chocolate = R$ 25.00, 500g)
        var ganacheRes = await createHandler.Handle(new CreateRecipeCommand
        {
            Name = "Ganache Base",
            IsSubRecipe = true,
            Yield = 1m,
            ProfitPercentage = 100m,
            Ingredients = new List<RecipeIngredientInput>
            {
                new() { ProductId = chocolateId, Quantity = 500m }
            }
        }, CancellationToken.None);
        Assert.True(ganacheRes.IsSuccess);
        var ganacheId = ganacheRes.Data;

        // Level 2: Recheio (0.5x Ganache + 100g Chocolate => 12.50 + 5.00 = R$ 17.50, 350g)
        var recheioRes = await createHandler.Handle(new CreateRecipeCommand
        {
            Name = "Recheio Cremoso",
            IsSubRecipe = true,
            Yield = 1m,
            ProfitPercentage = 100m,
            Ingredients = new List<RecipeIngredientInput>
            {
                new() { ProductId = chocolateId, Quantity = 100m }
            },
            SubRecipes = new List<RecipeSubRecipeInput>
            {
                new() { SubRecipeId = ganacheId, Factor = 0.5m }
            }
        }, CancellationToken.None);
        Assert.True(recheioRes.IsSuccess);
        var recheioId = recheioRes.Data;

        // Level 3: Bolo (2x Recheio + 500g Farinha => 35.00 + 5.00 = R$ 40.00, 1200g)
        var boloRes = await createHandler.Handle(new CreateRecipeCommand
        {
            Name = "Bolo Trufado",
            IsSubRecipe = false,
            Yield = 1m,
            ProfitPercentage = 100m,
            Ingredients = new List<RecipeIngredientInput>
            {
                new() { ProductId = farinhaId, Quantity = 500m }
            },
            SubRecipes = new List<RecipeSubRecipeInput>
            {
                new() { SubRecipeId = recheioId, Factor = 2m }
            }
        }, CancellationToken.None);
        Assert.True(boloRes.IsSuccess);
        var boloId = boloRes.Data;

        var boloDto = await recipeRepo.GetRecipeById(boloId, CancellationToken.None);
        Assert.NotNull(boloDto);
        Assert.Equal(40m, boloDto!.Cost);
        Assert.Equal(1200m, boloDto.FinalWeight);

        // Exploded ingredients: Chocolate = 2 * (100 + 0.5 * 500) = 700g; Farinha = 500g
        var explodedChoc = Assert.Single(boloDto.ExplodedIngredients, i => i.ProductId == chocolateId);
        Assert.Equal(700m, explodedChoc.TotalQuantity);
        var explodedFlour = Assert.Single(boloDto.ExplodedIngredients, i => i.ProductId == farinhaId);
        Assert.Equal(500m, explodedFlour.TotalQuantity);

        // Cycle detection: Ganache -> Bolo must be rejected (Bolo -> Recheio -> Ganache -> Bolo)
        var cycleRes = await updateHandler.Handle(new UpdateRecipeCommand
        {
            Id = ganacheId,
            Name = "Ganache Base",
            IsSubRecipe = true,
            Yield = 1m,
            SubRecipes = new List<RecipeSubRecipeInput>
            {
                new() { SubRecipeId = boloId, Factor = 1m }
            }
        }, CancellationToken.None);
        Assert.False(cycleRes.IsSuccess);
        Assert.Contains("circular", cycleRes.Message, StringComparison.OrdinalIgnoreCase);

        // Delete guard: Ganache cannot be deleted while Recheio uses it
        var delGanache = await deleteHandler.Handle(new DeleteRecipeCommand { Id = ganacheId }, CancellationToken.None);
        Assert.False(delGanache.IsSuccess);
        Assert.Contains("Recheio Cremoso", delGanache.Message);

        // Bulk delete also skips Ganache
        var bulkHandler = new BulkDeleteRecipesHandler(context, currentUser, new DummyImageStorage());
        var bulkRes = await bulkHandler.Handle(new BulkDeleteRequest { Ids = new List<int> { ganacheId } }, CancellationToken.None);
        Assert.Equal(0, bulkRes.Data!.DeletedCount);
        Assert.Single(bulkRes.Data.SkippedItems);

        // Unchecking IsSubRecipe on Ganache is allowed and preserves existing link in Recheio
        var uncheckRes = await updateHandler.Handle(new UpdateRecipeCommand
        {
            Id = ganacheId,
            Name = "Ganache Base",
            IsSubRecipe = false,
            Yield = 1m,
            ProfitPercentage = 100m,
            Ingredients = new List<RecipeIngredientInput>
            {
                new() { ProductId = chocolateId, Quantity = 500m }
            }
        }, CancellationToken.None);
        Assert.True(uncheckRes.IsSuccess);

        // Cascade recalculation when Chocolate price doubles (50 -> 100/kg)
        await productRepo.UpdateProduct(new Product
        {
            Id = chocolateId,
            Name = "Chocolate Nobre",
            PackageQuantity = 1000,
            Price = 100m,
            Unit = "g"
        }, CancellationToken.None);

        var boloAfterCascade = await recipeRepo.GetRecipeById(boloId, CancellationToken.None);
        // Ganache: 50.00; Recheio: 0.5*50 + 10 = 35.00; Bolo: 2*35 + 5 = 75.00
        Assert.Equal(75m, boloAfterCascade!.Cost);
        Assert.Equal(boloAfterCascade.SuggestedPrice, boloAfterCascade.FinalPrice);

        var boloHistory = await recipeRepo.GetRecipePriceHistory(boloId, CancellationToken.None);
        Assert.Contains(boloHistory!, h => h.Reason == "Reajuste de Chocolate Nobre" && h.Cost == 75m);
    }

    [Fact]
    public void TolerantCsvParser_HandlesMultiSection_Sanitizes_AndQuarantinesErrors()
    {
        var csv = """
,,
PRODUTOS,,
INGREDIENTES,QTD EMBALAGEM,PREÇO
"NUTELLA ",350,"29,90"
,1,2.79
LEITE CONDENSADO,1P,"5,50"
DOCE DE LEITE COM AMEIXA,,
EMBALAGEM CASEIRINHO,10,"0,79"
EMBALAGEM CASEIRINHO,10,"3,79"
dezembro,,,,,,,,,
,,,,0,,,,
REGISTRO PRECIFICAÇÃO,,,,,,,,
BROWNIE,,,,,,,,
INSUMOS,QTD EMBALAGEM,PREÇO,QTD USADA,CUSTO
NUTELLA,350,29.90,100,8.54
CUSTO TOTAL,8.54,,,,,,,
PREÇO DE VENDA,NaN,,,,,,,
MÊS,DATA,DESCRIÇÃO,ENTRADA,SAÍDA,,,,,
Janeiro,08/052026,FESTA CASAMENTO,500.00,0,,,,,
Janeiro,15/01/2026,VENDA BOLO,"150,50",0,,,,,
""";

        var parser = new TolerantCsvParser();
        var parsed = parser.ParseText(csv, "planilha-mista.csv");

        Assert.Equal(6, parsed.Products.Count);
        Assert.Contains(parsed.Products, p => p.Name == "NUTELLA" && p.PackageQuantity == 350m && p.Price == 29.90m && p.Status == "VALIDO");
        Assert.Contains(parsed.Products, p => p.Status == "PENDENTE_REVISAO" && p.Alerts.Any(a => a.AlertType == "required_empty" && a.Field == "name"));
        Assert.Contains(parsed.Products, p => p.Status == "PENDENTE_REVISAO" && p.Alerts.Any(a => a.AlertType == "invalid_number" && a.OriginalValue == "1P"));
        Assert.Equal(2, parsed.Products.Count(p => p.Name == "EMBALAGEM CASEIRINHO" && p.Alerts.Any(a => a.AlertType == "duplicate")));

        var brownie = Assert.Single(parsed.Recipes);
        Assert.Equal("BROWNIE", brownie.Name);
        Assert.True(brownie.HasOriginalNaN);
        Assert.Equal("PENDENTE_REVISAO", brownie.Status);

        Assert.Equal(2, parsed.CashFlowEntries.Count);
        Assert.Contains(parsed.CashFlowEntries, c => c.Status == "PENDENTE_REVISAO" && c.Alerts.Any(a => a.AlertType == "invalid_date" && a.OriginalValue == "08/052026"));
        Assert.Contains(parsed.CashFlowEntries, c => c.Status == "VALIDO" && c.Date == "2026-01-15" && c.Income == 150.50m);
        Assert.True(parsed.PendingCount > 0);
        Assert.True(parsed.ValidCount >= 2);
    }

    [Fact]
    public void ClosedXmlInspector_IgnoresInvalidOleAutDate_WithoutThrowing()
    {
        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add("PRODUTOS");
        ws.Cell("A1").Value = "INGREDIENTES";
        ws.Cell("B1").Value = "QTD EMBALAGEM";
        ws.Cell("C1").Value = "PREÇO";
        ws.Cell("A2").Value = "Açúcar Refinado";
        ws.Cell("B2").Value = 1000;
        ws.Cell("C2").Value = 4.50;

        // Cell formatted as date with out-of-range OleAut serial (e.g. -658000 < -657435)
        var cf = wb.Worksheets.Add("FLUXO DE CAIXA");
        cf.Cell("A1").Value = -658000d;
        cf.Cell("A1").Style.DateFormat.Format = "dd/MM/yyyy";

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;

        var inspector = new ClosedXmlSpreadsheetInspector();
        var result = inspector.Inspect(ms, "com-data-invalida.xlsx");

        Assert.Equal(2, result.Sheets.Count);
        Assert.Contains(result.Sheets, s => s.Name == "PRODUTOS" && s.Rows.Count == 2);
    }
}
