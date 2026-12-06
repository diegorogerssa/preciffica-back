using Domain.Contracts.Import;

namespace Domain.Services;

public interface ISpreadsheetInspectorService
{
    SpreadsheetInspectResultDto Inspect(Stream stream, string fileName);
    byte[] GenerateTemplateWorkbook();
}
