using System.Globalization;
using ClosedXML.Excel;
using Domain.Contracts.Import;
using Domain.Services;

namespace Infrastructure.Services;

public class ClosedXmlSpreadsheetInspector : ISpreadsheetInspectorService
{
    private const int MaxInspectedRows = 400;
    private const int MaxInspectedColumns = 26;

    public SpreadsheetInspectResultDto Inspect(Stream stream, string fileName)
    {
        using var workbook = new XLWorkbook(stream);
        var sheets = new List<SpreadsheetSheetDto>();

        foreach (var ws in workbook.Worksheets)
        {
            if (ws.Visibility != XLWorksheetVisibility.Visible)
                continue;

            var lastRowUsed = Math.Min(ws.LastRowUsed()?.RowNumber() ?? 0, MaxInspectedRows);
            var lastColUsed = Math.Min(ws.LastColumnUsed()?.ColumnNumber() ?? 0, MaxInspectedColumns);

            var sheetDto = new SpreadsheetSheetDto
            {
                Name = ws.Name,
                RowCount = lastRowUsed,
                ColumnCount = lastColUsed,
            };

            if (lastRowUsed > 0 && lastColUsed > 0)
            {
                for (var r = 1; r <= lastRowUsed; r++)
                {
                    var rowDto = new SpreadsheetRowDto { RowNumber = r };
                    for (var c = 1; c <= lastColUsed; c++)
                    {
                        var cellDto = ReadCellDto(ws.Cell(r, c), r, c);
                        if (cellDto != null)
                            rowDto.Cells.Add(cellDto);
                    }

                    if (rowDto.Cells.Count > 0)
                        sheetDto.Rows.Add(rowDto);
                }
            }

            sheets.Add(sheetDto);
        }

        var (template, label, suggested) = DetectTemplateAndMapping(sheets);

        return new SpreadsheetInspectResultDto
        {
            FileName = fileName,
            DetectedTemplate = template,
            DetectedTemplateLabel = label,
            Sheets = sheets,
            SuggestedMapping = suggested,
        };
    }

    public byte[] GenerateTemplateWorkbook()
    {
        using var workbook = new XLWorkbook();

        // Aba 1: Insumos
        var insumos = workbook.Worksheets.Add("Insumos");
        var headers = new[] { "Nome do Insumo", "Qtd. Embalagem", "Preço (R$)", "Unidade (g, ml, un)", "Fornecedor" };
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = insumos.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#059669");
            cell.Style.Font.FontColor = XLColor.White;
        }

        var sampleProducts = new (string Name, int Qty, decimal Price, string Unit, string Supplier)[]
        {
            ("Leite Condensado", 395, 7.50m, "g", "Atacadão"),
            ("Creme de Leite", 200, 3.80m, "g", "Atacadão"),
            ("Chocolate em Pó 50%", 1000, 42.00m, "g", "Distribuidora Doce"),
            ("Manteiga sem Sal", 200, 12.90m, "g", "Mercado Local"),
            ("Caixa para Doces", 1, 4.50m, "un", "Embalagens Centro"),
        };

        for (var i = 0; i < sampleProducts.Length; i++)
        {
            var row = i + 2;
            var item = sampleProducts[i];
            insumos.Cell(row, 1).Value = item.Name;
            insumos.Cell(row, 2).Value = item.Qty;
            insumos.Cell(row, 3).Value = item.Price;
            insumos.Cell(row, 3).Style.NumberFormat.Format = "#,##0.00";
            insumos.Cell(row, 4).Value = item.Unit;
            insumos.Cell(row, 5).Value = item.Supplier;
        }
        insumos.Columns().AdjustToContents();

        // Aba 2: Receita Exemplo
        var receita = workbook.Worksheets.Add("Receita Exemplo");
        receita.Cell("A1").Value = "MODELO PRECIFFICA — FICHA TÉCNICA";
        receita.Cell("A1").Style.Font.Bold = true;
        receita.Cell("A1").Style.Font.FontSize = 13;
        receita.Cell("A1").Style.Font.FontColor = XLColor.FromHtml("#065F46");

        receita.Cell("A2").Value = "Nome da Receita";
        receita.Cell("B2").Value = "Brigadeiro Gourmet (Exemplo)";
        receita.Cell("A3").Value = "Categoria";
        receita.Cell("B3").Value = "Docinhos";
        receita.Cell("A4").Value = "Descrição";
        receita.Cell("B4").Value = "Receita modelo pronta para copiar para outras abas.";

