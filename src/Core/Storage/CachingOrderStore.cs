using System;
using System.Collections.Generic;
using System.Linq;
using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class CachingOrderStore(IOrderStore inner) : IOrderStore
{
    private readonly IOrderStore _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly Dictionary<string, Order> _cache = new(StringComparer.OrdinalIgnoreCase);
    private bool _loaded;

    public int InnerReads { get; private set; }
    public int CacheHits { get; private set; }

    private void EnsureLoaded()
    {
        if (_loaded)
        {
            CacheHits++;
            return;
        }

        foreach (var order in _inner.List())
            _cache[order.Id] = order;

        InnerReads++;
        _loaded = true;
    }

    public IReadOnlyList<Order> List()
    {
        EnsureLoaded();
        return _cache.Values.ToList();
    }

    public Order? GetById(string id)
    {
        EnsureLoaded();
        return _cache.GetValueOrDefault(id);
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _inner.Add(item);
        if (_loaded)
            _cache[item.Id] = item;
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _inner.Update(item);
        if (_loaded)
            _cache[item.Id] = item;
    }

    public bool Remove(string id)
    {
        bool removed = _inner.Remove(id);
        if (removed && _loaded)
            _cache.Remove(id);

        return removed;
    }
}