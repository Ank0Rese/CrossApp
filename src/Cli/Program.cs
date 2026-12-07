using System;
using System.Collections.Generic;
using System.Linq;
using Cli;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Reports;
using Core.Services;

IOrderStore store = StoreFactory.Create(args);
var service = new OrderService(store);
var items = service.All();

string command = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "report-top";
Console.WriteLine($"Сховище: {store.GetType().Name} | Команда: {command}\n");

switch (command)
{
    case "report-top":
        Console.WriteLine("=== Топ-5 клієнтів за сумою ===");
        foreach (var c in ReportService.TopCustomersByTotal(items, 5))
            Console.WriteLine($"  {c.CustomerId,-10} замовлень: {c.OrdersCount,2}  сума: {c.TotalAmount,10:F2}");
        break;

    case "report-top-orders":
        Console.WriteLine("=== Топ-5 замовлень за сумою ===");
        PrintOrders(ReportService.TopOrdersByTotal(items, 5));
        break;

    case "report-expensive":
        Console.WriteLine("=== Замовлення дорожчі за 3000 ===");
        PrintOrders(ReportService.ExpensiveOrders(items, 3000m));
        break;

    case "report-groups":
        Console.WriteLine("=== Групування за статусом (методний синтаксис) ===");
        PrintGroups(ReportService.ByStatus(items));
        break;

    case "report-groups-query":
        Console.WriteLine("=== Групування за статусом (синтаксис запитів) ===");
        PrintGroups(ReportService.ByStatusQuerySyntax(items));
        break;

    case "report-sum":
        Console.WriteLine("=== Підсумки за замовленнями ===");
        var t = ReportService.Totals(items);
        Console.WriteLine($"  замовлень: {t.Count}, всього: {t.Total:F2}, середній чек: {t.Average:F2}, макс: {t.Max:F2}");
        var empty = ReportService.Totals([]);
        Console.WriteLine($"  порожнє джерело -> замовлень: {empty.Count}, всього: {empty.Total:F2}, середній чек: {empty.Average:F2}, макс: {empty.Max:F2}");
        break;

    case "report-join":
        Console.WriteLine("=== GroupJoin: клієнти × замовлення ===");
        foreach (var row in ReportService.CustomersWithOrders(SampleData.Customers(), items))
            Console.WriteLine($"  {row.CustomerId,-10} {row.CustomerName,-20} замовлень: {row.OrdersCount,2}  сума: {row.TotalAmount,10:F2}");
        break;

    case "report-demo":
        Console.WriteLine("=== Демо відкладеного виконання LINQ ===");
        var source = items.ToList();
        var query = ReportService.QueryExpensiveDeferred(source, 3000m);
        Console.WriteLine($"  Дорогих (>= 3000) до змін джерела:    {query.Count()}");

        var extra = Order.Create("ORD-TMP", "CUST-999");
        extra.AddLine(OrderLine.Create("SKU-TMP", "Серверний блок", 5500m, 1));
        source.Add(extra);
        Console.WriteLine($"  Дорогих (>= 3000) після source.Add:   {query.Count()}");

        var snapshot = query.ToList();
        source.Clear();
        Console.WriteLine($"  У матеріалізованому знімку (ToList):  {snapshot.Count}");
        Console.WriteLine($"  У відкладеному запиті після Clear():  {query.Count()}");
        break;

    case "report-bench":
        Console.WriteLine("=== Бенчмарк Stopwatch на 100 000 записів ===");
        var bench = ReportService.BenchmarkMidToList(100_000);
        Console.WriteLine($"  Відібрано записів:            {bench.MatchedCount}");
        Console.WriteLine($"  Без проміжного ToList():      {bench.WithoutMidToListMs:F2} мс");
        Console.WriteLine($"  Із проміжними ToList():       {bench.WithMidToListMs:F2} мс");
        break;

    default:
        Console.WriteLine("Доступні підкоманди:");
        Console.WriteLine("  report-top | report-top-orders | report-expensive | report-groups | report-groups-query | report-sum | report-join | report-demo | report-bench");
        break;
}

static void PrintOrders(IReadOnlyList<OrderReportLine> lines)
{
    foreach (var l in lines)
        Console.WriteLine($"  {l.OrderId,-10} {l.CustomerId,-10} {l.Status,-10} позицій: {l.LinesCount,2}  сума: {l.Total,10:F2}");
}

static void PrintGroups(IReadOnlyList<StatusSummary> groups)
{
    foreach (var g in groups)
        Console.WriteLine($"  {g.Status,-10} замовлень: {g.OrdersCount,3}  сумарно: {g.TotalAmount,10:F2}");
}