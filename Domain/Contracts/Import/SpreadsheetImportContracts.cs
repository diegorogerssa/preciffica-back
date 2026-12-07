namespace Domain.Contracts.Import;

public class SpreadsheetCellDto
{
    public string Address { get; set; } = string.Empty;
    public int Row { get; set; }
    public int Column { get; set; }
    public string ColumnLetter { get; set; } = string.Empty;
    public string? TextValue { get; set; }
    public decimal? NumericValue { get; set; }
    public string FormattedValue { get; set; } = string.Empty;
    public bool IsPercentage { get; set; }
}

public class SpreadsheetRowDto
{
    public int RowNumber { get; set; }
    public List<SpreadsheetCellDto> Cells { get; set; } = new();
}

public class SpreadsheetSheetDto
{
    public string Name { get; set; } = string.Empty;
    public int RowCount { get; set; }
    public int ColumnCount { get; set; }
    public List<SpreadsheetRowDto> Rows { get; set; } = new();
}

public class SpreadsheetProductsMappingDto
{
    public string SheetName { get; set; } = string.Empty;
    public int StartRow { get; set; } = 2;
    public string? NameColumn { get; set; }
    public string? PackageQuantityColumn { get; set; }
    public string? PriceColumn { get; set; }
    public string? UnitColumn { get; set; }
    public string? SupplierColumn { get; set; }
}

public class SpreadsheetRecipesMappingDto
{
    public List<string> SheetNames { get; set; } = new();
    public string? TemplateSheetName { get; set; }
    public string? NameCell { get; set; }
    public bool UseSheetNameAsRecipeName { get; set; }
    public int IngredientsStartRow { get; set; } = 5;
    public int? IngredientsEndRow { get; set; }
    public string? IngredientNameColumn { get; set; }
    public string? IngredientQuantityColumn { get; set; }
    public string? FixedCostsCell { get; set; }
    public string? ProfitCell { get; set; }
    public string? YieldCell { get; set; }
    public string? CardFeeCell { get; set; }
    public string? PlatformFeeCell { get; set; }
    public string? DescriptionCell { get; set; }
    public string? CategoryCell { get; set; }
}

public class SpreadsheetGlobalSettingsMappingDto
{
    public string? SourceSheetName { get; set; }
    public string? CompanyProfitCell { get; set; }
    public string? SalaryProfitCell { get; set; }
    public decimal? CompanyProfitPercentage { get; set; }
    public decimal? SalaryProfitPercentage { get; set; }
}

public class SpreadsheetSuggestedMappingDto
{
    public SpreadsheetProductsMappingDto? Products { get; set; }
    public SpreadsheetRecipesMappingDto? Recipes { get; set; }
    public SpreadsheetGlobalSettingsMappingDto? GlobalSettings { get; set; }
}

public class SpreadsheetInspectResultDto
{
    public string FileName { get; set; } = string.Empty;
    public string DetectedTemplate { get; set; } = "custom"; // planilha-2025 | preciffica-template | custom
    public string DetectedTemplateLabel { get; set; } = "Mapeamento Manual";
    public List<SpreadsheetSheetDto> Sheets { get; set; } = new();
    public SpreadsheetSuggestedMappingDto SuggestedMapping { get; set; } = new();
}

public class ImportProductItemDto
{
    public string Name { get; set; } = string.Empty;
    public decimal PackageQuantity { get; set; }
    public decimal Price { get; set; }
    public string Unit { get; set; } = "g";
    public decimal? UnitWeightGrams { get; set; }
    public string? Supplier { get; set; }
}

public class ImportRecipeIngredientDto
{
    public string ProductName { get; set; } = string.Empty;
    public decimal QuantityUsed { get; set; }
}

public class ImportRecipeItemDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public decimal Yield { get; set; } = 1m;
    public decimal FixedCostsPercentage { get; set; }
    public decimal VariableCostsPercentage { get; set; }
    public decimal ProfitPercentage { get; set; } = 100m;
    public decimal CardFeePercentage { get; set; }
    public decimal PlatformFeePercentage { get; set; }
    public bool ShowInCatalog { get; set; } = true;
    public List<ImportRecipeIngredientDto> Ingredients { get; set; } = new();
}

public class ImportGlobalSettingsDto
{
    public decimal CompanyProfitPercentage { get; set; }
    public decimal SalaryProfitPercentage { get; set; }
    public decimal? DefaultProfitPercentage { get; set; }
    public decimal? DefaultYield { get; set; }
    public decimal? DefaultCardFeePercentage { get; set; }
    public decimal? DefaultPlatformFeePercentage { get; set; }
}

public class ConfirmSpreadsheetImportRequest
{
    public string DuplicateProductStrategy { get; set; } = "skip"; // skip | updatePrice
    public string DuplicateRecipeStrategy { get; set; } = "skip";   // skip | createCopy
    public List<ImportProductItemDto> Products { get; set; } = new();
    public List<ImportRecipeItemDto> Recipes { get; set; } = new();
    public ImportGlobalSettingsDto? GlobalSettings { get; set; }
}

public class ConfirmSpreadsheetImportResultDto
{
    public int ProductsCreated { get; set; }
    public int ProductsUpdated { get; set; }
    public int ProductsSkipped { get; set; }
    public int RecipesCreated { get; set; }
    public int RecipesSkipped { get; set; }
    public bool GlobalSettingsUpdated { get; set; }
    public List<string> Warnings { get; set; } = new();
}
