namespace Domain.Contracts.CashFlow;

public class CashFlowEntryDto
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "Entrada";
    public decimal Amount { get; set; }
    public string? Category { get; set; }
    public int? OrderId { get; set; }
    public string Source { get; set; } = "Manual";
    public DateTime CreatedAt { get; set; }
}

public class CashFlowMonthSummaryDto
{
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
    public decimal Balance { get; set; }
}

public class CashFlowSummaryDto
{
    public int Year { get; set; }
    public List<CashFlowMonthSummaryDto> Months { get; set; } = new();
    public decimal TotalIncome { get; set; }
    public decimal TotalExpense { get; set; }
    public decimal TotalBalance { get; set; }
}

public class SaveCashFlowEntryRequest
{
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "Entrada";
    public decimal Amount { get; set; }
    public string? Category { get; set; }
    public int? OrderId { get; set; }
}

public class BulkImportCashFlowItemRequest
{
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "Entrada";
    public decimal Amount { get; set; }
    public string? Category { get; set; }
}

public class BulkImportCashFlowRequest
{
    public List<BulkImportCashFlowItemRequest> Entries { get; set; } = new();
}

public class CashFlowBulkImportResultDto
{
    public int ImportedCount { get; set; }
}
