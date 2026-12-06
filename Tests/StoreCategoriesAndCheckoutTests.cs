using App.Controllers;
using Application.Handlers.Auth;
using Domain.Contracts.Store;
using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Infrastructure.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Tests;

public sealed class StoreCategoriesAndCheckoutTests
{
    private sealed class StubCurrentUser(int accountId) : ICurrentUserService
    {
        public int AccountId { get; } = accountId;
        public string Username => "doceria";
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
            Username = "doceria",
            Email = "doceria@example.com",
            IsActive = true,
            EmailVerified = true,
            CatalogEnabled = true,
            StoreName = "Doceria Bela"
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return (context, connection, account);
    }

    [Fact]
    public async Task CategoriesController_RenamePropagatesToRecipes_AndDeleteRemovesCloudinaryImage()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var storage = new RecordingImageStorage();
        var controller = new CategoriesController(context, new StubCurrentUser(account.Id), storage);

        var recipe = new Recipe
        {
            OwnerId = account.Id,
            Name = "Bolo Morango",
            Category = "Bolos",
            ShowInCatalog = true,
            FinalPrice = 95m
        };
        context.Recipes.Add(recipe);
        await context.SaveChangesAsync();

        var createAction = await controller.CreateCategory(new UpsertStoreCategoryRequest
        {
            Name = "Bolos",
            ImageUrl = "https://cdn.example.com/categories/bolos-1.jpg",
            ImagePublicId = "categories/bolos-1"
        }, CancellationToken.None);

        var createOk = Assert.IsType<OkObjectResult>(createAction);
        var createEnvelope = Assert.IsType<ResultsData<StoreCategoryDto>>(createOk.Value);
        Assert.True(createEnvelope.IsSuccess);
        var categoryId = createEnvelope.Data!.Id;

        var updateAction = await controller.UpdateCategory(categoryId, new UpsertStoreCategoryRequest
        {
            Name = "Bolos Especiais",
            ImageUrl = "https://cdn.example.com/categories/bolos-2.jpg",
            ImagePublicId = "categories/bolos-2",
            SortOrder = 0
        }, CancellationToken.None);

        var updateOk = Assert.IsType<OkObjectResult>(updateAction);
        var updateEnvelope = Assert.IsType<ResultsData<StoreCategoryDto>>(updateOk.Value);
        Assert.True(updateEnvelope.IsSuccess);
        Assert.Contains("categories/bolos-1", storage.DeletedPublicIds);

        var updatedRecipe = await context.Recipes.AsNoTracking().FirstAsync(r => r.Id == recipe.Id);
        Assert.Equal("Bolos Especiais", updatedRecipe.Category);

