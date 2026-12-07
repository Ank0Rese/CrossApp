using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cli;
using Core;
using Core.Abstractions;
using Core.Configuration;
using Core.Reports;
using Core.Services;
using Core.Storage;
using Microsoft.Extensions.Configuration;

string envName = Environment.GetEnvironmentVariable("CROSSAPP_ENVIRONMENT") ?? "Development";

// Передаємо в AddCommandLine лише пари ключ=значення, щоб прапорці --file/--cache не викликали FormatException
string[] configArgs = args.Where(a => a.Contains('=')).ToArray();

IConfigurationRoot config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{envName}.json", optional: true, reloadOnChange: false)
    .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
    .AddEnvironmentVariables(prefix: "CROSSAPP_")
    .AddCommandLine(configArgs)
    .Build();

AppOptions options = config.Get<AppOptions>() ?? new AppOptions();

// Проста змінна CROSSAPP_DATA_PATH перекриває Storage:DataPath
string? legacyDataPath = Environment.GetEnvironmentVariable("CROSSAPP_DATA_PATH");
var storageOptions = new StorageOptions
{
    DataPath = string.IsNullOrWhiteSpace(legacyDataPath) ? options.Storage.DataPath : legacyDataPath,
    FileName = options.Storage.FileName
};

string dataPath = storageOptions.ResolveFullPath(AppContext.BaseDirectory);
string? apiKey = config["Integration:ApiKey"];

Console.WriteLine($"Профіль    : {options.EnvironmentName} (лог: {options.Logging.MinimumLevel})");
Console.WriteLine($"Валюта     : {options.Orders.Currency}");
Console.WriteLine($"Файл даних : {dataPath}");
Console.WriteLine(string.IsNullOrEmpty(apiKey)
    ? "ApiKey     : не заданий"
    : $"ApiKey     : присутній, довжина {apiKey.Length}");
Console.WriteLine();

IOrderStore store = StoreFactory.Create(args, dataPath);
var service = new OrderService(store);
var importer = new JsonOrderImporter();

string[] positional = args.Where(a => !a.StartsWith("--") && !a.Contains('=')).ToArray();
string command = positional.FirstOrDefault() ?? "export";

try
{
    switch (command)
    {
        case "export":
        {
            var items = service.All();
            if (items.Count == 0)
                items = SampleData.Orders();

            FileOrderStore.ExportToFile(dataPath, items);
            Console.WriteLine($"Експортовано {items.Count} записів у {dataPath}.");
            break;
        }

        case "import":
        {
            string sourcePath = positional.Length > 1 ? positional[1] : dataPath;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cts.Cancel(); };
            Console.CancelKeyPress += handler;
            try
            {
                int added = await service.ImportAsync(importer, sourcePath, cts.Token);
                Console.WriteLine($"Імпортовано нових записів: {added} (усього в сховищі: {service.All().Count}).");
            }
            finally
            {
                Console.CancelKeyPress -= handler;
            }
            break;
        }

        case "report-top":
            foreach (var c in ReportService.TopCustomersByTotal(service.All(), 5))
                Console.WriteLine($"  {c.CustomerId,-10} замовлень: {c.OrdersCount,2}  сума: {c.TotalAmount,10:F2} {options.Orders.Currency}");
            break;

        case "report-groups":
            foreach (var g in ReportService.ByStatus(service.All()))
                Console.WriteLine($"  {g.Status,-10} замовлень: {g.OrdersCount,3}  сумарно: {g.TotalAmount,10:F2} {options.Orders.Currency}");
            break;

        case "report-sum":
            var t = ReportService.Totals(service.All());
            Console.WriteLine($"  замовлень: {t.Count}, всього: {t.Total:F2} {options.Orders.Currency}, середній чек: {t.Average:F2}, макс: {t.Max:F2}");
            break;

        default:
            Console.WriteLine("Команди: export | import [path] | report-top | report-groups | report-sum");
            break;
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Операцію скасовано.");
}
catch (DomainException ex)
{
    Console.WriteLine($"Помилка даних: {ex.Message}");
}
catch (FileNotFoundException)
{
    Console.WriteLine($"Файл не знайдено: {dataPath}");
}