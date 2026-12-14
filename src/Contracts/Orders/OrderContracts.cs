namespace Contracts.Orders;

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
    decimal Total);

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