        var paramRows = new (int Row, string Label, double Val, string? NumFormat)[]
        {
            (2, "Custos Fixos e Variáveis (%)", 0.30, "0.0%"),
            (3, "Lucro Geral (%)", 1.00, "0.0%"),
            (4, "Rendimento (unid.)", 50, "0"),
            (5, "Taxa Cartão (%)", 0.02, "0.00%"),
            (6, "Taxa Plataforma / iFood (%)", 0.12, "0.00%"),
            (7, "Lucro Empresa (%)", 0.10, "0.0%"),
            (8, "Lucro Salário (%)", 0.90, "0.0%"),
        };

        foreach (var (r, lbl, val, fmt) in paramRows)
        {
            receita.Cell(r, 4).Value = lbl;
            receita.Cell(r, 4).Style.Font.Bold = true;
            receita.Cell(r, 5).Value = val;
            if (fmt != null)
                receita.Cell(r, 5).Style.NumberFormat.Format = fmt;
        }

        receita.Cell("A10").Value = "Insumo";
        receita.Cell("B10").Value = "Qtd. Usada";
        foreach (var addr in new[] { "A10", "B10" })
        {
            receita.Cell(addr).Style.Font.Bold = true;
            receita.Cell(addr).Style.Fill.BackgroundColor = XLColor.FromHtml("#059669");
            receita.Cell(addr).Style.Font.FontColor = XLColor.White;
        }

        var sampleIngredients = new (string Name, double Qty)[]
        {
            ("Leite Condensado", 395),
            ("Creme de Leite", 200),
            ("Chocolate em Pó 50%", 60),
            ("Manteiga sem Sal", 20),
            ("Caixa para Doces", 1),
        };

        for (var i = 0; i < sampleIngredients.Length; i++)
        {
            var row = 11 + i;
            receita.Cell(row, 1).Value = sampleIngredients[i].Name;
            receita.Cell(row, 2).Value = sampleIngredients[i].Qty;
        }

        receita.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static SpreadsheetCellDto? ReadCellDto(IXLCell cell, int row, int col)
    {
        XLCellValue rawValue = Blank.Value;

        if (cell.HasFormula)
        {
            var cached = cell.CachedValue;
            if (!cached.IsBlank && !cached.IsError)
            {
                rawValue = cached;
            }
            else
            {
                try
                {
                    var evaluated = cell.Value;
                    if (!evaluated.IsBlank && !evaluated.IsError)
                        rawValue = evaluated;
                }
                catch
                {
                    // Cached formula value missing or unsupported formula in ClosedXML
                }
            }
        }
        else
        {
            var direct = cell.Value;
            if (!direct.IsBlank && !direct.IsError)
                rawValue = direct;
        }

        if (rawValue.IsBlank)
            return null;

        decimal? numeric = null;
        string? text = null;

        if (rawValue.IsNumber)
        {
            var d = rawValue.GetNumber();
            if (!double.IsNaN(d)
                && !double.IsInfinity(d)
                && d >= (double)decimal.MinValue
                && d <= (double)decimal.MaxValue)
            {
                numeric = Convert.ToDecimal(d);
            }
        }
        else if (rawValue.IsText)
        {
            var s = rawValue.GetText().Trim();
            if (string.IsNullOrEmpty(s))
                return null;
            text = s;
            if (TryParsePtBrOrInvariantDecimal(s, out var parsedNum))
                numeric = parsedNum;
        }
        else if (rawValue.IsDateTime)
        {
            try
            {
                text = rawValue.GetDateTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (ex is ArgumentException or OverflowException)
            {
                try
                {
                    text = rawValue.GetUnifiedNumber().ToString(CultureInfo.InvariantCulture);
                }
                catch
                {
                    text = null;
                }
            }
        }
        else if (rawValue.IsBoolean)
        {
            text = rawValue.GetBoolean() ? "Sim" : "Não";
        }
        else
        {
            var s = rawValue.ToString().Trim();
            if (string.IsNullOrEmpty(s))
                return null;
            text = s;
        }

        var numFormat = cell.Style.NumberFormat.Format ?? string.Empty;
        var isPct = numFormat.Contains('%', StringComparison.Ordinal);

        string formatted;
        try
        {
            formatted = cell.GetFormattedString();
            if (string.IsNullOrWhiteSpace(formatted))
                formatted = FormatFallback(numeric, text, isPct);
        }
        catch
        {
            formatted = FormatFallback(numeric, text, isPct);
        }

        if (string.IsNullOrWhiteSpace(formatted) && !numeric.HasValue && string.IsNullOrWhiteSpace(text))
            return null;

        return new SpreadsheetCellDto
        {
            Address = cell.Address.ToStringRelative(false),
            Row = row,
            Column = col,
            ColumnLetter = ColumnNumberToLetter(col),
            TextValue = text,
            NumericValue = numeric,
            FormattedValue = formatted.Trim(),
            IsPercentage = isPct,
        };
    }

    private static string FormatFallback(decimal? numeric, string? text, bool isPct)
    {
        if (numeric.HasValue)
        {
            if (isPct)
                return $"{(numeric.Value <= 2m ? numeric.Value * 100m : numeric.Value):0.##}%";
            return numeric.Value.ToString("0.####", CultureInfo.GetCultureInfo("pt-BR"));
        }
        return text ?? string.Empty;
    }

    private static bool TryParsePtBrOrInvariantDecimal(string raw, out decimal result)
    {
        var cleaned = raw.Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("%", string.Empty, StringComparison.Ordinal)
            .Trim();

        if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.GetCultureInfo("pt-BR"), out result))
            return true;

