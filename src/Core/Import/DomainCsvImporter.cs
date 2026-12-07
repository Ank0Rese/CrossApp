using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Core.Dto;

namespace Core.Import;

public static class DomainCsvImporter
{
    private const char Separator = ';';

    public static ImportResult<EntityDto> Load(string path, Action<string>? onSkipped = null) =>
        ParseLines(File.ReadAllLines(path), onSkipped);

    public static ImportResult<EntityDto> ParseLines(IEnumerable<string> lines, Action<string>? onSkipped = null)
    {
        var items = new List<EntityDto>();
        var errors = new List<string>();
        int number = 0;

        foreach (string line in lines)
        {
            number++;

            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                onSkipped?.Invoke($"рядок {number}: порожній або коментар");
                continue;
            }

            if (number == 1 && line.StartsWith("type", StringComparison.OrdinalIgnoreCase))
            {
                onSkipped?.Invoke($"рядок {number}: заголовок таблиці");
                continue;
            }

            switch (ParseLine(line))
            {
                case ParseProductOk p:
                    items.Add(p.Value);
                    break;
                case ParseCustomerOk c:
                    items.Add(c.Value);
                    break;
                case ParseFailed f:
                    string reason = $"рядок {number}: {f.Reason}";
                    errors.Add(reason);
                    onSkipped?.Invoke(reason);
                    break;
            }
        }

        return new ImportResult<EntityDto>(items, errors);
    }

    private static ParseOutcome ParseLine(string line)
    {
        string[] parts = line.Split(Separator, StringSplitOptions.TrimEntries);
        return parts switch
        {
            { Length: < 3 } => new ParseFailed($"очікую щонайменше 3 колонки, отримав {parts.Length}"),
            ["P", _, "", ..] => new ParseFailed("назва товару порожня"),
            ["P", var id, var name, var priceStr] when !decimal.TryParse(priceStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price) || price < 0
                => new ParseFailed($"некоректна ціна '{priceStr}'"),
            ["P", var id, var name, var priceStr]
                => new ParseProductOk(new ProductDto(id, name, decimal.Parse(priceStr, CultureInfo.InvariantCulture))),
            ["C", _, "", ..] => new ParseFailed("ім'я клієнта порожнє"),
            ["C", var id, var name] => new ParseCustomerOk(new CustomerDto(id, name, null)),
            ["C", var id, var name, var email] => new ParseCustomerOk(new CustomerDto(id, name, email)),
            [var type, ..] => new ParseFailed($"невідомий тип запису '{type}'"),
            _ => new ParseFailed("невідомий формат")
        };
    }

    private abstract record ParseOutcome;
    private sealed record ParseProductOk(ProductDto Value) : ParseOutcome;
    private sealed record ParseCustomerOk(CustomerDto Value) : ParseOutcome;
    private sealed record ParseFailed(string Reason) : ParseOutcome;
}