using App.Controllers;
using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Results;
using Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public sealed class CatalogControllerTests
{
    [Fact]
    public async Task GetPublicCatalog_ReturnsCategoriesRankingImagesAndStoreBranding()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<DataContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new DataContext(options);
        await context.Database.MigrateAsync();

        var account = new Account
        {
            Username = "sweetkhan",
            Email = "sweet@example.com",
            IsActive = true,
            EmailVerified = true,
            CatalogEnabled = true,
            StoreName = "Sweet Khan",
            StoreBio = "Bolos e doces artesanais",
            StoreWhatsApp = "11999998888",
            StoreLogoUrl = "https://cdn.example.com/logo.png",
            StoreBannerTitle = "A Vida é Mais Doce",
            StoreBannerSubtitle = "Bolos & Doces",
            StoreBannerImageUrl = "https://cdn.example.com/hero.jpg",
            StorePromoTitle = "Ganhe 15% OFF",
            StorePromoSubtitle = "em doces"
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        var client = new User
        {
            OwnerId = account.Id,
            Name = "Maria",
            Password = "n/a"
        };
        var platformFee = new PlatformFee
        {
            Name = FeeEnum.None,
            PercentageRate = 0
        };
        context.Users.Add(client);
        context.PlatformFees.Add(platformFee);

        var bolo = new Recipe
        {
            OwnerId = account.Id,
            Name = "Bolo Flork",
            Category = "Bolos de Festa",
            IsFeatured = false,
            ShowInCatalog = true,
            FinalPrice = 89m,
            Yield = 1m,
            Images = new List<RecipeImage>
            {
                new() { Url = "https://cdn.example.com/bolo-1.jpg", PublicId = "secret-1", SortOrder = 0 },
                new() { Url = "https://cdn.example.com/bolo-2.jpg", PublicId = "secret-2", SortOrder = 1 }
            }
        };
        var torta = new Recipe
        {
            OwnerId = account.Id,
            Name = "Torta de Morango",
            Category = "Tortas",
            IsFeatured = true,
            ShowInCatalog = true,
            FinalPrice = 75m,
            Yield = 1m,
            Images = new List<RecipeImage>
            {
                new() { Url = "https://cdn.example.com/torta-1.jpg", PublicId = "secret-3", SortOrder = 0 }
            }
        };
        var hiddenRecipe = new Recipe
        {
            OwnerId = account.Id,
            Name = "Receita Interna",
            Category = "Internos",
            ShowInCatalog = false,
            FinalPrice = 50m,
            Yield = 1m
        };

        context.Recipes.AddRange(bolo, torta, hiddenRecipe);
        await context.SaveChangesAsync();

        // Add completed order selling 5x Bolo Flork and 1 cancelled order selling 99x Torta
        var completedOrder = new Order
        {
            OwnerId = account.Id,
            UserId = client.Id,
            RecipeId = bolo.Id,
            PlatformId = platformFee.Id,
            DateOrder = DateTime.UtcNow,
            Status = StatusOrderEnum.Completed,
            TotalValue = 445m,
            OrderItems = new List<OrderItem>
            {
                new() { RecipeId = bolo.Id, Quantity = 5, UnitPrice = 89m, UnitCost = 30m }
            }
        };
        context.Orders.Add(completedOrder);
        await context.SaveChangesAsync();

        var controller = new CatalogController(context);
        var actionResult = await controller.GetPublicCatalog("sweetkhan", CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var envelope = Assert.IsType<ResultsData<PublicCatalogDto>>(okResult.Value);
        Assert.True(envelope.IsSuccess);
        var dto = envelope.Data!;

        Assert.Equal("https://cdn.example.com/logo.png", dto.StoreLogoUrl);
        Assert.Equal("A Vida é Mais Doce", dto.StoreBannerTitle);
        Assert.Equal("Ganhe 15% OFF", dto.StorePromoTitle);
        Assert.Equal(new[] { "Bolos de Festa", "Tortas" }, dto.Categories);
        Assert.Equal(2, dto.Items.Count);
        Assert.Contains(torta.Id, dto.FeaturedItemIds);
        Assert.Contains(bolo.Id, dto.FeaturedItemIds);

        var boloDto = dto.Items.Single(i => i.Id == bolo.Id);
        Assert.Equal(new[] { "https://cdn.example.com/bolo-1.jpg", "https://cdn.example.com/bolo-2.jpg" }, boloDto.ImageUrls);
        Assert.Equal("https://cdn.example.com/bolo-1.jpg", boloDto.ImageUrl);
    }
}
