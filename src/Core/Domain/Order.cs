using System;
using System.Collections.Generic;
using System.Linq;
using Core.Dto;

namespace Core.Domain;

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    public string Id { get; }
    public string CustomerId { get; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public decimal Total => _lines.Sum(l => l.Price * l.Quantity);

    private Order(string id, string customerId, OrderStatus status, DateTimeOffset createdAt)
    {
        Id = id;
        CustomerId = customerId;
        Status = status;
        CreatedAt = createdAt;
    }

    public static Order Create(string id, string customerId, DateTimeOffset? createdAt = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("ID замовлення обов'язкове", nameof(id));
        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentException("ID клієнта обов'язкове", nameof(customerId));

        return new Order(id.Trim(), customerId.Trim(), OrderStatus.Draft, createdAt ?? DateTimeOffset.UtcNow);
    }

    public void AddLine(OrderLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Status != OrderStatus.Draft)
            throw new DomainException($"Замовлення {Id} вже підтверджене або скасоване, рядки додавати не можна");

        _lines.Add(line);
    }

    public void Confirm()
    {
        if (_lines.Count == 0)
            throw new DomainException($"Не можна підтвердити порожнє замовлення {Id}");

        ChangeStatus(OrderStatus.Confirmed);
    }

    public void Cancel() => ChangeStatus(OrderStatus.Cancelled);

    private void ChangeStatus(OrderStatus newStatus)
    {
        Status = (Status, newStatus) switch
        {
            (OrderStatus.Draft, OrderStatus.Confirmed) => newStatus,
            (OrderStatus.Draft, OrderStatus.Cancelled) => newStatus,
            (OrderStatus.Confirmed, OrderStatus.Cancelled) => newStatus,
            _ => throw new DomainException($"Неприпустимий перехід статусу з {Status} у {newStatus}")
        };
    }

    public OrderDto ToDto() => new(Id, CustomerId, Status.ToString(), _lines.Select(l => l.ToDto()).ToList());

    public static Order FromDto(OrderDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!Enum.TryParse<OrderStatus>(dto.Status, ignoreCase: true, out var status))
            throw new ArgumentException($"Невідомий статус замовлення: '{dto.Status}'", nameof(dto));

        var order = Create(dto.Id, dto.CustomerId);
        foreach (var lineDto in dto.Lines ?? [])
            order.AddLine(OrderLine.FromDto(lineDto));

        if (status == OrderStatus.Confirmed)
            order.Confirm();
        else if (status == OrderStatus.Cancelled)
            order.Cancel();

        return order;
    }

    public override string ToString() =>
        $"{Id,-12} | Клієнт: {CustomerId,-8} | Статус: {Status,-9} | Позицій: {_lines.Count,2} | Сума: {Total,9:F2}";
}