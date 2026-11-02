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
    
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public decimal Total => _lines.Sum(l => l.Price * l.Quantity);

    private Order(string id, string customerId, OrderStatus status)
    {
        Id = id;
        CustomerId = customerId;
        Status = status;
    }

    public static Order Create(string id, string customerId)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("ID замовлення обов'язкове", nameof(id));
        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentException("ID клієнта обов'язкове", nameof(customerId));

        return new Order(id.Trim(), customerId.Trim(), OrderStatus.Draft);
    }

    public void AddLine(OrderLine line)
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException($"Замовлення {Id} вже підтверджене або скасоване, рядки додавати не можна");
        
        _lines.Add(line);
    }

    public void Confirm()
    {
        if (_lines.Count == 0)
            throw new InvalidOperationException($"Не можна підтвердити порожнє замовлення {Id}");
            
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
            _ => throw new InvalidOperationException($"Неприпустимий перехід статусу з {Status} у {newStatus}")
        };
    }

    public OrderDto ToDto() => new(Id, CustomerId, Status.ToString(), _lines.Select(l => l.ToDto()).ToList());

    public static Order FromDto(OrderDto dto)
    {
        var order = new Order(dto.Id, dto.CustomerId, Enum.Parse<OrderStatus>(dto.Status));
        foreach (var lineDto in dto.Lines)
            order._lines.Add(OrderLine.FromDto(lineDto));
        return order;
    }
}
