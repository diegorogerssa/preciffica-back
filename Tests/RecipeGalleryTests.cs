using App.Controllers;
using Application.Handlers.Recipes;
using Domain.Contracts.Recipes;
using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Commands.Recipes;
using Infrastructure.Data;
using Infrastructure.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public sealed class RecipeGalleryTests
{
    private sealed class StubCurrentUserService(int accountId) : ICurrentUserService
    {
        public int AccountId { get; } = accountId;
        public string Username => "confeitaria";
        public bool IsAuthenticated => true;
    }

    private sealed class RecordingImageStorageService : IImageStorageService
    {
        public List<string> DeletedPublicIds { get; } = new();

        public Task<ImageUploadResult> UploadImageAsync(
            Stream fileStream,
            string fileName,
            int ownerId,
            CancellationToken cancellationToken = default,
            string folder = "recipes") =>
            Task.FromResult(new ImageUploadResult($"https://example.com/{folder}/{fileName}", $"{folder}/{fileName}"));

        public Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default)
        {
            DeletedPublicIds.Add(publicId);
            return Task.CompletedTask;
        }
    }

    private static async Task<(DataContext Context, SqliteConnection Connection, int AccountId)> CreateMigratedDatabaseAsync()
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
            Email = "loja@example.com",
            IsActive = true,
            EmailVerified = true,
            CatalogEnabled = true
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return (context, connection, account.Id);
    }

    [Fact]
    public async Task CreateAndUpdateRecipe_SupportsUpToFiveImages_AndDeletesRemovedImagesFromStorage()
    {
        var (context, connection, accountId) = await CreateMigratedDatabaseAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var storage = new RecordingImageStorageService();
        var repo = new RecipeRepository(context, new StubCurrentUserService(accountId), storage);
        var createHandler = new CreateRecipeHandler(repo);
        var updateHandler = new UpdateRecipeHandler(repo);

        var createResult = await createHandler.Handle(new CreateRecipeCommand
        {
            Name = "Bolo Red Velvet",
            Category = "  Bolos de Festa  ",
            IsFeatured = true,
            FinalPrice = 120m,
            Images = new List<RecipeImageInput>
            {
                new() { Url = "https://cdn.example.com/1.jpg", PublicId = "pub-1", SortOrder = 0 },
                new() { Url = "https://cdn.example.com/2.jpg", PublicId = "pub-2", SortOrder = 1 },
                new() { Url = "https://cdn.example.com/3.jpg", PublicId = "pub-3", SortOrder = 2 }
            }
        }, CancellationToken.None);

        Assert.True(createResult.IsSuccess);
        var created = await repo.GetRecipeById(createResult.Data, CancellationToken.None);
        Assert.NotNull(created);
        Assert.Equal("Bolos de Festa", created.Category);
        Assert.True(created.IsFeatured);
        Assert.Equal("https://cdn.example.com/1.jpg", created.ImageUrl);
        Assert.Equal("pub-1", created.ImagePublicId);
        Assert.Equal(3, created.Images.Count);

        // Update keeping pub-2 as new cover and removing pub-1 & pub-3
        var updateResult = await updateHandler.Handle(new UpdateRecipeCommand
        {
            Id = createResult.Data,
            Name = "Bolo Red Velvet",
            Category = "Bolos de Festa",
            IsFeatured = false,
            FinalPrice = 135m,
            Images = new List<RecipeImageInput>
            {
                new() { Url = "https://cdn.example.com/2.jpg", PublicId = "pub-2", SortOrder = 0 },
                new() { Url = "https://cdn.example.com/4.jpg", PublicId = "pub-4", SortOrder = 1 }
            }
        }, CancellationToken.None);

        Assert.True(updateResult.IsSuccess);
        var updated = await repo.GetRecipeById(createResult.Data, CancellationToken.None);
        Assert.NotNull(updated);
        Assert.Equal("https://cdn.example.com/2.jpg", updated.ImageUrl);
        Assert.Equal("pub-2", updated.ImagePublicId);
        Assert.Equal(2, updated.Images.Count);
        Assert.Contains("pub-1", storage.DeletedPublicIds);
        Assert.Contains("pub-3", storage.DeletedPublicIds);
        Assert.DoesNotContain("pub-2", storage.DeletedPublicIds);

        // Delete recipe should remove remaining images from storage
        var deleted = await repo.DeleteRecipe(createResult.Data, CancellationToken.None);
        Assert.True(deleted);
        Assert.Contains("pub-2", storage.DeletedPublicIds);
        Assert.Contains("pub-4", storage.DeletedPublicIds);
    }

    [Fact]
    public async Task CreateRecipe_WithMoreThanFiveImages_ReturnsValidationError()
    {
        var (context, connection, accountId) = await CreateMigratedDatabaseAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var storage = new RecordingImageStorageService();
        var repo = new RecipeRepository(context, new StubCurrentUserService(accountId), storage);
        var createHandler = new CreateRecipeHandler(repo);

        var sixImages = Enumerable.Range(1, 6)
            .Select(i => new RecipeImageInput
            {
                Url = $"https://cdn.example.com/{i}.jpg",
                PublicId = $"pub-{i}",
                SortOrder = i - 1
            })
            .ToList();

        var result = await createHandler.Handle(new CreateRecipeCommand
        {
            Name = "Torta Limão",
            Images = sixImages
        }, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("5 fotos", result.Message);
    }

    [Fact]
    public async Task UpdateCatalogVisibility_TogglesForOwner_AndReturnsNotFoundForOtherAccount()
    {
        var (context, connection, accountId) = await CreateMigratedDatabaseAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var otherAccount = new Account
        {
            Username = "outra-confeitaria",
            Email = "outra@example.com",
            IsActive = true,
            EmailVerified = true
        };
        context.Accounts.Add(otherAccount);
        await context.SaveChangesAsync();

        var storage = new RecordingImageStorageService();
        var ownerRepo = new RecipeRepository(context, new StubCurrentUserService(accountId), storage);
        var createHandler = new CreateRecipeHandler(ownerRepo);
        var createResult = await createHandler.Handle(new CreateRecipeCommand
        {
            Name = "Brigadeiro Gourmet",
            Cost = 20m,
            FinalPrice = 60m,
            ShowInCatalog = true,
            Images = new List<RecipeImageInput>
            {
                new() { Url = "https://cdn.example.com/brig.jpg", PublicId = "pub-brig", SortOrder = 0 }
            }
        }, CancellationToken.None);
        Assert.True(createResult.IsSuccess);
        var recipeId = createResult.Data;

        var ownerController = new RecipesController(
            null!, null!, null!, null!,
            new UpdateRecipeCatalogVisibilityHandler(ownerRepo),
            null!, null!, null!, storage, new StubCurrentUserService(accountId));

        var hideAction = await ownerController.UpdateCatalogVisibility(
            recipeId,
            new UpdateRecipeCatalogVisibilityRequest { ShowInCatalog = false },
            CancellationToken.None);
        var hideOk = Assert.IsType<OkObjectResult>(hideAction);
        var hideEnvelope = Assert.IsType<ResultsData<bool>>(hideOk.Value);
        Assert.True(hideEnvelope.IsSuccess);

        var hiddenRecipe = await context.Recipes.AsNoTracking().Include(r => r.Images).FirstAsync(r => r.Id == recipeId);
        Assert.False(hiddenRecipe.ShowInCatalog);
        Assert.Equal(20m, hiddenRecipe.Cost);
        Assert.Single(hiddenRecipe.Images);

        var showAction = await ownerController.UpdateCatalogVisibility(
            recipeId,
            new UpdateRecipeCatalogVisibilityRequest { ShowInCatalog = true },
            CancellationToken.None);
        var showOk = Assert.IsType<OkObjectResult>(showAction);
        Assert.IsType<ResultsData<bool>>(showOk.Value);

        var visibleRecipe = await context.Recipes.AsNoTracking().FirstAsync(r => r.Id == recipeId);
        Assert.True(visibleRecipe.ShowInCatalog);

        // Another account must receive 404 NotFound and cannot alter owner's recipe
        var otherRepo = new RecipeRepository(context, new StubCurrentUserService(otherAccount.Id), storage);
        var otherController = new RecipesController(
            null!, null!, null!, null!,
            new UpdateRecipeCatalogVisibilityHandler(otherRepo),
            null!, null!, null!, storage, new StubCurrentUserService(otherAccount.Id));

        var forbiddenAction = await otherController.UpdateCatalogVisibility(
            recipeId,
            new UpdateRecipeCatalogVisibilityRequest { ShowInCatalog = false },
            CancellationToken.None);
        var notFound = Assert.IsType<NotFoundObjectResult>(forbiddenAction);
        var errEnvelope = Assert.IsType<ResultsData<bool>>(notFound.Value);
        Assert.False(errEnvelope.IsSuccess);

        var untouchedRecipe = await context.Recipes.AsNoTracking().FirstAsync(r => r.Id == recipeId);
        Assert.True(untouchedRecipe.ShowInCatalog);
    }
}
