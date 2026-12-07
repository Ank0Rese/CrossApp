using Core.Domain;

namespace Api.Contracts;

public sealed record OrderLineApiDto(
    string ProductId,
    string Name,
    decimal Price,
    int Quantity);

public sealed record OrderResponseDto(
    string Id,
    string CustomerId,
    string Status,
    DateTimeOffset CreatedAt,
    IReadOnlyList<OrderLineApiDto> Lines,
    decimal Total)
{
    public static OrderResponseDto FromDomain(Order order) =>
        new(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.CreatedAt,
            order.Lines.Select(l => new OrderLineApiDto(l.ProductId, l.Name, l.Price, l.Quantity)).ToList(),
            order.Total);
}

public sealed record OrderTotalDto(
    string OrderId,
    int LinesCount,
    decimal Total);

public sealed record PagedOrdersResponse(
    IReadOnlyList<OrderResponseDto> Items,
    int Total,
    int Page,
    int PageSize);

public sealed record SaveOrderLineRequest(
    string ProductId,
    string Name,
    decimal Price,
    int Quantity);

public sealed record SaveOrderRequest(
    string CustomerId,
    IReadOnlyList<SaveOrderLineRequest> Lines);