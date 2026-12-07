using Core;
using Core.Domain;
using Core.Events;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

public sealed class OrderServiceTests
{
    [Fact]
    public void AddLine_UpdatesTotal_AndRaisesChangedOncePerOperation()
    {
        var store = new InMemoryOrderStore();
        var service = new OrderService(store);
        var events = new List<OrderChangedEventArgs>();
        service.Changed += (_, e) => events.Add(e);

        var created = service.CreateOrder("CUST-1");
        service.AddLine(created.Id, "SKU-1", "Кабель", 150m, 2);
        service.AddLine(created.Id, "SKU-2", "Конектор", 50m, 4);

        var saved = store.GetById(created.Id)!;
        Assert.Equal(500m, saved.Total);
        Assert.Equal(3, events.Count);
        Assert.Equal(OrderChangeKind.OrderCreated, events[0].Kind);
        Assert.Equal(OrderChangeKind.LineAdded, events[1].Kind);
        Assert.Equal(500m, events[2].Total);
    }

    [Fact]
    public void AddLine_OnConfirmedOrder_ThrowsDomainException_AndKeepsState()
    {
        var store = new InMemoryOrderStore();
        var service = new OrderService(store);
        var order = service.CreateOrder("CUST-1");
        service.AddLine(order.Id, "SKU-1", "Миша", 1000m, 1);
        service.Confirm(order.Id);

        int eventsBefore = 0;
        service.Changed += (_, _) => eventsBefore++;

        Assert.Throws<DomainException>(() =>
            service.AddLine(order.Id, "SKU-2", "Килимок", 300m, 1));

        var saved = store.GetById(order.Id)!;
        Assert.Single(saved.Lines);
        Assert.Equal(1000m, saved.Total);
        Assert.Equal(0, eventsBefore);
    }

    [Fact]
    public void AddLine_WithNegativePrice_ThrowsArgumentOutOfRangeException_AndKeepsState()
    {
        var store = new InMemoryOrderStore();
        var service = new OrderService(store);
        var order = service.CreateOrder("CUST-1");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            service.AddLine(order.Id, "SKU-1", "Брак", -10m, 1));

        Assert.Empty(store.GetById(order.Id)!.Lines);
    }

    [Fact]
    public void Confirm_EmptyOrder_ThrowsDomainException()
    {
        var service = new OrderService(new InMemoryOrderStore());
        var order = service.CreateOrder("CUST-1");

        Assert.Throws<DomainException>(() => service.Confirm(order.Id));
    }
}