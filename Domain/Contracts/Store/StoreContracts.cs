using System.Text.Json;

namespace Domain.Contracts.Store;

public class StoreCategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? ImagePublicId { get; set; }
    public int SortOrder { get; set; }
}

public class UpsertStoreCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? ImagePublicId { get; set; }
    public int SortOrder { get; set; }
}

public class StoreCheckoutFieldDto
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Type { get; set; } = "text";
    public string? Placeholder { get; set; }
    public bool Required { get; set; }
    public List<string> Options { get; set; } = new();
}

public static class StorefrontConfigHelper
{
    public const int MaxCheckoutFields = 15;
    public const string DefaultTheme = "sweet-gold";

    public static readonly IReadOnlySet<string> AllowedThemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "sweet-gold",
        "berry-rose",
        "chocolate-caramel",
        "emerald-artisan",
        "lavender-dream",
        "classic-noir"
    };

    public static readonly IReadOnlySet<string> AllowedFieldTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "text",
        "textarea",
        "number",
        "date",
        "select",
        "radio",
        "checkbox"
    };

    private static readonly IReadOnlySet<string> OptionFieldTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "select",
        "radio",
        "checkbox"
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string NormalizeTheme(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme)) return DefaultTheme;
        var trimmed = theme.Trim().ToLowerInvariant();
        return AllowedThemes.Contains(trimmed) ? trimmed : DefaultTheme;
    }

    public static List<StoreCheckoutFieldDto> GetDefaultCheckoutFields() =>
    [
        new StoreCheckoutFieldDto
        {
            Id = "customer_name",
            Label = "Seu nome",
            Type = "text",
            Placeholder = "Ex: Maria Silva",
            Required = false,
            Options = new List<string>()
        },
        new StoreCheckoutFieldDto
        {
            Id = "delivery_type",
            Label = "Recebimento",
            Type = "radio",
            Placeholder = null,
            Required = false,
            Options = new List<string> { "Retirada no local", "Entrega", "A combinar" }
        },
        new StoreCheckoutFieldDto
        {
            Id = "order_notes",
            Label = "Observação",
            Type = "textarea",
            Placeholder = "Ex: Recheio de ninho, horário desejado...",
            Required = false,
            Options = new List<string>()
        }
    ];

    public static List<StoreCheckoutFieldDto> ParseCheckoutFields(string? json)
    {
        if (json == null)
        {
            return GetDefaultCheckoutFields();
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<StoreCheckoutFieldDto>();
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<List<StoreCheckoutFieldDto>>(json, JsonOptions);
            return parsed ?? new List<StoreCheckoutFieldDto>();
        }
        catch
        {
            return GetDefaultCheckoutFields();
        }
    }

    public static (bool IsValid, string? Error, string? SerializedJson, List<StoreCheckoutFieldDto> Normalized) ValidateAndSerializeCheckoutFields(
        List<StoreCheckoutFieldDto>? fields)
    {
        if (fields == null)
        {
            return (true, null, null, GetDefaultCheckoutFields());
        }

        if (fields.Count > MaxCheckoutFields)
        {
            return (false, $"É permitido configurar no máximo {MaxCheckoutFields} campos na sacola.", null, new List<StoreCheckoutFieldDto>());
        }

        var normalized = new List<StoreCheckoutFieldDto>();
        var usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < fields.Count; i++)
        {
            var raw = fields[i];
            var label = (raw.Label ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(label))
            {
                return (false, $"O campo #{i + 1} precisa ter um nome.", null, new List<StoreCheckoutFieldDto>());
            }

            if (label.Length > 80)
            {
                label = label[..80];
            }

            var type = (raw.Type ?? string.Empty).Trim().ToLowerInvariant();
            if (!AllowedFieldTypes.Contains(type))
            {
                return (false, $"Tipo inválido para o campo \"{label}\".", null, new List<StoreCheckoutFieldDto>());
            }

            var cleanOptions = (raw.Options ?? new List<string>())
                .Select(o => (o ?? string.Empty).Trim())
                .Where(o => !string.IsNullOrWhiteSpace(o))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(30)
                .ToList();

            if (OptionFieldTypes.Contains(type) && cleanOptions.Count == 0)
            {
                return (false, $"O campo \"{label}\" ({type}) precisa de pelo menos uma opção.", null, new List<StoreCheckoutFieldDto>());
            }

            var id = string.IsNullOrWhiteSpace(raw.Id) ? $"field_{i + 1}" : raw.Id.Trim();
            while (!usedIds.Add(id))
            {
                id = $"{id}_{i + 1}";
            }

            normalized.Add(new StoreCheckoutFieldDto
            {
                Id = id,
                Label = label,
                Type = type,
                Placeholder = string.IsNullOrWhiteSpace(raw.Placeholder) ? null : raw.Placeholder.Trim(),
                Required = raw.Required,
                Options = OptionFieldTypes.Contains(type) ? cleanOptions : new List<string>()
            });
        }

        var serialized = JsonSerializer.Serialize(normalized, JsonOptions);
        return (true, null, serialized, normalized);
    }
}
