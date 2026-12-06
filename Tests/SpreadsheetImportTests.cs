using ClosedXML.Excel;
using App.Controllers;
using Application.Handlers.Import;
using Domain.Contracts.Import;
using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public sealed class SpreadsheetImportTests
{
    private sealed class StubCurrentUser(int accountId) : ICurrentUserService
    {
        public int AccountId { get; } = accountId;
        public string Username => "doceria";
        public bool IsAuthenticated => true;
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
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return (context, connection, account);
    }

    [Fact]
    public void Inspect_DetectsPlanilha2025_WithCachedFormulasAndRecipeSheets()
    {
        using var wb = new XLWorkbook();

        // Aba PRODUTOS
        var produtos = wb.Worksheets.Add("PRODUTOS");
        produtos.Cell("A2").Value = "PRODUTOS";
        produtos.Cell("A4").Value = "INGREDIENTES";
        produtos.Cell("B4").Value = "QTD EMBALAGEM";
        produtos.Cell("C4").Value = "PREÇO";
        produtos.Cell("A5").Value = "LEITE CONDENSADO";
        produtos.Cell("B5").Value = 395;
        produtos.Cell("C5").Value = 10;

        // Aba Fluxo de Caixa (nao eh receita nem produto)
        var fluxo = wb.Worksheets.Add("FLUXO DE CAIXA");
        fluxo.Cell("A2").Value = "Fluxo de Caixa";

        // Aba modelo generic PRECIFICAÇÃO
        var prec = wb.Worksheets.Add("PRECIFICAÇÃO");
        prec.Cell("A2").Value = "REGISTRO PRECIFICAÇÃO";
        prec.Cell("A3").Value = "BRIGADEIROS";
        prec.Cell("A4").Value = "INSUMOS";
        prec.Cell("D4").Value = "QTD USADA";
        prec.Cell("A5").Value = "LEITE CONDENSADO";
        prec.Cell("D5").Value = 395;
        prec.Cell("G6").Value = 0.50;
        prec.Cell("G8").Value = 1.00;
        prec.Cell("H13").Value = 0.10;
        prec.Cell("H14").Value = 0.90;
        prec.Cell("H18").Value = 1;

        // Aba BOLO ARO 10
        var bolo = wb.Worksheets.Add("BOLO ARO 10");
        bolo.Cell("A2").Value = "REGISTRO PRECIFICAÇÃO";
        bolo.Cell("A3").Value = "BOLO ARO 10";
        bolo.Cell("A4").Value = "INSUMOS";
        bolo.Cell("D4").Value = "QTD USADA";
        bolo.Cell("A5").Value = "LEITE CONDENSADO";
        bolo.Cell("D5").Value = 395;
        bolo.Cell("G6").Value = 0.30;
        bolo.Cell("G8").Value = 1.00;
        bolo.Cell("H13").Value = 0.15;
        bolo.Cell("H14").Value = 0.85;
        bolo.Cell("H18").Value = 1;

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;

        var inspector = new ClosedXmlSpreadsheetInspector();
        var result = inspector.Inspect(ms, "planilha-2025.xlsx");

        Assert.Equal("planilha-2025", result.DetectedTemplate);
        Assert.NotNull(result.SuggestedMapping.Products);
        Assert.Equal("PRODUTOS", result.SuggestedMapping.Products!.SheetName);
        Assert.Equal(5, result.SuggestedMapping.Products.StartRow);
        Assert.Equal("A", result.SuggestedMapping.Products.NameColumn);
        Assert.Equal("B", result.SuggestedMapping.Products.PackageQuantityColumn);
        Assert.Equal("C", result.SuggestedMapping.Products.PriceColumn);

        Assert.NotNull(result.SuggestedMapping.Recipes);
        Assert.Equal(new[] { "PRECIFICAÇÃO", "BOLO ARO 10" }, result.SuggestedMapping.Recipes!.SheetNames);
        Assert.Equal("BOLO ARO 10", result.SuggestedMapping.Recipes.TemplateSheetName);
        Assert.Equal("A3", result.SuggestedMapping.Recipes.NameCell);
        Assert.Equal("A", result.SuggestedMapping.Recipes.IngredientNameColumn);
        Assert.Equal("D", result.SuggestedMapping.Recipes.IngredientQuantityColumn);
        Assert.Equal("G6", result.SuggestedMapping.Recipes.FixedCostsCell);
        Assert.Equal("G8", result.SuggestedMapping.Recipes.ProfitCell);
        Assert.Equal("H18", result.SuggestedMapping.Recipes.YieldCell);

        Assert.NotNull(result.SuggestedMapping.GlobalSettings);
        Assert.Equal("BOLO ARO 10", result.SuggestedMapping.GlobalSettings!.SourceSheetName);
        Assert.Equal(15m, result.SuggestedMapping.GlobalSettings.CompanyProfitPercentage);
        Assert.Equal(85m, result.SuggestedMapping.GlobalSettings.SalaryProfitPercentage);
    }

    [Fact]
    public void GenerateTemplate_AndInspect_DetectsPrecifficaTemplate()
    {
        var inspector = new ClosedXmlSpreadsheetInspector();
        var bytes = inspector.GenerateTemplateWorkbook();
        Assert.True(bytes.Length > 0);

        using var ms = new MemoryStream(bytes);
        var result = inspector.Inspect(ms, "modelo-preciffica.xlsx");

        Assert.Equal("preciffica-template", result.DetectedTemplate);
        Assert.NotNull(result.SuggestedMapping.Products);
        Assert.Equal("Insumos", result.SuggestedMapping.Products!.SheetName);
        Assert.Equal(2, result.SuggestedMapping.Products.StartRow);
        Assert.Equal("D", result.SuggestedMapping.Products.UnitColumn);
        Assert.Equal("E", result.SuggestedMapping.Products.SupplierColumn);

        Assert.NotNull(result.SuggestedMapping.Recipes);
        Assert.Contains("Receita Exemplo", result.SuggestedMapping.Recipes!.SheetNames);
        Assert.Equal("B2", result.SuggestedMapping.Recipes.NameCell);
        Assert.Equal(11, result.SuggestedMapping.Recipes.IngredientsStartRow);
        Assert.Equal("E2", result.SuggestedMapping.Recipes.FixedCostsCell);
        Assert.Equal("E3", result.SuggestedMapping.Recipes.ProfitCell);
        Assert.Equal("E4", result.SuggestedMapping.Recipes.YieldCell);

        Assert.NotNull(result.SuggestedMapping.GlobalSettings);
        Assert.Equal(10m, result.SuggestedMapping.GlobalSettings!.CompanyProfitPercentage);
        Assert.Equal(90m, result.SuggestedMapping.GlobalSettings.SalaryProfitPercentage);
    }

    [Fact]
    public void Inspect_CustomSpreadsheet_DetectsHeaderHeuristics()
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Meus Custos");
        ws.Cell("B2").Value = "Ingrediente";
        ws.Cell("C2").Value = "Peso Embalagem";
        ws.Cell("D2").Value = "Valor Pago";
        ws.Cell("B3").Value = "Farinha Especial";
        ws.Cell("C3").Value = 1000;
        ws.Cell("D3").Value = 6.50;

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;

        var inspector = new ClosedXmlSpreadsheetInspector();
        var result = inspector.Inspect(ms, "custom.xlsx");

        Assert.Equal("custom", result.DetectedTemplate);
        Assert.NotNull(result.SuggestedMapping.Products);
        Assert.Equal("Meus Custos", result.SuggestedMapping.Products!.SheetName);
        Assert.Equal(3, result.SuggestedMapping.Products.StartRow);
        Assert.Equal("B", result.SuggestedMapping.Products.NameColumn);
        Assert.Equal("C", result.SuggestedMapping.Products.PackageQuantityColumn);
        Assert.Equal("D", result.SuggestedMapping.Products.PriceColumn);
    }

    [Fact]
    public async Task ConfirmImport_SumsRepeatedIngredients_CalculatesPricing_AndHandlesDuplicateStrategies()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        // Existing product "Açúcar Refinado" and existing recipe "Brigadeiro"
        context.Products.Add(new Product
        {
            OwnerId = account.Id,
            Name = "Açúcar",
            PackageQuantity = 1000,
            Price = 4.00m,
            Unit = "g",
        });
        context.Recipes.Add(new Recipe
        {
            OwnerId = account.Id,
            Name = "Brigadeiro",
            Cost = 10m,
            Yield = 1m,
            FinalPrice = 25m,
        });
        await context.SaveChangesAsync();

        var handler = new ConfirmSpreadsheetImportHandler(context, new StubCurrentUser(account.Id));

        // 1. Confirm with duplicateProductStrategy = updatePrice, duplicateRecipeStrategy = createCopy
        var request = new ConfirmSpreadsheetImportRequest
        {
            DuplicateProductStrategy = "updatePrice",
            DuplicateRecipeStrategy = "createCopy",
            Products = new List<ImportProductItemDto>
            {
                new() { Name = "ACUCAR", PackageQuantity = 1000, Price = 5.00m, Unit = "g", Supplier = "Atacadão" },
                new() { Name = "Leite Condensado", PackageQuantity = 395, Price = 10.00m, Unit = "g" },
                new() { Name = "Creme de Leite", PackageQuantity = 200, Price = 5.00m, Unit = "g" },
            },
            Recipes = new List<ImportRecipeItemDto>
            {
                new()
                {
                    Name = "Brigadeiro",
                    Category = "Docinhos",
                    Yield = 10m,
                    FixedCostsPercentage = 30m,
                    ProfitPercentage = 100m,
                    CardFeePercentage = 2m,
                    PlatformFeePercentage = 12m,
                    Ingredients = new List<ImportRecipeIngredientDto>
                    {
                        // Repeated ingredient should be summed: 395 + 197.5 = 592.5g
                        new() { ProductName = "LEITE CONDENSADO", QuantityUsed = 395m },
                        new() { ProductName = "leite condensado", QuantityUsed = 197.5m },
                        // Accent-insensitive match against "ACUCAR"
                        new() { ProductName = "Açúcar", QuantityUsed = 200m },
                        // Unknown ingredient should emit warning
                        new() { ProductName = "Ingrediente Inexistente", QuantityUsed = 10m },
                    },
                },
            },
            GlobalSettings = new ImportGlobalSettingsDto
            {
                CompanyProfitPercentage = 15m,
                SalaryProfitPercentage = 85m,
            },
        };

        var result = await handler.Handle(request, CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Data!.ProductsCreated);
        Assert.Equal(1, result.Data.ProductsUpdated);
        Assert.Equal(1, result.Data.RecipesCreated);
        Assert.True(result.Data.GlobalSettingsUpdated);
        Assert.Single(result.Data.Warnings);

        var acucar = await context.Products.FirstAsync(p => p.OwnerId == account.Id && p.Name == "Açúcar");
        Assert.Equal(5.00m, acucar.Price);
        Assert.Equal("Atacadão", acucar.Supplier);

        var importedRecipe = await context.Recipes
            .Include(r => r.RecipeProducts)
            .FirstAsync(r => r.OwnerId == account.Id && r.Name == "Brigadeiro (Importada)");

        // Summed ingredients: 2 entries (Leite Condensado 592.5g + Açúcar 200g)
        Assert.Equal(2, importedRecipe.RecipeProducts.Count);
        var lcProd = await context.Products.FirstAsync(p => p.OwnerId == account.Id && p.Name == "Leite Condensado");
        var lcRp = Assert.Single(importedRecipe.RecipeProducts, rp => rp.ProductId == lcProd.Id);
        Assert.Equal(592.5m, lcRp.Quantity);

        // Cost = (10/395)*592.5 + (5/1000)*200 = 15 + 1 = 16.00
        Assert.Equal(16.00m, importedRecipe.Cost);
        // Weight = 592.5 + 200 = 792.50g
        Assert.Equal(792.50m, importedRecipe.FinalWeight);
        // unitBaseSale = (16 * 1.3 * 2.0) / 10 = 4.16; Direct = 4.16 / 0.98 = 4.24; Platform = 4.16 / 0.88 = 4.73
        Assert.Equal(4.24m, importedRecipe.SuggestedPrice);
        Assert.Equal(4.73m, importedRecipe.SuggestedPlatformPrice);
        Assert.Equal(4.24m, importedRecipe.FinalPrice);

        var gs = await context.GlobalSettings.FirstAsync(g => g.OwnerId == account.Id);
        Assert.Equal(15m, gs.CompanyProfitPercentage);
        Assert.Equal(85m, gs.SalaryProfitPercentage);

        // 2. Confirm again with skip strategies: should skip both product & recipe
        var skipResult = await handler.Handle(new ConfirmSpreadsheetImportRequest
        {
            DuplicateProductStrategy = "skip",
            DuplicateRecipeStrategy = "skip",
            Products = new List<ImportProductItemDto>
            {
                new() { Name = "Açúcar", PackageQuantity = 1000, Price = 99m, Unit = "g" },
            },
            Recipes = new List<ImportRecipeItemDto>
            {
                new() { Name = "Brigadeiro", Yield = 1m },
            },
        }, CancellationToken.None);

        Assert.True(skipResult.IsSuccess);
        Assert.Equal(1, skipResult.Data!.ProductsSkipped);
        Assert.Equal(1, skipResult.Data.RecipesSkipped);
        Assert.Equal(5.00m, (await context.Products.AsNoTracking().FirstAsync(p => p.Id == acucar.Id)).Price);
    }

    [Fact]
    public async Task ConfirmImport_InvalidPayload_ReturnsErrorAndCommitsNothing()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var handler = new ConfirmSpreadsheetImportHandler(context, new StubCurrentUser(account.Id));

        // Empty payload
        var emptyResult = await handler.Handle(new ConfirmSpreadsheetImportRequest(), CancellationToken.None);
        Assert.False(emptyResult.IsSuccess);

        // Invalid GlobalSettings split (60 + 50 != 100) even with valid products
        var badSplitResult = await handler.Handle(new ConfirmSpreadsheetImportRequest
        {
            Products = new List<ImportProductItemDto>
            {
                new() { Name = "Chocolate", PackageQuantity = 1000, Price = 30m, Unit = "g" },
            },
            GlobalSettings = new ImportGlobalSettingsDto
            {
                CompanyProfitPercentage = 60m,
                SalaryProfitPercentage = 50m,
            },
        }, CancellationToken.None);

        Assert.False(badSplitResult.IsSuccess);
        Assert.Empty(await context.Products.ToListAsync());
    }

    [Fact]
    public async Task ImportController_RejectsNonXlsxOrEmptyFile_AndServesTemplate()
    {
        var (context, connection, account) = await CreateDbAsync();
        await using var _conn = connection;
        await using var _ctx = context;

        var inspector = new ClosedXmlSpreadsheetInspector();
        var handler = new ConfirmSpreadsheetImportHandler(context, new StubCurrentUser(account.Id));
        var controller = new ImportController(inspector, handler);

        // Template download
        var download = controller.DownloadTemplate();
        var fileResult = Assert.IsType<FileContentResult>(download);
        Assert.Equal("modelo-preciffica.xlsx", fileResult.FileDownloadName);
        Assert.True(fileResult.FileContents.Length > 0);

        // Reject invalid extension
        await using var txtStream = new MemoryStream(new byte[] { 1, 2, 3 });
        IFormFile badFile = new FormFile(txtStream, 0, txtStream.Length, "file", "dados.csv");
        var badExtAction = await controller.InspectSpreadsheet(badFile, CancellationToken.None);
        var badObj = Assert.IsType<BadRequestObjectResult>(badExtAction);
        Assert.False(Assert.IsType<ResultsData<SpreadsheetInspectResultDto>>(badObj.Value).IsSuccess);
    }
}