        return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
    }

    private static string ColumnNumberToLetter(int col)
    {
        var result = string.Empty;
        var n = col;
        while (n > 0)
        {
            var rem = (n - 1) % 26;
            result = (char)('A' + rem) + result;
            n = (n - 1) / 26;
        }
        return result;
    }

    private static (string Template, string Label, SpreadsheetSuggestedMappingDto Mapping) DetectTemplateAndMapping(
        List<SpreadsheetSheetDto> sheets)
    {
        // 1. Check Preciffica official template
        var precifficaRecipeSheets = sheets
            .Where(s => SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "A1")).Contains("modelo preciffica"))
            .ToList();

        var precifficaProductsSheet = sheets.FirstOrDefault(s =>
            SpreadsheetTextNormalizer.NormalizeKey(s.Name) == "insumos" &&
            SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "A1")).Contains("insumo") &&
            SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "C1")).Contains("preco"));

        if (precifficaRecipeSheets.Count > 0 || (precifficaProductsSheet != null && sheets.Any(s =>
            SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "A1")).Contains("ficha tecnica"))))
        {
            var templateSheet = precifficaRecipeSheets.FirstOrDefault();
            var suggested = new SpreadsheetSuggestedMappingDto
            {
                Products = precifficaProductsSheet != null
                    ? new SpreadsheetProductsMappingDto
                    {
                        SheetName = precifficaProductsSheet.Name,
                        StartRow = 2,
                        NameColumn = "A",
                        PackageQuantityColumn = "B",
                        PriceColumn = "C",
                        UnitColumn = "D",
                        SupplierColumn = "E",
                    }
                    : null,
                Recipes = precifficaRecipeSheets.Count > 0
                    ? new SpreadsheetRecipesMappingDto
                    {
                        SheetNames = precifficaRecipeSheets.Select(s => s.Name).ToList(),
                        TemplateSheetName = templateSheet!.Name,
                        NameCell = "B2",
                        CategoryCell = "B3",
                        DescriptionCell = "B4",
                        IngredientsStartRow = 11,
                        IngredientNameColumn = "A",
                        IngredientQuantityColumn = "B",
                        FixedCostsCell = "E2",
                        ProfitCell = "E3",
                        YieldCell = "E4",
                        CardFeeCell = "E5",
                        PlatformFeeCell = "E6",
                    }
                    : null,
                GlobalSettings = templateSheet != null
                    ? BuildGlobalSettingsSuggestion(templateSheet, "E7", "E8")
                    : null,
            };

            return ("preciffica-template", "Modelo Preciffica Reconhecido", suggested);
        }

        // 2. Check Planilha 2025 pattern
        var planilha2025Products = sheets.FirstOrDefault(s =>
        {
            var a4 = SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "A4"));
            var b4 = SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "B4"));
            var c4 = SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "C4"));
            return (SpreadsheetTextNormalizer.NormalizeKey(s.Name) == "produtos" ||
                    SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "A2")) == "produtos") &&
                   (a4.Contains("ingrediente") || a4.Contains("insumo")) &&
                   b4.Contains("embalagem") &&
                   c4.Contains("preco");
        });

        var planilha2025Recipes = sheets.Where(s =>
        {
            var a2 = SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "A2"));
            var a4 = SpreadsheetTextNormalizer.NormalizeKey(GetTextAt(s, "A4"));
            return a2.Contains("registro precificacao") && a4.Contains("insumo");
        }).ToList();

        if (planilha2025Products != null || planilha2025Recipes.Count > 0)
        {
            var preferredTemplateSheet = planilha2025Recipes.FirstOrDefault(s =>
                SpreadsheetTextNormalizer.NormalizeKey(s.Name) != "precificacao")
                ?? planilha2025Recipes.FirstOrDefault();

            var suggested = new SpreadsheetSuggestedMappingDto
            {
                Products = planilha2025Products != null
                    ? new SpreadsheetProductsMappingDto
                    {
                        SheetName = planilha2025Products.Name,
                        StartRow = 5,
                        NameColumn = "A",
                        PackageQuantityColumn = "B",
                        PriceColumn = "C",
                        UnitColumn = null,
                        SupplierColumn = null,
                    }
                    : null,
                Recipes = planilha2025Recipes.Count > 0
                    ? new SpreadsheetRecipesMappingDto
                    {
                        SheetNames = planilha2025Recipes.Select(s => s.Name).ToList(),
                        TemplateSheetName = preferredTemplateSheet!.Name,
                        NameCell = "A3",
                        UseSheetNameAsRecipeName = false,
                        IngredientsStartRow = 5,
                        IngredientsEndRow = 54,
                        IngredientNameColumn = "A",
                        IngredientQuantityColumn = "D",
                        FixedCostsCell = "G6",
                        ProfitCell = "G8",
                        CardFeeCell = "H16",
                        PlatformFeeCell = "H16",
                        YieldCell = "H18",
                    }
                    : null,
                GlobalSettings = preferredTemplateSheet != null
                    ? BuildGlobalSettingsSuggestion(preferredTemplateSheet, "H13", "H14")
                    : null,
            };

            return ("planilha-2025", "Planilha 2025 Reconhecida (Auto-Match)", suggested);
        }

        // 3. Custom heuristic mapping by Portuguese header keywords
        var customSuggested = new SpreadsheetSuggestedMappingDto
        {
            Products = DetectCustomProductsMapping(sheets),
        };
        return ("custom", "Planilha Personalizada (Mapeamento Visual)", customSuggested);
    }

    private static SpreadsheetGlobalSettingsMappingDto? BuildGlobalSettingsSuggestion(
        SpreadsheetSheetDto sheet,
        string companyCell,
        string salaryCell)
    {
        var companyPct = ExtractPercentage(GetCellAt(sheet, companyCell));
        var salaryPct = ExtractPercentage(GetCellAt(sheet, salaryCell));
        return new SpreadsheetGlobalSettingsMappingDto
        {
            SourceSheetName = sheet.Name,
            CompanyProfitCell = companyCell,
            SalaryProfitCell = salaryCell,
            CompanyProfitPercentage = companyPct,
            SalaryProfitPercentage = salaryPct,
        };
    }

    private static SpreadsheetProductsMappingDto? DetectCustomProductsMapping(List<SpreadsheetSheetDto> sheets)
    {
        foreach (var sheet in sheets)
        {
            foreach (var row in sheet.Rows.Where(r => r.RowNumber <= 12))
            {
                string? nameCol = null;
                string? qtyCol = null;
                string? priceCol = null;
                string? unitCol = null;
                string? supplierCol = null;

                foreach (var cell in row.Cells)
                {
                    var key = SpreadsheetTextNormalizer.NormalizeKey(cell.FormattedValue);
                    if (string.IsNullOrEmpty(key)) continue;

                    if (nameCol == null && (key.Contains("ingrediente") || key.Contains("insumo") || key.Contains("produto") || key == "nome" || key.Contains("item")))
                        nameCol = cell.ColumnLetter;
                    else if (qtyCol == null && (key.Contains("embalagem") || key.Contains("peso") || key.Contains("qtd") || key.Contains("quantidade")))
                        qtyCol = cell.ColumnLetter;
                    else if (priceCol == null && (key.Contains("preco") || key.Contains("valor") || key.Contains("custo")))
                        priceCol = cell.ColumnLetter;
                    else if (unitCol == null && (key.Contains("unidade") || key == "un" || key == "medida"))
                        unitCol = cell.ColumnLetter;
                    else if (supplierCol == null && key.Contains("fornecedor"))
                        supplierCol = cell.ColumnLetter;
                }

                if (nameCol != null && (qtyCol != null || priceCol != null))
                {
                    return new SpreadsheetProductsMappingDto
                    {
                        SheetName = sheet.Name,
                        StartRow = row.RowNumber + 1,
                        NameColumn = nameCol,
                        PackageQuantityColumn = qtyCol,
                        PriceColumn = priceCol,
                        UnitColumn = unitCol,
                        SupplierColumn = supplierCol,
                    };
                }
            }
        }

        return null;
    }

    private static SpreadsheetCellDto? GetCellAt(SpreadsheetSheetDto sheet, string address)
    {
        foreach (var row in sheet.Rows)
        {
            var match = row.Cells.FirstOrDefault(c => string.Equals(c.Address, address, StringComparison.OrdinalIgnoreCase));
            if (match != null) return match;
        }
        return null;
    }

    private static string? GetTextAt(SpreadsheetSheetDto sheet, string address) =>
        GetCellAt(sheet, address)?.FormattedValue;

    private static decimal? ExtractPercentage(SpreadsheetCellDto? cell)
    {
        if (cell?.NumericValue == null) return null;
        var val = cell.NumericValue.Value;
        if (cell.IsPercentage || val <= 2m)
            val *= 100m;
        return Math.Round(val, 2);
    }
}
