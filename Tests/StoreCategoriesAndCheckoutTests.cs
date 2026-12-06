using App.Controllers;
using Application.Handlers.Auth;
using Domain.Contracts.Store;
using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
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
}
