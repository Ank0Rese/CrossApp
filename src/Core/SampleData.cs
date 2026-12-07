using System.Collections.Generic;
using Core.Domain;
using Core.Dto;

namespace Core;

public static class SampleData
{
    public static IReadOnlyList<CustomerDto> Customers() =>
    [
        new("CUST-001", "Олександр Коваль", "koval@example.com"),
        new("CUST-002", "Ірина Мельник", "melnyk@example.com"),
        new("CUST-003", "Максим Бондар", "bondar@example.com"),
        new("CUST-004", "Софія Шевченко", "shevchenko@example.com"),
        new("CUST-005", "Дмитро Ткаченко", "tkachenko@example.com"),
        new("CUST-006", "Наталія Кравченко", "kravchenko@example.com"),
        new("CUST-007", "Андрій Савченко", null) // клієнт без замовлень для GroupJoin
    ];

    public static IReadOnlyList<Order> Orders() =>
    [
        Build("ORD-001", "CUST-001", OrderStatus.Confirmed, ("SKU-001", "Клавіатура механічна", 2400m, 1), ("SKU-002", "Килимок XL", 450m, 1)),
        Build("ORD-002", "CUST-002", OrderStatus.Confirmed, ("SKU-003", "Миша бездротова", 1850m, 2)),
        Build("ORD-003", "CUST-001", OrderStatus.Draft,     ("SKU-004", "Кабель USB-C 2м", 220m, 3)),
        Build("ORD-004", "CUST-003", OrderStatus.Confirmed, ("SKU-005", "Монітор 27 IPS", 8900m, 1)),
        Build("ORD-005", "CUST-004", OrderStatus.Cancelled, ("SKU-006", "Вебкамера FullHD", 1300m, 1)),
        Build("ORD-006", "CUST-002", OrderStatus.Confirmed, ("SKU-007", "Навушники студійні", 3200m, 1), ("SKU-004", "Кабель USB-C 2м", 220m, 2)),
        Build("ORD-007", "CUST-005", OrderStatus.Draft,     ("SKU-008", "USB-хаб 4 порти", 540m, 2)),
        Build("ORD-008", "CUST-003", OrderStatus.Confirmed, ("SKU-009", "SSD NVMe 1TB", 2950m, 1)),
        Build("ORD-009", "CUST-006", OrderStatus.Confirmed, ("SKU-010", "ОЗП DDR5 16GB", 2100m, 2)),
        Build("ORD-010", "CUST-004", OrderStatus.Draft,     ("SKU-011", "Термопаста 4г", 280m, 2)),
        Build("ORD-011", "CUST-005", OrderStatus.Confirmed, ("SKU-012", "Блок живлення 750W", 4100m, 1)),
        Build("ORD-012", "CUST-001", OrderStatus.Cancelled, ("SKU-013", "Корпус Mid-Tower", 2700m, 1)),
        Build("ORD-013", "CUST-006", OrderStatus.Confirmed, ("SKU-014", "Кулер процесорний", 1650m, 1), ("SKU-011", "Термопаста 4г", 280m, 1)),
        Build("ORD-014", "CUST-002", OrderStatus.Draft,     ("SKU-015", "Флешка 128GB", 390m, 3)),
        Build("ORD-015", "CUST-003", OrderStatus.Confirmed, ("SKU-001", "Клавіатура механічна", 2400m, 1), ("SKU-003", "Миша бездротова", 1850m, 1)),
        Build("ORD-016", "CUST-004", OrderStatus.Confirmed, ("SKU-016", "Мікрофон USB", 2700m, 1)),
        Build("ORD-017", "CUST-005", OrderStatus.Cancelled, ("SKU-002", "Килимок XL", 450m, 2)),
        Build("ORD-018", "CUST-001", OrderStatus.Confirmed, ("SKU-008", "USB-хаб 4 порти", 540m, 1), ("SKU-015", "Флешка 128GB", 390m, 2))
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

        if (status == OrderStatus.Confirmed)
            order.Confirm();
        else if (status == OrderStatus.Cancelled)
            order.Cancel();

        return order;
    }
}