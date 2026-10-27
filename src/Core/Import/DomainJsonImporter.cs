using System.Text.Json;
using Core.Dto;

namespace Core.Import;

public static class DomainJsonImporter
{
    public static ImportResult<EntityDto> Load(string path)
    {
        var errors = new List<string>();
        try
        {
            string json = File.ReadAllText(path);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var items = JsonSerializer.Deserialize<List<EntityDto>>(json, options) ?? [];
            return new ImportResult<EntityDto>(items, errors);
        }
        catch (Exception ex)
        {
            errors.Add($"JSON помилка: {ex.Message}");
            return new ImportResult<EntityDto>([], errors);
        }
    }
}
