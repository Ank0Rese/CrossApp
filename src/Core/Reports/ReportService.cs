using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Core.Domain;
using Core.Dto;

namespace Core.Reports;

public static class ReportService
{
    // 1) Фільтр + сортування + проєкція в DTO (замовлення дорожчі за поріг)
    public static IReadOnlyList<OrderReportLine> ExpensiveOrders(IEnumerable<Order> source, decimal minTotal) =>
        source
            .Where(o => o.Total >= minTotal)
            .OrderByDescending(o => o.Total)
            .ThenBy(o => o.Id, StringComparer.Ordinal)
            .Select(o => new OrderReportLine(o.Id, o.CustomerId, o.Status, o.Lines.Count, o.Total))
            .ToList();

    // 2) Топ-N клієнтів за сумою зі стабільним порядком (використовує власний TopBy)
    public static IReadOnlyList<CustomerTopLine> TopCustomersByTotal(IEnumerable<Order> source, int n) =>
        source
            .GroupBy(o => o.CustomerId, StringComparer.OrdinalIgnoreCase)
            .Select(g => new CustomerTopLine(g.Key, g.Count(), g.Sum(o => o.Total)))
            .TopBy(c => c.TotalAmount, c => c.CustomerId, n)
            .ToList();

    // 2б) Топ-N замовлень за сумою (другий звіт із власним TopBy)
    public static IReadOnlyList<OrderReportLine> TopOrdersByTotal(IEnumerable<Order> source, int n) =>
        source
            .TopBy(o => o.Total, o => o.Id, n)
            .Select(o => new OrderReportLine(o.Id, o.CustomerId, o.Status, o.Lines.Count, o.Total))
            .ToList();

    // 3) Групування за статусом (методний синтаксис)
    public static IReadOnlyList<StatusSummary> ByStatus(IEnumerable<Order> source) =>
        source
            .GroupBy(o => o.Status)
            .Select(g => new StatusSummary(g.Key, g.Count(), g.Sum(o => o.Total)))
            .OrderByDescending(s => s.TotalAmount)
            .ThenBy(s => s.Status)
            .ToList();

    // Додаткове 3: той самий звіт у синтаксисі запитів (query syntax)
    public static IReadOnlyList<StatusSummary> ByStatusQuerySyntax(IEnumerable<Order> source) =>
        (from order in source
         group order by order.Status into g
         let total = g.Sum(o => o.Total)
         orderby total descending, g.Key
         select new StatusSummary(g.Key, g.Count(), total))
        .ToList();

    // 4) Агрегати з безпечною обробкою порожньої послідовності
    public static (int Count, decimal Total, decimal Average, decimal Max) Totals(IEnumerable<Order> source)
    {
        var list = source.ToList();
        return list.Count == 0
            ? (0, 0m, 0m, 0m)
            : (list.Count,
               list.Sum(o => o.Total),
               list.Average(o => o.Total),
               list.Max(o => o.Total));
    }

    // Додаткове 1: GroupJoin клієнтів і замовлень у зведений DTO
    public static IReadOnlyList<CustomerOrdersSummary> CustomersWithOrders(
        IEnumerable<CustomerDto> customers,
        IEnumerable<Order> orders) =>
        customers
            .GroupJoin(
                orders,
                c => c.Id,
                o => o.CustomerId,
                (c, custOrders) =>
                {
                    var list = custOrders.ToList();
                    return new CustomerOrdersSummary(c.Id, c.Name, list.Count, list.Sum(o => o.Total));
                },
                StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(x => x.TotalAmount)
            .ThenBy(x => x.CustomerId, StringComparer.Ordinal)
            .ToList();

    // Відкладений запит для демонстрації deferred execution (без ToList)
    public static IEnumerable<Order> QueryExpensiveDeferred(IEnumerable<Order> source, decimal minTotal) =>
        source.Where(o => o.Total >= minTotal);

    // Додаткове 4: бенчмарк Stopwatch на 100 000 записів (без проміжного ToList проти з ним)
    public static (double WithoutMidToListMs, double WithMidToListMs, int MatchedCount) BenchmarkMidToList(
        int count = 100_000)
    {
        var data = new List<Order>(count);
        for (int i = 0; i < count; i++)
        {
            var order = Order.Create($"ORD-{i:D6}", $"CUST-{(i % 50) + 1:D3}");
            order.AddLine(OrderLine.Create($"SKU-{(i % 20) + 1:D3}", "Товар", 150m + (i % 40) * 50m, (i % 5) + 1));
            if (i % 3 == 0) order.Confirm();
            else if (i % 5 == 0) order.Cancel();
            data.Add(order);
        }

        // Прогрів JIT
        _ = RunWithoutMidToList(data);
        _ = RunWithMidToList(data);

        var sw1 = Stopwatch.StartNew();
        var r1 = RunWithoutMidToList(data);
        sw1.Stop();

        var sw2 = Stopwatch.StartNew();
        var r2 = RunWithMidToList(data);
        sw2.Stop();

        return (sw1.Elapsed.TotalMilliseconds, sw2.Elapsed.TotalMilliseconds, r1.Count == r2.Count ? r1.Count : -1);

        static List<OrderReportLine> RunWithoutMidToList(List<Order> items) =>
            items
                .Where(o => o.Status == OrderStatus.Confirmed && o.Total >= 1500m)
                .OrderByDescending(o => o.Total)
                .ThenBy(o => o.Id, StringComparer.Ordinal)
                .Select(o => new OrderReportLine(o.Id, o.CustomerId, o.Status, o.Lines.Count, o.Total))
                .ToList();

        static List<OrderReportLine> RunWithMidToList(List<Order> items) =>
            items
                .Where(o => o.Status == OrderStatus.Confirmed && o.Total >= 1500m)
                .ToList()
                .OrderByDescending(o => o.Total)
                .ThenBy(o => o.Id, StringComparer.Ordinal)
                .ToList()
                .Select(o => new OrderReportLine(o.Id, o.CustomerId, o.Status, o.Lines.Count, o.Total))
                .ToList();
    }
}