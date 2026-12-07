using Application.Handlers.Auth;
using Application.Handlers.Clients;
using Application.Handlers.Import;
using Application.Handlers.Products;
using Application.Handlers.Recipes;
using Domain.Contracts.Common;
using Domain.Contracts.Import;
using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Services;
using Infrastructure.Commands.Clients;
using Infrastructure.Commands.Products;
using Infrastructure.Commands.Recipes;
using Infrastructure.Data;
using Infrastructure.Repository;
using Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Tests;

public sealed class PostImportAndOnboardingTests
{
    private sealed class StubCurrentUser(int accountId) : ICurrentUserService
    {
        public int AccountId { get; } = accountId;
        public string Username => "confeitaria";
        public bool IsAuthenticated => true;
    }

    private sealed class RecordingImageStorage : IImageStorageService
    {
        public List<string> DeletedPublicIds { get; } = new();

        public Task<ImageUploadResult> UploadImageAsync(
            Stream fileStream,
            string fileName,
            int ownerId,
            CancellationToken cancellationToken = default,
            string folder = "recipes") =>
            Task.FromResult(new ImageUploadResult($"https://cdn.example.com/{folder}/{fileName}", $"{folder}/{fileName}"));

        public Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default)
        {
            DeletedPublicIds.Add(publicId);
            return Task.CompletedTask;
        }
    }

    private sealed class DummyTokenService : ITokenService
    {
        public int RefreshExpirationDays => 7;
        public TokenGenerationResult GenerateAccessToken(Account account) => new("token", DateTime.UtcNow.AddMinutes(30));
        public string GenerateRefreshToken() => "refresh";
        public string HashToken(string token) => token;
    }

    private sealed class DummyEmailService : IEmailService
    {
        public Task SendEmailVerificationAsync(string toEmail, string recipientName, string verificationUrl, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SendPasswordResetAsync(string toEmail, string recipientName, string resetUrl, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private static async Task<(DataContext Context, SqliteConnection Connection, Account Account)> CreateDbAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<DataContext>()
            .UseSqlite(connection)
            .Options;

        var context = new DataContext(options);
        await context.Database.MigrateAsync();

        var account = new Account
        {
            Username = "confeitaria",
            Email = "conf@example.com",
            IsActive = true,
            EmailVerified = true,
            CatalogEnabled = true,
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return (context, connection, account);
    }

    [Fact]
    public async Task Import_CreatesPriceHistory_AndUpdatePriceRecordsHistory_AndGetPriceHistoryBackfillsLegacy()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        // Seed a legacy product imported earlier with no PriceHistory rows
        var legacyProduct = new Product
        {
            OwnerId = account.Id,
            Name = "Manteiga Legada",
            PackageQuantity = 200,
            Price = 11.50m,
            Unit = "g",
            Supplier = "Mercado Central"
        };
        context.Products.Add(legacyProduct);
        await context.SaveChangesAsync();

        var importHandler = new ConfirmSpreadsheetImportHandler(context, new StubCurrentUser(account.Id));

        // Import 1 new product + updatePrice on legacy product (no price change on legacy yet -> should backfill 1 row)
        var importRes = await importHandler.Handle(new ConfirmSpreadsheetImportRequest
        {
            DuplicateProductStrategy = "updatePrice",
            Products = new List<ImportProductItemDto>
            {
                new() { Name = "Chocolate Nobre", PackageQuantity = 1000, Price = 45m, Unit = "g" },
                new() { Name = "Manteiga Legada", PackageQuantity = 200, Price = 12.90m, Unit = "g", Supplier = "Atacadão" },
            }
        }, CancellationToken.None);

        Assert.True(importRes.IsSuccess);
        var choco = await context.Products.FirstAsync(p => p.OwnerId == account.Id && p.Name == "Chocolate Nobre");
        var productRepo = new ProductRepository(context, new StubCurrentUser(account.Id));

        var chocoHistory = await productRepo.GetPriceHistory(choco.Id, CancellationToken.None);
        var chocoEntry = Assert.Single(chocoHistory);
        Assert.Equal(45m, chocoEntry.Price);
        Assert.Equal("Importação de planilha", chocoEntry.Supplier);

        var legacyHistoryAfterUpdate = await productRepo.GetPriceHistory(legacyProduct.Id, CancellationToken.None);
        Assert.Single(legacyHistoryAfterUpdate);
        Assert.Equal(12.90m, legacyHistoryAfterUpdate[0].Price);
        Assert.Equal("Atacadão", legacyHistoryAfterUpdate[0].Supplier);

        // Product created directly in DB without PriceHistory must auto-backfill when queried
        var orphanProduct = new Product
        {
            OwnerId = account.Id,
            Name = "Essência Baunilha",
            PackageQuantity = 100,
            Price = 8.90m,
            Unit = "ml"
        };
        context.Products.Add(orphanProduct);
        await context.SaveChangesAsync();

        var backfilled = await productRepo.GetPriceHistory(orphanProduct.Id, CancellationToken.None);
        var backfilledEntry = Assert.Single(backfilled);
        Assert.Equal(8.90m, backfilledEntry.Price);
        Assert.Equal("Cadastro inicial", backfilledEntry.Supplier);
    }

    [Fact]
    public async Task UnitWeightGrams_AddsToRecipeWeightForUnitProducts_AndUpdatesRecipesOnProductEdit()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var productRepo = new ProductRepository(context, new StubCurrentUser(account.Id));
        var createProductHandler = new CreateProductHandler(productRepo);
        var updateProductHandler = new UpdateProductHandler(productRepo);

        var ovoRes = await createProductHandler.Handle(new CreateProductCommand
        {
            Name = "Ovo",
            PackageQuantity = 30,
            Price = 24m,
            Unit = "un",
            UnitWeightGrams = 55m
        }, CancellationToken.None);
        Assert.True(ovoRes.IsSuccess);

        var caixaRes = await createProductHandler.Handle(new CreateProductCommand
        {
            Name = "Caixa Bolo",
            PackageQuantity = 1,
            Price = 5m,
            Unit = "un",
            UnitWeightGrams = null
        }, CancellationToken.None);
        Assert.True(caixaRes.IsSuccess);

        var recipeRepo = new RecipeRepository(context, new StubCurrentUser(account.Id), new RecordingImageStorage());
        var recipeId = await recipeRepo.CreateRecipe(new Recipe
        {
            Name = "Bolo Caseiro",
            Yield = 1m,
            RecipeProducts = new List<RecipeProduct>
            {
                new() { ProductId = ovoRes.Data, Quantity = 3m },
                new() { ProductId = caixaRes.Data, Quantity = 1m },
            }
        }, CancellationToken.None);

        var createdRecipe = await recipeRepo.GetRecipeById(recipeId, CancellationToken.None);
        Assert.NotNull(createdRecipe);
        Assert.Equal(165m, createdRecipe!.FinalWeight);

        // Update Ovo unitWeightGrams from 55g -> 60g and verify recipe FinalWeight updates automatically
        var updateRes = await updateProductHandler.Handle(new UpdateProductCommand
        {
            Id = ovoRes.Data,
            Name = "Ovo",
            PackageQuantity = 30,
            Price = 24m,
            Unit = "un",
            UnitWeightGrams = 60m
        }, CancellationToken.None);
        Assert.True(updateRes.IsSuccess);

        var refreshedRecipe = await recipeRepo.GetRecipeById(recipeId, CancellationToken.None);
        Assert.Equal(180m, refreshedRecipe!.FinalWeight);
    }

    [Fact]
    public async Task ProductsAndImport_RejectKgAndL_AndAcceptOnlyG_Ml_Un()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var productRepo = new ProductRepository(context, new StubCurrentUser(account.Id));
        var createProductHandler = new CreateProductHandler(productRepo);

        var kgRes = await createProductHandler.Handle(new CreateProductCommand
        {
            Name = "Farinha",
            PackageQuantity = 1,
            Price = 5m,
            Unit = "kg"
        }, CancellationToken.None);
        Assert.False(kgRes.IsSuccess);
        Assert.Contains("g, ml ou un", kgRes.Message);

        var importHandler = new ConfirmSpreadsheetImportHandler(context, new StubCurrentUser(account.Id));
        var importRes = await importHandler.Handle(new ConfirmSpreadsheetImportRequest
        {
            Products = new List<ImportProductItemDto>
            {
                new() { Name = "Leite", PackageQuantity = 1, Price = 5m, Unit = "l" }
            }
        }, CancellationToken.None);
        Assert.False(importRes.IsSuccess);
        Assert.Contains("g, ml ou un", importRes.Message);

        // Template header must list g, ml, un
        var inspector = new ClosedXmlSpreadsheetInspector();
        var bytes = inspector.GenerateTemplateWorkbook();
        using var ms = new MemoryStream(bytes);
        var inspected = inspector.Inspect(ms, "modelo.xlsx");
        var insumos = inspected.Sheets.First(s => s.Name == "Insumos");
        var unitHeader = insumos.Rows[0].Cells.First(c => c.ColumnLetter == "D").FormattedValue;
        Assert.Equal("Unidade (g, ml, un)", unitHeader);
    }

    [Fact]
    public async Task DeleteRecipe_BlocksWhenLinkedToOrder_WithClearMessage_AndClearsBannerRefWhenUnlinked()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var storage = new RecordingImageStorage();
        var recipeRepo = new RecipeRepository(context, new StubCurrentUser(account.Id), storage);
        var deleteRecipeHandler = new DeleteRecipeHandler(recipeRepo);

        var linkedRecipe = new Recipe { OwnerId = account.Id, Name = "Bolo Encomendado", Yield = 1m };
        var freeRecipe = new Recipe { OwnerId = account.Id, Name = "Bolo Banner Livre", Yield = 1m };
        context.Recipes.AddRange(linkedRecipe, freeRecipe);
        await context.SaveChangesAsync();

        account.StoreBannerRecipeId = freeRecipe.Id;

        var client = new User { OwnerId = account.Id, Name = "Ana", Password = "n/a" };
        var fee = new PlatformFee { Name = FeeEnum.None, PercentageRate = 0 };
        context.Users.Add(client);
        context.PlatformFees.Add(fee);
        await context.SaveChangesAsync();

        var order = new Order
        {
            OwnerId = account.Id,
            UserId = client.Id,
            RecipeId = linkedRecipe.Id,
            PlatformId = fee.Id,
            DateOrder = DateTime.UtcNow,
            Status = StatusOrderEnum.Pending,
            TotalValue = 100m,
            OrderItems = new List<OrderItem>
            {
                new() { RecipeId = linkedRecipe.Id, Quantity = 1, UnitPrice = 100m, UnitCost = 30m }
            }
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync();

        // Deleting linked recipe must fail cleanly with a clear message (no FK exception)
        var linkedDelRes = await deleteRecipeHandler.Handle(new DeleteRecipeCommand { Id = linkedRecipe.Id }, CancellationToken.None);
        Assert.False(linkedDelRes.IsSuccess);
        Assert.Contains("1 pedido", linkedDelRes.Message);
        Assert.Contains("vitrine", linkedDelRes.Message);

        // Deleting client linked to order must include count
        var clientRepo = new ClientRepository(context, new StubCurrentUser(account.Id));
        var deleteClientHandler = new DeleteClientHandler(clientRepo);
        var clientDelRes = await deleteClientHandler.Handle(new DeleteClientCommand { Id = client.Id }, CancellationToken.None);
        Assert.False(clientDelRes.IsSuccess);
        Assert.Contains("1 pedido vinculado", clientDelRes.Message);

        // Deleting unlinked recipe clears StoreBannerRecipeId cleanly
        var freeDelRes = await deleteRecipeHandler.Handle(new DeleteRecipeCommand { Id = freeRecipe.Id }, CancellationToken.None);
        Assert.True(freeDelRes.IsSuccess);
        var updatedAccount = await context.Accounts.AsNoTracking().FirstAsync(a => a.Id == account.Id);
        Assert.Null(updatedAccount.StoreBannerRecipeId);
    }

    [Fact]
    public async Task BulkDelete_RecipesAndProducts_DeletesEligible_ReportsSkippedReasons_AndEnforcesMultiTenancy()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var otherAccount = new Account
        {
            Username = "outra",
            Email = "outra@example.com",
            IsActive = true,
            EmailVerified = true
        };
        context.Accounts.Add(otherAccount);
        await context.SaveChangesAsync();

        var prodUnused = new Product { OwnerId = account.Id, Name = "Item Livre", PackageQuantity = 100, Price = 5m, Unit = "g" };
        var prodUsed = new Product { OwnerId = account.Id, Name = "Item Em Uso", PackageQuantity = 100, Price = 8m, Unit = "g" };
        var otherProd = new Product { OwnerId = otherAccount.Id, Name = "De Outra Conta", PackageQuantity = 100, Price = 9m, Unit = "g" };
        context.Products.AddRange(prodUnused, prodUsed, otherProd);
        await context.SaveChangesAsync();

        var recLinked = new Recipe { OwnerId = account.Id, Name = "Torta Pedida", Yield = 1m };
        var recFree = new Recipe
        {
            OwnerId = account.Id,
            Name = "Cupcake Livre",
            Yield = 1m,
            Images = new List<RecipeImage> { new() { Url = "https://cdn.example.com/cup.jpg", PublicId = "cup-pub-1", SortOrder = 0 } },
            RecipeProducts = new List<RecipeProduct> { new() { ProductId = prodUsed.Id, Quantity = 50m } }
        };
        var otherRec = new Recipe { OwnerId = otherAccount.Id, Name = "Receita Alheia", Yield = 1m };
        context.Recipes.AddRange(recLinked, recFree, otherRec);
        await context.SaveChangesAsync();

        var client = new User { OwnerId = account.Id, Name = "Carlos", Password = "n/a" };
        var fee = new PlatformFee { Name = FeeEnum.None, PercentageRate = 0 };
        context.Users.Add(client);
        context.PlatformFees.Add(fee);
        await context.SaveChangesAsync();

        context.Orders.Add(new Order
        {
            OwnerId = account.Id,
            UserId = client.Id,
            RecipeId = recLinked.Id,
            PlatformId = fee.Id,
            DateOrder = DateTime.UtcNow,
            Status = StatusOrderEnum.Pending,
            TotalValue = 60m,
            OrderItems = new List<OrderItem> { new() { RecipeId = recLinked.Id, Quantity = 1, UnitPrice = 60m, UnitCost = 20m } }
        });
        await context.SaveChangesAsync();

        // Bulk delete products before removing recFree -> prodUnused deleted, prodUsed skipped, otherProd untouched
        var bulkProductsHandler = new BulkDeleteProductsHandler(context, new StubCurrentUser(account.Id));
        var prodBulkRes = await bulkProductsHandler.Handle(new BulkDeleteRequest
        {
            Ids = new List<int> { prodUnused.Id, prodUsed.Id, otherProd.Id }
        }, CancellationToken.None);

        Assert.True(prodBulkRes.IsSuccess);
        Assert.Equal(1, prodBulkRes.Data!.DeletedCount);
        var skippedProd = Assert.Single(prodBulkRes.Data.SkippedItems);
        Assert.Equal(prodUsed.Id, skippedProd.Id);
        Assert.Contains("1 receita", skippedProd.Reason);
        Assert.NotNull(await context.Products.FindAsync(otherProd.Id));

        // Bulk delete recipes -> recFree deleted + Cloudinary cleaned, recLinked skipped, otherRec untouched
        var storage = new RecordingImageStorage();
        var bulkRecipesHandler = new BulkDeleteRecipesHandler(context, new StubCurrentUser(account.Id), storage);
        var recBulkRes = await bulkRecipesHandler.Handle(new BulkDeleteRequest
        {
            Ids = new List<int> { recFree.Id, recLinked.Id, otherRec.Id }
        }, CancellationToken.None);

        Assert.True(recBulkRes.IsSuccess);
        Assert.Equal(1, recBulkRes.Data!.DeletedCount);
        Assert.Contains("cup-pub-1", storage.DeletedPublicIds);
        var skippedRec = Assert.Single(recBulkRes.Data.SkippedItems);
        Assert.Equal(recLinked.Id, skippedRec.Id);
        Assert.Contains("1 pedido", skippedRec.Reason);
        Assert.NotNull(await context.Recipes.FindAsync(otherRec.Id));
    }

    [Fact]
    public async Task AuthService_OnboardingCompleted_DefaultsFalse_AndPersistsUpdates()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        Assert.False(account.OnboardingCompleted);

        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var authService = new AuthService(context, new DummyTokenService(), new DummyEmailService(), new RecordingImageStorage(), config);

        var meBefore = await authService.GetMeAsync(account.Id, CancellationToken.None);
        Assert.True(meBefore.IsSuccess);
        Assert.False(meBefore.Data!.OnboardingCompleted);

        var updated = await authService.UpdateOnboardingAsync(account.Id, true, CancellationToken.None);
        Assert.True(updated.IsSuccess);
        Assert.True(updated.Data!.OnboardingCompleted);

        var persisted = await context.Accounts.AsNoTracking().FirstAsync(a => a.Id == account.Id);
        Assert.True(persisted.OnboardingCompleted);
    }

    [Fact]
    public async Task RecipePriceHistory_RecordsInitial_RecalculatesOnProductUpdate_SkipsUnchanged_AndBackfillsLegacy()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var currentUser = new StubCurrentUser(account.Id);
        var productRepo = new ProductRepository(context, currentUser);
        var recipeRepo = new RecipeRepository(context, currentUser, new RecordingImageStorage());

        context.GlobalSettings.Add(new GlobalSettings
        {
            OwnerId = account.Id,
            AutoRecalculateRecipeCost = true,
            CompanyProfitPercentage = 50m,
            SalaryProfitPercentage = 50m
        });
        await context.SaveChangesAsync();

        var product = new Product
        {
            OwnerId = account.Id,
            Name = "Chocolate Meio Amargo",
            PackageQuantity = 1000,
            Price = 40m,
            Unit = "g"
        };
        var productId = await productRepo.CreateProduct(product, CancellationToken.None);

        var recipeId = await recipeRepo.CreateRecipe(new Recipe
        {
            Name = "Brownie Especial",
            Cost = 20m,
            Yield = 1m,
            ProfitPercentage = 100m,
            RecipeProducts = new List<RecipeProduct>
            {
                new() { ProductId = productId, Quantity = 500m }
            }
        }, CancellationToken.None);

        var initialHistory = await recipeRepo.GetRecipePriceHistory(recipeId, CancellationToken.None);
        Assert.NotNull(initialHistory);
        var firstEntry = Assert.Single(initialHistory!);
        Assert.Equal("Cadastro inicial", firstEntry.Reason);

        // Editing only name/description with same cost & pricing must NOT create duplicate history
        await recipeRepo.UpdateRecipe(new Recipe
        {
            Id = recipeId,
            Name = "Brownie Especial Gourmet",
            Description = "Com nozes",
            Cost = 20m,
            Yield = 1m,
            ProfitPercentage = 100m,
            RecipeProducts = new List<RecipeProduct>
            {
                new() { ProductId = productId, Quantity = 500m }
            }
        }, CancellationToken.None);

        var afterUnchangedUpdate = await recipeRepo.GetRecipePriceHistory(recipeId, CancellationToken.None);
        Assert.Single(afterUnchangedUpdate!);

        // Updating ingredient price triggers auto-recalc and logs Reajuste history
        await productRepo.UpdateProduct(new Product
        {
            Id = productId,
            Name = "Chocolate Meio Amargo",
            PackageQuantity = 1000,
            Price = 60m,
            Unit = "g"
        }, CancellationToken.None);

        var afterPriceChange = await recipeRepo.GetRecipePriceHistory(recipeId, CancellationToken.None);
        Assert.Equal(2, afterPriceChange!.Count);
        Assert.Contains(afterPriceChange, h => h.Reason == "Reajuste de Chocolate Meio Amargo" && h.Cost == 30m);

        // Legacy recipe with no history rows auto-backfills when queried
        var legacyRecipe = new Recipe
        {
            OwnerId = account.Id,
            Name = "Receita Antiga",
            Cost = 15m,
            SuggestedPrice = 30m,
            SuggestedPlatformPrice = 35m,
            Yield = 1m
        };
        context.Recipes.Add(legacyRecipe);
        await context.SaveChangesAsync();

        var legacyHistory = await recipeRepo.GetRecipePriceHistory(legacyRecipe.Id, CancellationToken.None);
        Assert.NotNull(legacyHistory);
        var backfilled = Assert.Single(legacyHistory!);
        Assert.Equal("Registro inicial", backfilled.Reason);
        Assert.Equal(30m, backfilled.SuggestedPrice);
    }

    [Fact]
    public async Task ExtremeNumericLimits_RejectsOutOfBoundsValues_AcrossHandlers()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var currentUser = new StubCurrentUser(account.Id);
        var productHandler = new CreateProductHandler(new ProductRepository(context, currentUser));
        var prodRes = await productHandler.Handle(new CreateProductCommand
        {
            Name = "Insumo Gigante",
            PackageQuantity = 2_000_000,
            Price = 10m,
            Unit = "g"
        }, CancellationToken.None);
        Assert.False(prodRes.IsSuccess);
        Assert.Contains("1.000.000", prodRes.Message);

        var recipeHandler = new CreateRecipeHandler(new RecipeRepository(context, currentUser, new RecordingImageStorage()));
        var recRes = await recipeHandler.Handle(new CreateRecipeCommand
        {
            Name = "Receita Lucro Extremo",
            Yield = 1m,
            ProfitPercentage = 50_000m
        }, CancellationToken.None);
        Assert.False(recRes.IsSuccess);
        Assert.Contains("10.000%", recRes.Message);

        var settingsHandler = new Application.Handlers.Settings.UpdateGlobalSettingsHandler(context, currentUser);
        var setRes = await settingsHandler.Handle(new Infrastructure.Commands.Settings.UpdateGlobalSettingsCommand
        {
            CompanyProfitPercentage = 50m,
            SalaryProfitPercentage = 50m,
            DefaultProfitPercentage = 99_999m
        }, CancellationToken.None);
        Assert.False(setRes.IsSuccess);
        Assert.Contains("10.000%", setRes.Message);
    }
}
