namespace Domain.Contracts.Common;

public class BulkDeleteRequest
{
    public List<int> Ids { get; set; } = new();
}

public class BulkDeleteSkippedItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public class BulkDeleteResultDto
{
    public int DeletedCount { get; set; }
    public List<BulkDeleteSkippedItemDto> SkippedItems { get; set; } = new();
}
