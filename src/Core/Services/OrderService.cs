using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Core.Abstractions;
using Core.Domain;
using Core.Events;

namespace Core.Services;

public sealed class OrderService(IOrderStore store, INotificationSink? sink = null)
{
    private readonly IOrderStore _store = store ?? throw new ArgumentNullException(nameof(store));
    private readonly INotificationSink? _sink = sink;

    public event EventHandler<OrderChangedEventArgs>? Changed;

    private void OnChanged(Order order, OrderChangeKind kind)
    {
        var args = new OrderChangedEventArgs(order.Id, kind, order.Lines.Count, order.Total);
        Changed?.Invoke(this, args);
        _sink?.Write($"{args.At:HH:mm:ss} {args.Kind,-14} {args.OrderId} позицій: {args.LinesCount,2} -> сума: {args.Total:F2}");
    }

    public Order CreateOrder(string customerId)
    {
        string id = $"ORD-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var order = Order.Create(id, customerId);
        _store.Add(order);
        OnChanged(order, OrderChangeKind.OrderCreated);
        return order;
    }

    public void AddLine(string orderId, string productId, string name, decimal price, int quantity)
    {
        var order = _store.GetById(orderId)
            ?? throw new DomainException($"Немає замовлення з id={orderId}.");

        var line = OrderLine.Create(productId, name, price, quantity);
        order.AddLine(line);
        _store.Update(order);
        OnChanged(order, OrderChangeKind.LineAdded);
    }

    public void Confirm(string orderId)
    {
        var order = _store.GetById(orderId)
            ?? throw new DomainException($"Немає замовлення з id={orderId}.");

        order.Confirm();
        _store.Update(order);
        OnChanged(order, OrderChangeKind.OrderConfirmed);
    }

    public void Cancel(string orderId)
    {
        var order = _store.GetById(orderId)
            ?? throw new DomainException($"Немає замовлення з id={orderId}.");

        order.Cancel();
        _store.Update(order);
        OnChanged(order, OrderChangeKind.OrderCancelled);
    }

    public async Task<int> ImportAsync(
        IOrderImporter importer,
        string path,
        CancellationToken ct = default,
        IProgress<int>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(importer);
        ct.ThrowIfCancellationRequested();

        var items = await importer.LoadAsync(path, ct);
        int added = 0;
        int total = items.Count;
        int lastPercent = -1;

        for (int i = 0; i < total; i++)
        {
            ct.ThrowIfCancellationRequested();

            var item = items[i];
            if (_store.GetById(item.Id) is null)
            {
                _store.Add(item);
                OnChanged(item, OrderChangeKind.OrderCreated);
                added++;
            }

            int percent = (int)((i + 1) * 100L / total);
            if (percent != lastPercent)
            {
                progress?.Report(percent);
                lastPercent = percent;
            }
        }

        if (total == 0)
            progress?.Report(100);

        return added;
    }

    // Додаткове 1 + 3: потоковий імпорт через await foreach
    public async Task<int> ImportStreamAsync(
        IOrderImporter importer,
        string path,
        CancellationToken ct = default,
        IProgress<int>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(importer);
        ct.ThrowIfCancellationRequested();

        int added = 0;
        int processed = 0;

        await foreach (var item in importer.LoadStreamAsync(path, ct).WithCancellation(ct))
        {
            ct.ThrowIfCancellationRequested();
            processed++;

            if (_store.GetById(item.Id) is null)
            {
                _store.Add(item);
                OnChanged(item, OrderChangeKind.OrderCreated);
                added++;
            }

            progress?.Report(processed);
        }

        return added;
    }

    public IReadOnlyList<Order> All() => _store.List();

    public Order? Find(string id) => _store.GetById(id);

    public IReadOnlyList<Order> FindAll(Func<Order, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _store.List().Where(predicate).ToList();
    }

    public IReadOnlyList<Order> Search(Func<Order, bool> predicate) => FindAll(predicate);
}