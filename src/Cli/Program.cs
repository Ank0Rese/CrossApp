using System;
using System.IO;
using Cli;
using Cli.Sinks;
using Core.Abstractions;
using Core.Domain;
using Core.Events;
using Core.Import;
using Core.Services;
using Core.Storage;

IOrderStore store = StoreFactory.Create(args);
var service = new OrderService(store);

string logPath = Path.Combine(AppContext.BaseDirectory, "logs", "app.log");
Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

void OnOrderChanged(object? sender, OrderChangedEventArgs e)
{
    string line = $"{e.At:HH:mm:ss} {e.Kind,-14} {e.OrderId} позицій: {e.LinesCount,2} -> сума: {e.Total:F2}";
    Console.WriteLine(line);
    try
    {
        File.AppendAllText(logPath, line + Environment.NewLine);
    }
    catch (IOException ex)
    {
        Console.WriteLine($"  [Помилка логування] {ex.Message}");
    }
}

int changes = 0;
service.Changed += OnOrderChanged;
service.Changed += (_, _) => changes++;

Console.WriteLine($"Сховище: {store.GetType().Name}");
Console.WriteLine($"Лог-файл: {logPath}\n");

Console.WriteLine("=== Операції з активними підписниками ===");
Order created = service.CreateOrder("CUST-101");
service.AddLine(created.Id, "SKU-101", "Кабель UTP cat6", 25.50m, 20);
service.AddLine(created.Id, "SKU-102", "Конектор RJ-45", 4.00m, 50);
Console.WriteLine($"Подій отримано: {changes}");

Console.WriteLine("\n=== Відписка OnOrderChanged (-=) і тиха операція ===");
service.Changed -= OnOrderChanged;
service.Confirm(created.Id);
Console.WriteLine($"Статус після Confirm: {service.Find(created.Id)?.Status}");
Console.WriteLine($"Подій отримано (лише лямбда-лічильник): {changes}");

Console.WriteLine("\n=== Сценарій відмови (події не виникають) ===");
int beforeFailures = changes;
TryDo("від'ємна ціна", () => service.AddLine(created.Id, "SKU-ERR", "Брак", -10m, 1));
TryDo("неіснуючий id", () => service.Confirm("ORD-MISSING"));
TryDo("додавання рядка у підтверджене замовлення", () =>
    service.AddLine(created.Id, "SKU-103", "Миша", 450m, 1));
Console.WriteLine($"Подій до відмов: {beforeFailures}, після відмов: {changes}");

Console.WriteLine("\n=== Делегат Func<Order, bool>: FindAll (сума >= 3000) ===");
foreach (var o in service.FindAll(o => o.Total >= 3000m))
    Console.WriteLine($"  {o}");

Console.WriteLine("\n=== Додаткове 1: INotificationSink (ConsoleSink / FileSink через DI) ===");
var consoleSinkService = new OrderService(new InMemoryOrderStore(), new ConsoleSink());
var sinkOrder = consoleSinkService.CreateOrder("CUST-202");
consoleSinkService.AddLine(sinkOrder.Id, "SKU-201", "Роутер Wi-Fi 6", 2800m, 1);

string sinkLogPath = Path.Combine(AppContext.BaseDirectory, "logs", "sink.log");
var fileSinkService = new OrderService(new InMemoryOrderStore(), new FileSink(sinkLogPath));
fileSinkService.CreateOrder("CUST-203");
Console.WriteLine($"  [FileSink] Записано в: {sinkLogPath}");

Console.WriteLine("\n=== Додаткове 2: Action<string> для пропущених рядків CSV ===");
string[] csvSample =
[
    "type;id;name;extra",
    "# коментар",
    "P;P-1;Кабель;120.50",
    "P;P-2;;50",
    "P;P-3;Лампа;-5",
    "X;U-1;Невідомий;1"
];
var importResult = DomainCsvImporter.ParseLines(
    csvSample,
    skipped => Console.WriteLine($"  [Пропущено] {skipped}"));
Console.WriteLine($"  Успішно імпортовано: {importResult.Items.Count}, помилок: {importResult.Errors.Count}");

static void TryDo(string title, Action action)
{
    try
    {
        action();
        Console.WriteLine($"  [!] {title}: виняток НЕ спрацював");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  [OK] {title}: {ex.GetType().Name} — {ex.Message}");
    }
}