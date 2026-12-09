namespace Domain.Contracts.Import;

public class CsvFieldAlertDto
{
    public string Field { get; set; } = string.Empty;
    public string AlertType { get; set; } = string.Empty; // invalid_number | required_empty | invalid_date | duplicate | nan_value
    public string Message { get; set; } = string.Empty;
    public string? OriginalValue { get; set; }
}

public class CsvProductReviewItemDto
{
    public int RowNumber { get; set; }
    public string Status { get; set; } = "VALIDO"; // VALIDO | PENDENTE_REVISAO
    public string? Name { get; set; }
    public decimal? PackageQuantity { get; set; }
    public decimal? Price { get; set; }
    public string Unit { get; set; } = "g";
    public string? DuplicateGroupKey { get; set; }
    public List<CsvFieldAlertDto> Alerts { get; set; } = new();
}

public class CsvRecipeIngredientReviewDto
{
    public int RowNumber { get; set; }
    public string Status { get; set; } = "VALIDO";
    public string? ProductName { get; set; }
    public decimal? PackageQuantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? QuantityUsed { get; set; }
    public decimal? Cost { get; set; }
    public List<CsvFieldAlertDto> Alerts { get; set; } = new();
}

public class CsvRecipeReviewItemDto
{
    public int RowNumber { get; set; }
    public string Status { get; set; } = "VALIDO";
    public string? Name { get; set; }
    public decimal? Yield { get; set; }
    public decimal? Cost { get; set; }
    public decimal? SuggestedPrice { get; set; }
    public bool HasOriginalNaN { get; set; }
    public string? DuplicateGroupKey { get; set; }
    public List<CsvRecipeIngredientReviewDto> Ingredients { get; set; } = new();
    public List<CsvFieldAlertDto> Alerts { get; set; } = new();
}

public class CsvCashFlowReviewItemDto
{
    public int RowNumber { get; set; }
    public string Status { get; set; } = "VALIDO";
    public string? Month { get; set; }
    public string? Date { get; set; }
    public string? OriginalDateText { get; set; }
    public string? Description { get; set; }
    public decimal? Income { get; set; }
    public decimal? Expense { get; set; }
    public List<CsvFieldAlertDto> Alerts { get; set; } = new();
}

public class CsvInspectResultDto
{
    public string FileName { get; set; } = string.Empty;
    public List<CsvProductReviewItemDto> Products { get; set; } = new();
    public List<CsvRecipeReviewItemDto> Recipes { get; set; } = new();
    public List<CsvCashFlowReviewItemDto> CashFlowEntries { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public int ValidCount { get; set; }
    public int PendingCount { get; set; }
}
