using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cli;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Reports;
using Core.Services;
using Core.Storage;

IOrderStore store = StoreFactory.Create(args);
var service = new OrderService(store);
var importer = new JsonOrderImporter();

var positional = args.Where(a => !a.StartsWith("--")).ToArray();
string command = positional.FirstOrDefault() ?? "import";
string defaultDataPath = Path.Combine(AppContext.BaseDirectory, "data", "orders.json");

Console.WriteLine($"Сховище: {store.GetType().Name} | Команда: {command}\n");

switch (command)
{
    case "import":
    case "import-stream":
    {
        string path = positional.Length > 1 ? positional[1] : defaultDataPath;
        if (positional.Length <= 1 && !File.Exists(path))
            SeedJsonFile(path, SampleData.Orders());

        await RunImportAsync(
            service,
            importer,
            path,
            streaming: command == "import-stream",
            timeout: TimeSpan.FromSeconds(10));
        break;
    }

    case "import-timeout":
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"crossapp-timeout-{Guid.NewGuid():N}.json");
        try
        {
            var bigList = GenerateOrders(5_000);
            SeedJsonFile(tempPath, bigList);
            await RunImportAsync(
                service,
                importer,
                tempPath,
                streaming: false,
                timeout: TimeSpan.FromMilliseconds(1));
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
        break;
    }

    case "import-bad":
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"crossapp-bad-{Guid.NewGuid():N}.json");
        try
        {
            const string badJson = """
            [
              {
                "Id": "ORD-BAD1",
                "CustomerId": "CUST-1",
                "Status": "Draft",
                "Lines": [
                  { "ProductId": "SKU-1", "Name": "Брак", "Price": -15.0, "Quantity": 1 }
                ]
              }
            ]
            """;
            await File.WriteAllTextAsync(tempPath, badJson);
            await RunImportAsync(
                service,
                importer,
                tempPath,
                streaming: false,
                timeout: TimeSpan.FromSeconds(5));
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
        break;
    }

    case "report-top":
        foreach (var c in ReportService.TopCustomersByTotal(service.All(), 5))
            Console.WriteLine($"  {c.CustomerId,-10} замовлень: {c.OrdersCount,2}  сума: {c.TotalAmount,10:F2}");
        break;

    case "report-expensive":
        foreach (var l in ReportService.ExpensiveOrders(service.All(), 3000m))
            Console.WriteLine($"  {l.OrderId,-10} {l.CustomerId,-10} {l.Status,-10} позицій: {l.LinesCount,2}  сума: {l.Total,10:F2}");
        break;

    case "report-groups":
        foreach (var g in ReportService.ByStatus(service.All()))
            Console.WriteLine($"  {g.Status,-10} замовлень: {g.OrdersCount,3}  сумарно: {g.TotalAmount,10:F2}");
        break;

    case "report-sum":
        var t = ReportService.Totals(service.All());
        Console.WriteLine($"  замовлень: {t.Count}, всього: {t.Total:F2}, середній чек: {t.Average:F2}, макс: {t.Max:F2}");
        break;

    default:
        Console.WriteLine("Команди: import [path] | import-stream [path] | import-timeout | import-bad | report-top | report-expensive | report-groups | report-sum");
        break;
}

static async Task RunImportAsync(
    OrderService service,
    IOrderImporter importer,
    string path,
    bool streaming,
    TimeSpan timeout)
{
    // Додаткове 2: зв'язані токени (Ctrl+C користувача + таймаут)
    using var userCts = new CancellationTokenSource();
    using var timeoutCts = new CancellationTokenSource(timeout);
    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(userCts.Token, timeoutCts.Token);

    ConsoleCancelEventHandler cancelHandler = (_, e) =>
    {
        e.Cancel = true;
        userCts.Cancel();
    };
    Console.CancelKeyPress += cancelHandler;

    // Додаткове 3: IProgress<int> для відображення прогресу в консолі
    IProgress<int> progress = new Progress<int>(value =>
        Console.Write(streaming ? $"\rОброблено потоком: {value}   " : $"\rПрогрес імпорту: {value,3}%   "));

    try
    {
        int added = streaming
            ? await service.ImportStreamAsync(importer, path, linkedCts.Token, progress)
            : await service.ImportAsync(importer, path, linkedCts.Token, progress);

        Console.WriteLine();
        Console.WriteLine($"Імпортовано нових записів: {added} (усього в сховищі: {service.All().Count})");
    }
    catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !userCts.IsCancellationRequested)
    {
        Console.WriteLine();
        Console.WriteLine("Імпорт скасовано за таймаутом.");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine();
        Console.WriteLine("Імпорт скасовано.");
    }
    catch (DomainException ex)
    {
        Console.WriteLine();
        Console.WriteLine($"Дані відхилено: {ex.Message}");
    }
    catch (FileNotFoundException)
    {
        Console.WriteLine();
        Console.WriteLine($"Файл не знайдено: {path}");
    }
    finally
    {
        Console.CancelKeyPress -= cancelHandler;
    }
}

static void SeedJsonFile(string path, IReadOnlyList<Order> orders)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    var dtos = orders.Select(o => o.ToDto()).ToList();
    File.WriteAllText(path, JsonSerializer.Serialize(dtos, new JsonSerializerOptions { WriteIndented = true }));
}

static List<Order> GenerateOrders(int count)
{
    var list = new List<Order>(count);
    for (int i = 0; i < count; i++)
    {
        var order = Order.Create($"ORD-BIG-{i:D5}", $"CUST-{(i % 20) + 1:D3}");
        order.AddLine(OrderLine.Create($"SKU-{i % 10}", "Товар", 100m + (i % 50), 1));
        list.Add(order);
    }
    return list;
}