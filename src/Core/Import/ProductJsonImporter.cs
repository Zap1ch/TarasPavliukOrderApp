using System.Text.Json;
using Core.Dto;

namespace Core.Import;

public static class ProductJsonImporter
{
    // Лаба 13 (CA1869): налаштування створюються один раз, а не на кожен виклик
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static ImportResult<ProductDto> Load(string path)
    {
        var errors = new List<string>();

        try
        {
            string json = File.ReadAllText(path);

            var items =
                JsonSerializer.Deserialize<List<ProductDto>>(json, Options) ?? [];

            return new ImportResult<ProductDto>(items, errors);
        }
        catch (JsonException ex)
        {
            errors.Add($"помилка JSON: {ex.Message}");

            return new ImportResult<ProductDto>([], errors);
        }
    }
}
