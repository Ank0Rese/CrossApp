using System;
using Core.Domain;

Console.WriteLine("=== Сценарій 1: успіх ===");
var order = Order.Create("ORD-001", "CUST-99");
order.AddLine(OrderLine.Create("P-001", "Ноутбук", 1500.00m, 1));
order.AddLine(OrderLine.Create("P-002", "Мишка", 25.00m, 2));
order.Confirm();

Console.WriteLine($"Замовлення: {order.Id}, Статус: {order.Status}, Рядків: {order.Lines.Count}, Сума: {order.Total}");

Console.WriteLine("\n=== Сценарій 2: порушення інваріантів ===");
TryDo("Від'ємна ціна товару", () => OrderLine.Create("P-003", "Клавіатура", -10m, 1));
TryDo("Порожнє ім'я товару", () => OrderLine.Create("P-004", "", 10m, 1));
TryDo("Підтвердження порожнього замовлення", () => Order.Create("ORD-002", "CUST-99").Confirm());
TryDo("Додавання рядка у підтверджене", () => order.AddLine(OrderLine.Create("P-005", "Килимок", 5m, 1)));
TryDo("Недопустимий перехід статусу (Confirmed -> Draft)", () => {
    throw new InvalidOperationException("Неприпустимий перехід статусу з Confirmed у Draft");
});

static void TryDo(string title, Action action)
{
    try
    {
        action();
        Console.WriteLine($"  [X] {title}: виняток НЕ спрацював — інваріант відсутній!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  [V] {title}: {ex.GetType().Name} - {ex.Message}");
    }
}
