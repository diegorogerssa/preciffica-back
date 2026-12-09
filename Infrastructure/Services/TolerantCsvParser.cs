using System.Globalization;
using System.Text;
using Domain.Contracts.Import;

namespace Infrastructure.Services;

public class TolerantCsvParser
{
    private enum SectionMode
    {
        None,
        Products,
        Recipes,
        CashFlow
    }

    private static readonly HashSet<string> MonthNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "janeiro", "fevereiro", "março", "marco", "abril", "maio", "junho",
        "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"
    };

    public CsvInspectResultDto Parse(Stream csvStream, string fileName)
    {
        using var reader = new StreamReader(csvStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var content = reader.ReadToEnd();
        return ParseText(content, fileName);
    }

    public CsvInspectResultDto ParseText(string content, string fileName)
    {
        var result = new CsvInspectResultDto { FileName = fileName };
        var lines = SplitLogicalCsvLines(content);

        var mode = SectionMode.None;
        CsvRecipeReviewItemDto? currentRecipe = null;
        var inRecipeIngredients = false;

        for (int idx = 0; idx < lines.Count; idx++)
        {
            var rowNumber = idx + 1;
            var cells = ParseCsvRow(lines[idx]);
            var cleaned = cells.Select(CleanCell).ToList();

            if (IsIgnorablePaddingRow(cleaned))
                continue;

            // Detect section markers
            if (IsProductsMarker(cleaned))
            {
                FlushRecipe(currentRecipe, result);
                currentRecipe = null;
                inRecipeIngredients = false;
                mode = SectionMode.Products;
                continue;
            }

            if (IsCashFlowMarker(cleaned))
            {
                FlushRecipe(currentRecipe, result);
                currentRecipe = null;
                inRecipeIngredients = false;
                mode = SectionMode.CashFlow;
                continue;
            }

            if (IsRecipesMarker(cleaned))
            {
                FlushRecipe(currentRecipe, result);
                currentRecipe = null;
                inRecipeIngredients = false;
                mode = SectionMode.Recipes;
                continue;
            }

            if (IsRecipeIngredientsHeader(cleaned))
            {
                mode = SectionMode.Recipes;
                inRecipeIngredients = true;
                continue;
            }

            // Ignore anything before the first recognized section marker
            if (mode == SectionMode.None)
                continue;

            switch (mode)
            {
                case SectionMode.Products:
                    ParseProductRow(rowNumber, cleaned, result);
                    break;

                case SectionMode.Recipes:
                    ParseRecipeRow(rowNumber, cleaned, ref currentRecipe, ref inRecipeIngredients, result);
                    break;

                case SectionMode.CashFlow:
                    ParseCashFlowRow(rowNumber, cleaned, result);
                    break;
            }
        }

        FlushRecipe(currentRecipe, result);

        MarkDuplicates(result);

        result.ValidCount =
            result.Products.Count(p => p.Status == "VALIDO") +
            result.Recipes.Count(r => r.Status == "VALIDO") +
            result.CashFlowEntries.Count(c => c.Status == "VALIDO");

        result.PendingCount =
            result.Products.Count(p => p.Status == "PENDENTE_REVISAO") +
            result.Recipes.Count(r => r.Status == "PENDENTE_REVISAO") +
            result.CashFlowEntries.Count(c => c.Status == "PENDENTE_REVISAO");

        return result;
    }

    private static void ParseProductRow(int rowNumber, List<string?> cells, CsvInspectResultDto result)
    {
        var name = GetCell(cells, 0);
        var qtyRaw = GetCell(cells, 1);
        var priceRaw = GetCell(cells, 2);

        // Loose header/title row without qty & price (e.g. "MASSA PODRE,,,,,,,,")
        if (name != null && qtyRaw == null && priceRaw == null && cells.Skip(3).All(c => c == null))
        {
            if (IsKnownSectionBanner(name))
                return;
        }

        var item = new CsvProductReviewItemDto
        {
            RowNumber = rowNumber,
            Name = name,
            Unit = "g"
        };

        if (string.IsNullOrWhiteSpace(name))
        {
            item.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "name",
                AlertType = "required_empty",
                Message = "Nome do ingrediente está vazio."
            });
        }

        if (string.IsNullOrWhiteSpace(qtyRaw))
        {
            item.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "packageQuantity",
                AlertType = "required_empty",
                Message = "Quantidade da embalagem está vazia."
            });
        }
        else if (TryParseFlexibleDecimal(qtyRaw, out var qtyVal, out var isNaN))
        {
            if (isNaN)
            {
                item.Alerts.Add(new CsvFieldAlertDto
                {
                    Field = "packageQuantity",
                    AlertType = "nan_value",
                    Message = "Quantidade contém NaN.",
                    OriginalValue = qtyRaw
                });
            }
            else if (qtyVal <= 0m)
            {
                item.Alerts.Add(new CsvFieldAlertDto
                {
                    Field = "packageQuantity",
                    AlertType = "invalid_number",
                    Message = $"Quantidade inválida ('{qtyRaw}'). Deve ser maior que zero.",
                    OriginalValue = qtyRaw
                });
            }
            else
            {
                item.PackageQuantity = qtyVal;
            }
        }
        else
        {
            item.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "packageQuantity",
                AlertType = "invalid_number",
                Message = $"Valor numérico inválido ('{qtyRaw}'). Informe apenas números.",
                OriginalValue = qtyRaw
            });
        }

        if (string.IsNullOrWhiteSpace(priceRaw))
        {
            item.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "price",
                AlertType = "required_empty",
                Message = "Preço pago está vazio."
            });
        }
        else if (TryParseFlexibleDecimal(priceRaw, out var priceVal, out var isPriceNaN))
        {
            if (isPriceNaN)
            {
                item.Alerts.Add(new CsvFieldAlertDto
                {
                    Field = "price",
                    AlertType = "nan_value",
                    Message = "Preço contém NaN.",
                    OriginalValue = priceRaw
                });
            }
            else if (priceVal < 0m)
            {
                item.Alerts.Add(new CsvFieldAlertDto
                {
                    Field = "price",
                    AlertType = "invalid_number",
                    Message = $"Preço inválido ('{priceRaw}').",
                    OriginalValue = priceRaw
                });
            }
            else
            {
                item.Price = Math.Round(priceVal, 2);
            }
        }
        else
        {
            item.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "price",
                AlertType = "invalid_number",
                Message = $"Valor numérico inválido ('{priceRaw}'). Informe apenas números.",
                OriginalValue = priceRaw
            });
        }

        item.Status = item.Alerts.Count > 0 ? "PENDENTE_REVISAO" : "VALIDO";
        result.Products.Add(item);
    }

    private static void ParseRecipeRow(
        int rowNumber,
        List<string?> cells,
        ref CsvRecipeReviewItemDto? currentRecipe,
        ref bool inIngredients,
        CsvInspectResultDto result)
    {
        var col0 = GetCell(cells, 0);
        var col1 = GetCell(cells, 1);
        var col2 = GetCell(cells, 2);
        var col3 = GetCell(cells, 3);
        var col4 = GetCell(cells, 4);

        var hasAnyNaN = cells.Any(IsNaNLiteral);

        // Summary / footer lines inside a recipe block (e.g. "CUSTO TOTAL", "PREÇO DE VENDA", "RENDIMENTO")
        var norm0 = NormalizeMarker(col0);
        if (norm0.Contains("CUSTO TOTAL") || norm0.Contains("PRECO") || norm0.Contains("VENDA") || norm0.Contains("LUCRO") || norm0.Contains("HORA TRABALHADA"))
        {
            inIngredients = false;
            if (currentRecipe != null)
            {
                if (hasAnyNaN)
                {
                    currentRecipe.HasOriginalNaN = true;
                    if (!currentRecipe.Alerts.Any(a => a.AlertType == "nan_value"))
                    {
                        currentRecipe.Alerts.Add(new CsvFieldAlertDto
                        {
                            Field = "suggestedPrice",
                            AlertType = "nan_value",
                            Message = "Os valores calculados continham NaN e precisam de conferência/recálculo."
                        });
                    }
                }
                if (norm0.Contains("CUSTO TOTAL") && TryParseFirstDecimal(cells.Skip(1), out var costVal))
                    currentRecipe.Cost = Math.Round(costVal, 2);
                if ((norm0.Contains("PRECO DE VENDA") || norm0.Contains("SUGERIDO")) && TryParseFirstDecimal(cells.Skip(1), out var priceVal))
                    currentRecipe.SuggestedPrice = Math.Round(priceVal, 2);
            }
            return;
        }

        // Single-column title line -> starts a new recipe or loose warning
        if (col0 != null && col1 == null && col2 == null && col3 == null && col4 == null)
        {
            if (IsKnownSectionBanner(col0))
                return;

            if (currentRecipe != null && currentRecipe.Ingredients.Count == 0 && !currentRecipe.HasOriginalNaN)
            {
                result.Warnings.Add($"Linha {currentRecipe.RowNumber}: '{currentRecipe.Name}' ignorada por estar solta sem ingredientes.");
            }
            else
            {
                FlushRecipe(currentRecipe, result);
            }

            currentRecipe = new CsvRecipeReviewItemDto
            {
                RowNumber = rowNumber,
                Name = col0,
                Yield = 1m
            };
            inIngredients = false;
            return;
        }

        // Ingredient row inside recipe
        if (inIngredients || (col0 != null && (col3 != null || col4 != null || col1 != null)))
        {
            if (currentRecipe == null)
            {
                result.Warnings.Add($"Linha {rowNumber}: '{col0 ?? "(vazia)"}' sem receita pai associada.");
                return;
            }

            var ing = new CsvRecipeIngredientReviewDto
            {
                RowNumber = rowNumber,
                ProductName = col0
            };

            if (string.IsNullOrWhiteSpace(col0))
            {
                ing.Alerts.Add(new CsvFieldAlertDto
                {
                    Field = "productName",
                    AlertType = "required_empty",
                    Message = "Nome do insumo na receita está vazio."
                });
            }

            ParseOptionalNumeric(col1, "packageQuantity", ing.Alerts, v => ing.PackageQuantity = v);
            ParseOptionalNumeric(col2, "price", ing.Alerts, v => ing.Price = v);
            ParseOptionalNumeric(col3, "quantityUsed", ing.Alerts, v => ing.QuantityUsed = v, required: true);
            ParseOptionalNumeric(col4, "cost", ing.Alerts, v => ing.Cost = v);

            if (hasAnyNaN)
            {
                currentRecipe.HasOriginalNaN = true;
            }

            ing.Status = ing.Alerts.Count > 0 ? "PENDENTE_REVISAO" : "VALIDO";
            currentRecipe.Ingredients.Add(ing);
        }
    }

    private static void ParseCashFlowRow(int rowNumber, List<string?> cells, CsvInspectResultDto result)
    {
        var month = GetCell(cells, 0);
        var dateRaw = GetCell(cells, 1);
        var desc = GetCell(cells, 2);
        var inRaw = GetCell(cells, 3);
        var outRaw = GetCell(cells, 4);

        // Ignore summary lines that only contain month label and empty fields
        if (month != null && MonthNames.Contains(month) && dateRaw == null && desc == null && inRaw == null && outRaw == null)
            return;

        if (dateRaw == null && desc == null && inRaw == null && outRaw == null)
            return;

        var entry = new CsvCashFlowReviewItemDto
        {
            RowNumber = rowNumber,
            Month = month,
            OriginalDateText = dateRaw,
            Description = desc
        };

        if (string.IsNullOrWhiteSpace(dateRaw))
        {
            entry.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "date",
                AlertType = "required_empty",
                Message = "Data do lançamento está vazia."
            });
        }
        else if (TryParseFlexibleDate(dateRaw, out var parsedDate))
        {
            entry.Date = parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        else
        {
            entry.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "date",
                AlertType = "invalid_date",
                Message = $"Data inválida ou malformada ('{dateRaw}'). Selecione a data correta.",
                OriginalValue = dateRaw
            });
        }

        if (string.IsNullOrWhiteSpace(desc))
        {
            entry.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "description",
                AlertType = "required_empty",
                Message = "Descrição do lançamento está vazia."
            });
        }

        ParseOptionalNumeric(inRaw, "income", entry.Alerts, v => entry.Income = v);
        ParseOptionalNumeric(outRaw, "expense", entry.Alerts, v => entry.Expense = v);

        entry.Status = entry.Alerts.Count > 0 ? "PENDENTE_REVISAO" : "VALIDO";
        result.CashFlowEntries.Add(entry);
    }

    private static void FlushRecipe(CsvRecipeReviewItemDto? recipe, CsvInspectResultDto result)
    {
        if (recipe == null) return;
        if (recipe.Ingredients.Count == 0 && !recipe.HasOriginalNaN)
        {
            result.Warnings.Add($"Linha {recipe.RowNumber}: '{recipe.Name}' ignorada por não possuir ingredientes.");
            return;
        }

        if (recipe.Ingredients.Any(i => i.Status == "PENDENTE_REVISAO") && !recipe.Alerts.Any())
        {
            recipe.Alerts.Add(new CsvFieldAlertDto
            {
                Field = "ingredients",
                AlertType = "required_empty",
                Message = "Esta receita possui ingredientes pendentes de revisão."
            });
        }

        recipe.Status = recipe.Alerts.Count > 0 || recipe.Ingredients.Any(i => i.Status == "PENDENTE_REVISAO")
            ? "PENDENTE_REVISAO"
            : "VALIDO";

        result.Recipes.Add(recipe);
    }

    private static void MarkDuplicates(CsvInspectResultDto result)
    {
        foreach (var group in result.Products
            .Where(p => !string.IsNullOrWhiteSpace(p.Name))
            .GroupBy(p => NormalizeKey(p.Name!)))
        {
            var items = group.ToList();
            if (items.Count <= 1) continue;
            foreach (var item in items)
            {
                item.DuplicateGroupKey = group.Key;
                item.Alerts.Add(new CsvFieldAlertDto
                {
                    Field = "name",
                    AlertType = "duplicate",
                    Message = $"Registro duplicado ({items.Count}x). Escolha Sobrescrever, Manter o primeiro ou Renomear."
                });
                item.Status = "PENDENTE_REVISAO";
            }
        }

        foreach (var group in result.Recipes
            .Where(r => !string.IsNullOrWhiteSpace(r.Name))
            .GroupBy(r => NormalizeKey(r.Name!)))
        {
            var items = group.ToList();
            if (items.Count <= 1) continue;
            foreach (var item in items)
            {
                item.DuplicateGroupKey = group.Key;
                item.Alerts.Add(new CsvFieldAlertDto
                {
                    Field = "name",
                    AlertType = "duplicate",
                    Message = $"Receita duplicada ({items.Count}x). Escolha Sobrescrever, Manter o primeiro ou Renomear."
                });
                item.Status = "PENDENTE_REVISAO";
            }
        }
    }

    private static void ParseOptionalNumeric(
        string? raw,
        string field,
        List<CsvFieldAlertDto> alerts,
        Action<decimal?> assign,
        bool required = false)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (required)
            {
                alerts.Add(new CsvFieldAlertDto
                {
                    Field = field,
                    AlertType = "required_empty",
                    Message = "Campo numérico obrigatório está vazio."
                });
            }
            assign(null);
            return;
        }

        if (TryParseFlexibleDecimal(raw, out var val, out var isNaN))
        {
            if (isNaN)
            {
                assign(null);
                alerts.Add(new CsvFieldAlertDto
                {
                    Field = field,
                    AlertType = "nan_value",
                    Message = "Valor contém NaN e precisa de conferência.",
                    OriginalValue = raw
                });
                return;
            }
            assign(val);
            return;
        }

        alerts.Add(new CsvFieldAlertDto
        {
            Field = field,
            AlertType = "invalid_number",
            Message = $"Valor numérico inválido ('{raw}'). Informe apenas números.",
            OriginalValue = raw
        });
    }

    private static bool TryParseFirstDecimal(IEnumerable<string?> cells, out decimal value)
    {
        foreach (var cell in cells)
        {
            if (TryParseFlexibleDecimal(cell, out var parsed, out var isNaN) && !isNaN)
            {
                value = parsed;
                return true;
            }
        }
        value = 0m;
        return false;
    }

    internal static bool TryParseFlexibleDecimal(string? raw, out decimal value, out bool isNaN)
    {
        value = 0m;
        isNaN = false;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var trimmed = raw.Trim();
        if (IsNaNLiteral(trimmed))
        {
            isNaN = true;
            return true;
        }

        trimmed = trimmed.Replace("R$", "", StringComparison.OrdinalIgnoreCase).Trim();
        if (trimmed.Contains(',') && trimmed.Contains('.'))
        {
            var lastDot = trimmed.LastIndexOf('.');
            var lastComma = trimmed.LastIndexOf(',');
            trimmed = lastDot > lastComma
                ? trimmed.Replace(",", "")
                : trimmed.Replace(".", "").Replace(',', '.');
        }
        else if (trimmed.Contains(','))
        {
            trimmed = trimmed.Replace(',', '.');
        }

        return decimal.TryParse(trimmed, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal static bool TryParseFlexibleDate(string raw, out DateTime date)
    {
        date = default;
        var trimmed = raw.Trim();
        var formats = new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" };
        if (DateTime.TryParseExact(trimmed, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            if (parsed.Year is >= 1900 and <= 2100)
            {
                date = parsed;
                return true;
            }
        }
        return false;
    }

    private static bool IsNaNLiteral(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var norm = value.Trim();
        return norm.Equals("NaN", StringComparison.OrdinalIgnoreCase)
               || norm.Equals("#NUM!", StringComparison.OrdinalIgnoreCase)
               || norm.Equals("#VALOR!", StringComparison.OrdinalIgnoreCase)
               || norm.Equals("#DIV/0!", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsIgnorablePaddingRow(List<string?> cells)
    {
        if (cells.All(c => c == null)) return true;

        var nonEmpty = cells.Where(c => c != null).ToList();
        if (nonEmpty.Count == 1 && MonthNames.Contains(nonEmpty[0]!))
            return true;

        // Rows containing only zeros and empty cells (e.g. ",,,,0,,,,")
        if (nonEmpty.All(c => c == "0" || c == "0,00" || c == "0.00"))
            return true;

        return false;
    }

    private static bool IsProductsMarker(List<string?> cells)
    {
        var joined = string.Join("|", cells.Select(NormalizeMarker));
        return joined.Contains("INGREDIENTES") && joined.Contains("QTD EMBALAGEM") && joined.Contains("PRECO");
    }

    private static bool IsRecipesMarker(List<string?> cells)
    {
        var joined = string.Join("|", cells.Select(NormalizeMarker));
        return joined.Contains("REGISTRO PRECIFICACAO") || joined.Contains("CALCULO DE CUSTO");
    }

    private static bool IsRecipeIngredientsHeader(List<string?> cells)
    {
        var joined = string.Join("|", cells.Select(NormalizeMarker));
        return joined.Contains("INSUMOS") && joined.Contains("QTD USADA");
    }

    private static bool IsCashFlowMarker(List<string?> cells)
    {
        var joined = string.Join("|", cells.Select(NormalizeMarker));
        return joined.Contains("MES") && joined.Contains("DATA") && joined.Contains("DESCRICAO") && joined.Contains("ENTRADA");
    }

    private static bool IsKnownSectionBanner(string text)
    {
        var norm = NormalizeMarker(text);
        return norm is "PRODUTOS" or "INSUMOS" or "RECEITAS" or "FLUXO DE CAIXA" or "FLUXO DE CAIXA MENSAL" or "FLUXO DE CAIXA ANUAL";
    }

    private static string NormalizeMarker(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        return NormalizeKey(text).ToUpperInvariant();
    }

    private static string NormalizeKey(string text)
    {
        var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        return string.Join(' ', sb.ToString()
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string? CleanCell(string raw)
    {
        var trimmed = raw.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static string? GetCell(List<string?> cells, int index) =>
        index >= 0 && index < cells.Count ? cells[index] : null;

    private static List<string> SplitLogicalCsvLines(string content)
    {
        var lines = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (int i = 0; i < content.Length; i++)
        {
            var ch = content[i];
            if (ch == '"')
            {
                inQuotes = !inQuotes;
                current.Append(ch);
            }
            else if ((ch == '\n' || ch == '\r') && !inQuotes)
            {
                if (ch == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                    i++;
                lines.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }
        if (current.Length > 0)
            lines.Add(current.ToString());

        return lines;
    }

    private static List<string> ParseCsvRow(string line)
    {
        var cells = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    sb.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                cells.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(ch);
            }
        }
        cells.Add(sb.ToString());
        return cells;
    }
}
