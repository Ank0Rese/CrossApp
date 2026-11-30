using System;
using System.Linq;
using Cli;
using Core.Abstractions;
using Core.Domain;
using Core.Services;
using Core.Storage;

IOrderStore store = StoreFactory.Create(args);
var service = new OrderService(store);

Console.WriteLine($"Сховище: {store.GetType().Name}");
if (args.Contains("--file"))
    Console.WriteLine($"Файл: {StoreFactory.DefaultDataPath}");

Console.WriteLine("\n=== Основний сценарій ===");
Order created = service.CreateOrder("CUST-101");
service.AddLine(created.Id, "SKU-101", "Кабель UTP cat6", 25.50m, 20);
service.AddLine(created.Id, "SKU-102", "Конектор RJ-45", 4.00m, 50);
service.Confirm(created.Id);

Order? found = service.Find(created.Id);
Console.WriteLine($"Знайдено за id ({created.Id}): {found}");

var all = service.All();
Console.WriteLine($"\nУсі замовлення ({all.Count}):");
foreach (var order in all)
    Console.WriteLine($"  {order}");

Console.WriteLine("\n=== Пошук за предикатом (Confirmed, сума >= 1000) ===");
var filtered = service.Search(o => o.Status == OrderStatus.Confirmed && o.Total >= 1000m);
foreach (var order in filtered)
    Console.WriteLine($"  {order}");

if (store is CachingOrderStore cached)
{
    Console.WriteLine(
        $"\nДекоратор кешу: звернень до внутрішнього сховища = {cached.InnerReads}, влучань у кеш = {cached.CacheHits}");
}

Console.WriteLine("\n=== Сценарій відмови ===");
TryDo("дубль id", () => store.Add(created));
TryDo("неіснуючий id (Confirm)", () => service.Confirm("ORD-MISSING"));
TryDo("додавання рядка у підтверджене замовлення", () =>
    service.AddLine(created.Id, "SKU-103", "Миша дротова", 450.00m, 1));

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