        var deleteAction = await controller.DeleteCategory(categoryId, CancellationToken.None);
        var deleteOk = Assert.IsType<OkObjectResult>(deleteAction);
        var deleteEnvelope = Assert.IsType<ResultsData<bool>>(deleteOk.Value);
        Assert.True(deleteEnvelope.IsSuccess);
        Assert.Contains("categories/bolos-2", storage.DeletedPublicIds);
    }

    [Fact]
    public async Task AuthAndCatalog_PersistThemeTogglesCheckoutFields_AndCombineCategoryImages()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var storage = new RecordingImageStorage();
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var authService = new AuthService(context, new DummyTokenService(), new DummyEmailService(), storage, config);

        // Invalid select without options must fail
        var invalidResult = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            StoreCheckoutFields = new List<StoreCheckoutFieldDto>
            {
                new() { Id = "entrega", Label = "Entrega", Type = "select", Options = new List<string>() }
            }
        }, CancellationToken.None);
        Assert.False(invalidResult.IsSuccess);

        // Valid update
        var validResult = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            StoreName = "Doceria Bela",
            StoreTheme = "berry-rose",
            ShowBanner = false,
            ShowFeaturedSection = false,
            StoreCheckoutFields = new List<StoreCheckoutFieldDto>
            {
                new() { Id = "nome", Label = "Seu nome", Type = "text", Required = true },
                new()
                {
                    Id = "entrega",
                    Label = "Tipo de entrega",
                    Type = "select",
                    Required = true,
                    Options = new List<string> { "Retirada local", "Entrega", "A combinar" }
                }
            }
        }, CancellationToken.None);

        Assert.True(validResult.IsSuccess);
        Assert.Equal("berry-rose", validResult.Data!.StoreTheme);
        Assert.False(validResult.Data.ShowBanner);
        Assert.False(validResult.Data.ShowFeaturedSection);
        Assert.Equal(2, validResult.Data.StoreCheckoutFields.Count);

        context.StoreCategories.Add(new StoreCategory
        {
            OwnerId = account.Id,
            Name = "Tortas",
            ImageUrl = "https://cdn.example.com/categories/tortas.png",
            ImagePublicId = "cat-tortas",
            SortOrder = 0
        });
        context.Recipes.AddRange(
            new Recipe { OwnerId = account.Id, Name = "Torta Limão", Category = "Tortas", ShowInCatalog = true, FinalPrice = 80m },
            new Recipe { OwnerId = account.Id, Name = "Brownie Especial", Category = "Sem Cadastro", ShowInCatalog = true, FinalPrice = 15m }
        );
        await context.SaveChangesAsync();

        var catalogController = new CatalogController(context);
        var catalogAction = await catalogController.GetPublicCatalog("doceria", CancellationToken.None);
        var okResult = Assert.IsType<OkObjectResult>(catalogAction);
        var envelope = Assert.IsType<ResultsData<PublicCatalogDto>>(okResult.Value);
        var dto = envelope.Data!;

        Assert.Equal("berry-rose", dto.StoreTheme);
        Assert.False(dto.ShowBanner);
        Assert.False(dto.ShowFeaturedSection);
        Assert.Equal(2, dto.CheckoutFields.Count);
        Assert.Equal(2, dto.CategoryDetails.Count);
        Assert.Equal("Tortas", dto.CategoryDetails[0].Name);
        Assert.Equal("https://cdn.example.com/categories/tortas.png", dto.CategoryDetails[0].ImageUrl);
        Assert.Equal("Sem Cadastro", dto.CategoryDetails[1].Name);
        Assert.Null(dto.CategoryDetails[1].ImageUrl);
    }

    [Fact]
    public async Task AuthAndCatalog_SupportsCustomColorsAllCategoryIconBannerModesAndBestSellers()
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

        var myRecipeA = new Recipe { OwnerId = account.Id, Name = "Bolo Ninho", Category = "Bolos", ShowInCatalog = true, FinalPrice = 90m };
        var myRecipeB = new Recipe { OwnerId = account.Id, Name = "Brigadeiro", Category = "Doces", ShowInCatalog = true, FinalPrice = 5m };
        var otherRecipe = new Recipe { OwnerId = otherAccount.Id, Name = "Receita Alheia", ShowInCatalog = true, FinalPrice = 50m };
        context.Recipes.AddRange(myRecipeA, myRecipeB, otherRecipe);
        await context.SaveChangesAsync();

        var storage = new RecordingImageStorage();
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var authService = new AuthService(context, new DummyTokenService(), new DummyEmailService(), storage, config);

        // Reject invalid hex color
        var badColor = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            StoreTheme = "custom",
            StoreCustomColors = new StoreCustomColorsDto { Primary = "azul" }
        }, CancellationToken.None);
        Assert.False(badColor.IsSuccess);

        // Reject invalid banner mode
        var badBannerMode = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            StoreBannerMode = "inexistente"
        }, CancellationToken.None);
        Assert.False(badBannerMode.IsSuccess);

        // Reject recipe belonging to another owner
        var badRecipe = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            StoreBannerMode = "recipe",
            StoreBannerRecipeId = otherRecipe.Id
        }, CancellationToken.None);
        Assert.False(badRecipe.IsSuccess);

        // Initial valid save with custom theme + "Todos" icon
        var firstSave = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            StoreTheme = "custom",
            StoreCustomColors = new StoreCustomColorsDto
            {
                PageBg = "#fff8f0",
                CardBg = "#ffffff",
                Primary = "#d97706",
                Accent = "#92400e",
                Text = "#1c1917"
            },
            StoreAllCategoryImageUrl = "https://cdn.example.com/categories/todos-v1.png",
            StoreAllCategoryImagePublicId = "categories/todos-v1",
            StoreAnnouncementBar = "Encomendas de Natal abertas!",
            StoreBannerMode = "recipe",
            StoreBannerRecipeId = myRecipeA.Id,
            ShowBestSellerBadge = false,
            ShowWeightAndYield = true,
            StoreWhatsAppGreeting = "Oi! Vim pelo cardápio:"
        }, CancellationToken.None);

        Assert.True(firstSave.IsSuccess);
        Assert.Equal("custom", firstSave.Data!.StoreTheme);
        Assert.Equal("#D97706", firstSave.Data.StoreCustomColors!.Primary);
        Assert.Equal("https://cdn.example.com/categories/todos-v1.png", firstSave.Data.StoreAllCategoryImageUrl);
        Assert.Equal("Encomendas de Natal abertas!", firstSave.Data.StoreAnnouncementBar);
        Assert.Equal("recipe", firstSave.Data.StoreBannerMode);
        Assert.Equal(myRecipeA.Id, firstSave.Data.StoreBannerRecipeId);
        Assert.False(firstSave.Data.ShowBestSellerBadge);
        Assert.True(firstSave.Data.ShowWeightAndYield);
        Assert.Equal("Oi! Vim pelo cardápio:", firstSave.Data.StoreWhatsAppGreeting);

        // Replace "Todos" icon and verify Cloudinary cleanup
        var secondSave = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            StoreTheme = "custom",
            StoreCustomColors = new StoreCustomColorsDto { Primary = "#d97706" },
            StoreAllCategoryImageUrl = "https://cdn.example.com/categories/todos-v2.png",
            StoreAllCategoryImagePublicId = "categories/todos-v2",
            StoreAnnouncementBar = "Encomendas de Natal abertas!",
            StoreBannerMode = "recipe",
            StoreBannerRecipeId = myRecipeA.Id,
            ShowBestSellerBadge = true,
            ShowWeightAndYield = false,
            StoreWhatsAppGreeting = "Oi! Vim pelo cardápio:"
        }, CancellationToken.None);

        Assert.True(secondSave.IsSuccess);
        Assert.Contains("categories/todos-v1", storage.DeletedPublicIds);

        // Seed orders to check BestSellerItemIds ranking in CatalogController
        var client = new User { OwnerId = account.Id, Name = "Cliente Teste", Password = "x" };
        var fee = new PlatformFee { Name = FeeEnum.None, PercentageRate = 0 };
        context.Users.Add(client);
        context.PlatformFees.Add(fee);
        await context.SaveChangesAsync();

        var order = new Order
        {
            OwnerId = account.Id,
            DateOrder = DateTime.UtcNow,
            Status = StatusOrderEnum.Completed,
            RecipeId = myRecipeB.Id,
            UserId = client.Id,
            PlatformId = fee.Id,
            SaleType = SaleType.Direct,
            TotalValue = 150m
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync();

        context.OrderItems.AddRange(
            new OrderItem { OrderId = order.Id, RecipeId = myRecipeB.Id, Quantity = 12, UnitPrice = 5m, UnitCost = 2m },
            new OrderItem { OrderId = order.Id, RecipeId = myRecipeA.Id, Quantity = 2, UnitPrice = 90m, UnitCost = 30m }
        );
        await context.SaveChangesAsync();

        var catalogController = new CatalogController(context);
        var catalogAction = await catalogController.GetPublicCatalog("doceria", CancellationToken.None);
        var okResult = Assert.IsType<OkObjectResult>(catalogAction);
        var dto = Assert.IsType<ResultsData<PublicCatalogDto>>(okResult.Value).Data!;

        Assert.Equal("custom", dto.StoreTheme);
        Assert.NotNull(dto.StoreCustomColors);
        Assert.Equal("#D97706", dto.StoreCustomColors!.Primary);
        Assert.Equal("https://cdn.example.com/categories/todos-v2.png", dto.StoreAllCategoryImageUrl);
        Assert.Equal("Encomendas de Natal abertas!", dto.StoreAnnouncementBar);
        Assert.Equal("recipe", dto.StoreBannerMode);
        Assert.Equal(myRecipeA.Id, dto.StoreBannerRecipeId);
        Assert.True(dto.ShowBestSellerBadge);
        Assert.False(dto.ShowWeightAndYield);
        Assert.Equal("Oi! Vim pelo cardápio:", dto.StoreWhatsAppGreeting);
        Assert.Equal(new List<int> { myRecipeB.Id, myRecipeA.Id }, dto.BestSellerItemIds);
    }

    [Fact]
    public async Task Categories_And_Auth_PersistIconKeys_AndCleanCloudinaryWhenSwitchingImageToIcon()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var storage = new RecordingImageStorage();
        var currentUser = new StubCurrentUser(account.Id);
        var categoriesController = new CategoriesController(context, currentUser, storage);

        var createAction = await categoriesController.CreateCategory(new UpsertStoreCategoryRequest
        {
            Name = "Trufas",
            ImageUrl = "https://cdn.example.com/categories/trufa.png",
            ImagePublicId = "categories/trufa-png"
        }, CancellationToken.None);

        var created = Assert.IsType<ResultsData<StoreCategoryDto>>(Assert.IsType<OkObjectResult>(createAction).Value).Data!;
        Assert.Equal("https://cdn.example.com/categories/trufa.png", created.ImageUrl);

        // Switch from uploaded image to icon key
        var updateAction = await categoriesController.UpdateCategory(created.Id, new UpsertStoreCategoryRequest
        {
            Name = "Trufas",
            IconKey = "candy",
            ImageUrl = null,
            ImagePublicId = null,
            SortOrder = 0
        }, CancellationToken.None);

        var updated = Assert.IsType<ResultsData<StoreCategoryDto>>(Assert.IsType<OkObjectResult>(updateAction).Value).Data!;
        Assert.Equal("candy", updated.IconKey);
        Assert.Null(updated.ImageUrl);
        Assert.Contains("categories/trufa-png", storage.DeletedPublicIds);

        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var authService = new AuthService(context, new DummyTokenService(), new DummyEmailService(), storage, config);
        var authUpdate = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            StoreAllCategoryIconKey = "sparkles"
        }, CancellationToken.None);

        Assert.True(authUpdate.IsSuccess);
        Assert.Equal("sparkles", authUpdate.Data!.StoreAllCategoryIconKey);

        context.Recipes.Add(new Recipe
        {
            OwnerId = account.Id,
            Name = "Trufa de Maracujá",
            Category = "Trufas",
            ShowInCatalog = true,
            FinalPrice = 8m
        });
        await context.SaveChangesAsync();

        var catalogController = new CatalogController(context);
        var catalogAction = await catalogController.GetPublicCatalog("doceria", CancellationToken.None);
        var catalogDto = Assert.IsType<ResultsData<PublicCatalogDto>>(Assert.IsType<OkObjectResult>(catalogAction).Value).Data!;

        Assert.Equal("sparkles", catalogDto.StoreAllCategoryIconKey);
        var trufasCat = Assert.Single(catalogDto.CategoryDetails, c => c.Name == "Trufas");
        Assert.Equal("candy", trufasCat.IconKey);
        Assert.Null(trufasCat.ImageUrl);
    }

    [Fact]
    public async Task RecipeRepository_CalculatesTotalSold_IgnoringCancelledAndOtherOwners()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var otherAccount = new Account
        {
            Username = "outra-loja",
            Email = "outraloja@example.com",
            IsActive = true
        };
        context.Accounts.Add(otherAccount);
        await context.SaveChangesAsync();

        var recipeA = new Recipe { OwnerId = account.Id, Name = "Bolo Chocolate", FinalPrice = 80m, ShowInCatalog = true };
        var recipeB = new Recipe { OwnerId = account.Id, Name = "Pudim", FinalPrice = 50m, ShowInCatalog = true };
        context.Recipes.AddRange(recipeA, recipeB);

        var client = new User { OwnerId = account.Id, Name = "Cliente 1", Password = "x" };
        var otherClient = new User { OwnerId = otherAccount.Id, Name = "Cliente Outro", Password = "x" };
        var fee = new PlatformFee { Name = FeeEnum.None, PercentageRate = 0 };
        context.Users.AddRange(client, otherClient);
        context.PlatformFees.Add(fee);
        await context.SaveChangesAsync();

        var activeOrder = new Order
        {
            OwnerId = account.Id,
            DateOrder = DateTime.UtcNow,
            Status = StatusOrderEnum.Completed,
            RecipeId = recipeA.Id,
            UserId = client.Id,
            PlatformId = fee.Id,
            SaleType = SaleType.Direct,
            TotalValue = 400m
        };
        var pendingOrder = new Order
        {
            OwnerId = account.Id,
            DateOrder = DateTime.UtcNow,
            Status = StatusOrderEnum.Pending,
            RecipeId = recipeA.Id,
            UserId = client.Id,
            PlatformId = fee.Id,
            SaleType = SaleType.Direct,
            TotalValue = 160m
        };
        var cancelledOrder = new Order
        {
            OwnerId = account.Id,
            DateOrder = DateTime.UtcNow,
            Status = StatusOrderEnum.Cancelled,
            RecipeId = recipeA.Id,
            UserId = client.Id,
            PlatformId = fee.Id,
            SaleType = SaleType.Direct,
            TotalValue = 800m
        };
        var otherOwnerOrder = new Order
        {
            OwnerId = otherAccount.Id,
            DateOrder = DateTime.UtcNow,
            Status = StatusOrderEnum.Completed,
            RecipeId = recipeA.Id,
            UserId = otherClient.Id,
            PlatformId = fee.Id,
            SaleType = SaleType.Direct,
            TotalValue = 800m
        };

        context.Orders.AddRange(activeOrder, pendingOrder, cancelledOrder, otherOwnerOrder);
        await context.SaveChangesAsync();

        context.OrderItems.AddRange(
            new OrderItem { OrderId = activeOrder.Id, RecipeId = recipeA.Id, Quantity = 5, UnitPrice = 80m, UnitCost = 30m },
            new OrderItem { OrderId = pendingOrder.Id, RecipeId = recipeA.Id, Quantity = 2, UnitPrice = 80m, UnitCost = 30m },
            new OrderItem { OrderId = cancelledOrder.Id, RecipeId = recipeA.Id, Quantity = 99, UnitPrice = 80m, UnitCost = 30m },
            new OrderItem { OrderId = otherOwnerOrder.Id, RecipeId = recipeA.Id, Quantity = 88, UnitPrice = 80m, UnitCost = 30m }
        );
        await context.SaveChangesAsync();

        var repo = new RecipeRepository(context, new StubCurrentUser(account.Id), new RecordingImageStorage());
        var all = await repo.GetAllRecipes(CancellationToken.None);
        var dtoA = Assert.Single(all, r => r.Id == recipeA.Id);
        var dtoB = Assert.Single(all, r => r.Id == recipeB.Id);

        Assert.Equal(7, dtoA.TotalSold);
        Assert.Equal(0, dtoB.TotalSold);

        var singleA = await repo.GetRecipeById(recipeA.Id, CancellationToken.None);
        Assert.NotNull(singleA);
        Assert.Equal(7, singleA!.TotalSold);
    }

    [Fact]
    public async Task AuthAndCatalog_PersistAndExposeShowProductQuestionButton()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var storage = new RecordingImageStorage();
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var authService = new AuthService(context, new DummyTokenService(), new DummyEmailService(), storage, config);
        var catalogController = new CatalogController(context);

        // Default must be false
        var initialAction = await catalogController.GetPublicCatalog(account.Username, CancellationToken.None);
        var initialOk = Assert.IsType<OkObjectResult>(initialAction);
        var initialDto = Assert.IsType<ResultsData<PublicCatalogDto>>(initialOk.Value).Data!;
        Assert.False(initialDto.ShowProductQuestionButton);

        // Enable ShowProductQuestionButton
        var enableResult = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            ShowProductQuestionButton = true
        }, CancellationToken.None);
        Assert.True(enableResult.IsSuccess);
        Assert.True(enableResult.Data!.ShowProductQuestionButton);

        var enabledAction = await catalogController.GetPublicCatalog(account.Username, CancellationToken.None);
        var enabledOk = Assert.IsType<OkObjectResult>(enabledAction);
        var enabledDto = Assert.IsType<ResultsData<PublicCatalogDto>>(enabledOk.Value).Data!;
        Assert.True(enabledDto.ShowProductQuestionButton);

        // Disable back to false
        var disableResult = await authService.UpdateStoreProfileAsync(account.Id, new UpdateStoreProfileRequest
        {
            CatalogEnabled = true,
            ShowProductQuestionButton = false
        }, CancellationToken.None);
        Assert.True(disableResult.IsSuccess);
        Assert.False(disableResult.Data!.ShowProductQuestionButton);

        var disabledAction = await catalogController.GetPublicCatalog(account.Username, CancellationToken.None);
        var disabledOk = Assert.IsType<OkObjectResult>(disabledAction);
        var disabledDto = Assert.IsType<ResultsData<PublicCatalogDto>>(disabledOk.Value).Data!;
        Assert.False(disabledDto.ShowProductQuestionButton);
    }
}
