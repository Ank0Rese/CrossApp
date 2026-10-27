using Core.Dto;
using Core.Import;

string path = args.Length > 0 ? args[0] : Path.Combine("data", "sample.csv");

if (!File.Exists(path))
{
    Console.WriteLine($"Файл не знайдено: {Path.GetFullPath(path)}");
    return 1;
}

string extension = Path.GetExtension(path).ToLowerInvariant();
ImportResult<EntityDto> result = extension switch
{
    ".csv" => DomainCsvImporter.Load(path),
    ".json" => DomainJsonImporter.Load(path),
    _ => new ImportResult<EntityDto>([], [$"Непідтримуваний формат файлу: {extension}"])
};

int totalProcessed = result.Items.Count + result.Errors.Count;
int accepted = result.Items.Count;
int skipped = result.Errors.Count;
double errorRate = totalProcessed > 0 ? (double)skipped / totalProcessed * 100 : 0;

Console.WriteLine($"Статистика: Усього {totalProcessed} | Прийнято {accepted} | Пропущено {skipped} | % помилок {errorRate:F1}%");
Console.WriteLine($"\nЗавантажено записів: {accepted}");

foreach (var item in result.Items.Take(5))
{
    if (item is ProductDto p)
        Console.WriteLine($"  [Товар]  {p.Id,-6} {p.Name,-20} {p.Price,8:F2}");
    else if (item is CustomerDto c)
        Console.WriteLine($"  [Клієнт] {c.Id,-6} {c.Name,-20} {c.Email ?? "немає",-20}");
}

if (skipped > 0)
{
    Console.WriteLine($"\nПропущено рядків: {skipped}");
    foreach (string e in result.Errors)
        Console.WriteLine($"  ! {e}");
}

return 0;
