using System;
using System.Collections.Generic;
using System.Linq;
using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly object _sync = new();
    private readonly Dictionary<string, Order> _items = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryOrderStore(IEnumerable<Order>? seed = null)
    {
        if (seed is null) return;
        foreach (var order in seed)
            _items[order.Id] = order;
    }

    public IReadOnlyList<Order> List()
    {
        lock (_sync)
            return _items.Values.ToList();
    }

    public Order? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        lock (_sync)
            return _items.GetValueOrDefault(id);
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_sync)
        {
            if (_items.ContainsKey(item.Id))
                throw new DomainException($"Замовлення з id={item.Id} уже існує.");

            _items[item.Id] = item;
        }
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_sync)
        {
            if (!_items.ContainsKey(item.Id))
                throw new DomainException($"Немає замовлення з id={item.Id}.");

            _items[item.Id] = item;
        }
    }

    public bool Remove(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        lock (_sync)
            return _items.Remove(id);
    }
}