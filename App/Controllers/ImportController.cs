using Application.Handlers.Import;
using Domain.Contracts.Import;
using Domain.Results;
using Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
[Route("api/import/spreadsheet")]
public class ImportController : BaseApiController
{
    private const long MaxSpreadsheetBytes = 10 * 1024 * 1024; // 10 MB

    private readonly ISpreadsheetInspectorService _inspector;
    private readonly ConfirmSpreadsheetImportHandler _confirmHandler;

    public ImportController(
        ISpreadsheetInspectorService inspector,
        ConfirmSpreadsheetImportHandler confirmHandler)
    {
        _inspector = inspector;
        _confirmHandler = confirmHandler;
    }

    [HttpPost("inspect")]
    [RequestSizeLimit(MaxSpreadsheetBytes)]
    public async Task<IActionResult> InspectSpreadsheet(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ResultsData<SpreadsheetInspectResultDto>.Error("Selecione uma planilha .xlsx para analisar."));

        if (file.Length > MaxSpreadsheetBytes)
            return BadRequest(ResultsData<SpreadsheetInspectResultDto>.Error("A planilha excede o limite máximo de 10 MB."));

        var ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
        if (ext != ".xlsx")
            return BadRequest(ResultsData<SpreadsheetInspectResultDto>.Error("Formato inválido. Envie um arquivo .xlsx válido."));

        try
        {
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms, cancellationToken);
            ms.Position = 0;

            var inspected = _inspector.Inspect(ms, file.FileName ?? "planilha.xlsx");
            if (inspected.Sheets.Count == 0)
                return BadRequest(ResultsData<SpreadsheetInspectResultDto>.Error("Nenhuma aba visível encontrada na planilha."));

            return Ok(ResultsData<SpreadsheetInspectResultDto>.Success(inspected));
        }
        catch (Exception)
        {
            return BadRequest(ResultsData<SpreadsheetInspectResultDto>.Error(
                "Não foi possível ler o arquivo .xlsx. Verifique se a planilha não está corrompida ou protegida por senha."));
        }
    }

    [HttpPost("inspect-csv")]
    [RequestSizeLimit(MaxSpreadsheetBytes)]
    public async Task<IActionResult> InspectCsv(
        IFormFile? file,
        [FromServices] Infrastructure.Services.TolerantCsvParser csvParser,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ResultsData<CsvInspectResultDto>.Error("Selecione um arquivo .csv para analisar."));

        if (file.Length > MaxSpreadsheetBytes)
            return BadRequest(ResultsData<CsvInspectResultDto>.Error("O arquivo excede o limite máximo de 10 MB."));

        var ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
        if (ext != ".csv")
            return BadRequest(ResultsData<CsvInspectResultDto>.Error("Formato inválido. Envie um arquivo .csv válido."));

        try
        {
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms, cancellationToken);
            ms.Position = 0;

            var parsed = csvParser.Parse(ms, file.FileName ?? "planilha.csv");
            return Ok(ResultsData<CsvInspectResultDto>.Success(parsed));
        }
        catch (Exception)
        {
            return BadRequest(ResultsData<CsvInspectResultDto>.Error(
                "Não foi possível ler o arquivo .csv. Verifique a codificação (UTF-8) e tente novamente."));
        }
    }

    [HttpGet("template")]
    public IActionResult DownloadTemplate()
    {
        var bytes = _inspector.GenerateTemplateWorkbook();
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "modelo-preciffica.xlsx");
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> ConfirmImport(
        [FromBody] ConfirmSpreadsheetImportRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _confirmHandler.Handle(request, cancellationToken);
        return FromResult(result);
    }
}
