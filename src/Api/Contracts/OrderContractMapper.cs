using Contracts.Orders;
using Core.Domain;

namespace Api.Contracts;

public static class OrderContractMapper
{
    public static OrderResponseDto ToResponseDto(this Order order) =>
        new(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.CreatedAt,
            order.Lines.Select(l => new OrderLineApiDto(l.ProductId, l.Name, l.Price, l.Quantity)).ToList(),
            order.Total);
}