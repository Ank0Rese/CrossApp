using Core.Domain;

namespace Core.Tests;

internal static class TestData
{
    public static IReadOnlyList<Order> Orders() =>
    [
        Build("T-001", "CUST-B", OrderStatus.Confirmed, ("P1", "Монітор", 4000m, 1)),
        Build("T-002", "CUST-A", OrderStatus.Confirmed, ("P2", "Клавіатура", 2000m, 2)), // та сама сума 4000, що в CUST-B
        Build("T-003", "CUST-C", OrderStatus.Draft,     ("P3", "Кабель", 500m, 2)),      // 1000
        Build("T-004", "CUST-C", OrderStatus.Cancelled, ("P4", "Миша", 700m, 1))         // 700
    ];

    private static Order Build(
        string id,
        string customerId,
        OrderStatus status,
        params (string ProductId, string Name, decimal Price, int Quantity)[] lines)
    {
        var order = Order.Create(id, customerId);
        foreach (var (productId, name, price, quantity) in lines)
            order.AddLine(OrderLine.Create(productId, name, price, quantity));

        if (status == OrderStatus.Confirmed) order.Confirm();
        else if (status == OrderStatus.Cancelled) order.Cancel();
        return order;
    }
}