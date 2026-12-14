using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfOrderStore(AppDbContext db) : IOrderStore
{
    private static Order ToDomain(OrderRow row)
    {
        if (!Enum.TryParse<OrderStatus>(row.Status, ignoreCase: true, out var status))
            throw new DomainException($"Невідомий статус замовлення в БД: '{row.Status}'.");

        var order = Order.Create(row.Id, row.CustomerId, row.CreatedAt);
        foreach (var line in row.Lines)
            order.AddLine(OrderLine.Create(line.ProductId, line.Name, line.Price, line.Quantity));

        if (status == OrderStatus.Confirmed)
            order.Confirm();
        else if (status == OrderStatus.Cancelled)
            order.Cancel();

        return order;
    }

    private static OrderRow ToRow(Order order) => new()
    {
        Id = order.Id,
        CustomerId = order.CustomerId,
        Status = order.Status.ToString(),
        CreatedAt = order.CreatedAt,
        Lines = order.Lines.Select(l => new OrderLineRow
        {
            OrderId = order.Id,
            ProductId = l.ProductId,
            Name = l.Name,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList()
    };

    public IReadOnlyList<Order> List() =>
        db.Orders
            .AsNoTracking()
            .Include(o => o.Lines.OrderBy(l => l.Id))
            .OrderBy(o => o.Id)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public Order? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        var row = db.Orders
            .AsNoTracking()
            .Include(o => o.Lines.OrderBy(l => l.Id))
            .SingleOrDefault(o => o.Id == id);

        return row is null ? null : ToDomain(row);
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (db.Orders.Any(o => o.Id == item.Id))
            throw new DomainException($"Замовлення з id={item.Id} уже існує.");

        db.Orders.Add(ToRow(item));
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex)
        {
            throw new DomainException($"Не вдалося зберегти замовлення {item.Id}: конфлікт обмежень БД.", ex);
        }
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var row = db.Orders
            .Include(o => o.Lines)
            .SingleOrDefault(o => o.Id == item.Id)
            ?? throw new DomainException($"Немає замовлення з id={item.Id}.");

        row.CustomerId = item.CustomerId;
        row.Status = item.Status.ToString();

        db.OrderLines.RemoveRange(row.Lines);
        row.Lines.Clear();
        foreach (var line in item.Lines)
        {
            row.Lines.Add(new OrderLineRow
            {
                OrderId = row.Id,
                ProductId = line.ProductId,
                Name = line.Name,
                Price = line.Price,
                Quantity = line.Quantity
            });
        }

        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex)
        {
            throw new DomainException($"Не вдалося оновити замовлення {item.Id}: конфлікт обмежень БД.", ex);
        }
    }

    public bool Remove(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;

        var row = db.Orders.SingleOrDefault(o => o.Id == id);
        if (row is null)
            return false;

        db.Orders.Remove(row);
        db.SaveChanges();
        return true;
    }
}