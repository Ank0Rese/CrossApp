using System.Security.Cryptography;
using Api.Contracts;
using Api.Validation;
using Contracts.Orders;
using Core;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");

        // GET /api/orders?page=1&pageSize=20&search=...&sortBy=createdAt&sortDir=desc
        group.MapGet("/", Ok<PagedOrdersResponse> (
            int? page,
            int? pageSize,
            string? search,
            string? sortBy,
            string? sortDir,
            IOrderStore store) =>
        {
            int safePage = Math.Max(page ?? 1, 1);
            int safePageSize = Math.Clamp(pageSize ?? 20, 1, 100);

            IEnumerable<Order> query = store.List();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(o =>
                    o.Id.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.Status.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.Lines.Any(l =>
                        l.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        l.ProductId.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            bool asc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);
            string sortKey = (sortBy ?? "createdAt").Trim().ToLowerInvariant();

            IEnumerable<Order> sorted = (sortKey, asc) switch
            {
                ("id", true) => query.OrderBy(o => o.Id, StringComparer.Ordinal),
                ("id", false) => query.OrderByDescending(o => o.Id, StringComparer.Ordinal),
                ("customerid", true) => query.OrderBy(o => o.CustomerId, StringComparer.OrdinalIgnoreCase).ThenBy(o => o.Id, StringComparer.Ordinal),
                ("customerid", false) => query.OrderByDescending(o => o.CustomerId, StringComparer.OrdinalIgnoreCase).ThenBy(o => o.Id, StringComparer.Ordinal),
                ("status", true) => query.OrderBy(o => o.Status).ThenByDescending(o => o.CreatedAt),
                ("status", false) => query.OrderByDescending(o => o.Status).ThenByDescending(o => o.CreatedAt),
                ("total", true) => query.OrderBy(o => o.Total).ThenBy(o => o.Id, StringComparer.Ordinal),
                ("total", false) => query.OrderByDescending(o => o.Total).ThenBy(o => o.Id, StringComparer.Ordinal),
                ("createdat", true) => query.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id, StringComparer.Ordinal),
                _ => query.OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id, StringComparer.Ordinal)
            };

            var ordered = sorted.ToList();
            int total = ordered.Count;
            var items = ordered
                .Skip((safePage - 1) * safePageSize)
                .Take(safePageSize)
                .Select(OrderContractMapper.ToResponseDto)
                .ToList();

            return TypedResults.Ok(new PagedOrdersResponse(items, total, safePage, safePageSize));
        });

        // GET /api/orders/{id}
        group.MapGet("/{id}", Results<Ok<OrderResponseDto>, NotFound> (string id, IOrderStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(found.ToResponseDto())
                : TypedResults.NotFound());

        // GET /api/orders/{id}/total
        group.MapGet("/{id}/total", Results<Ok<OrderTotalDto>, NotFound> (string id, IOrderStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(new OrderTotalDto(found.Id, found.Lines.Count, found.Total))
                : TypedResults.NotFound());

        // POST /api/orders
        group.MapPost("/", Results<Created<OrderResponseDto>, ValidationProblem> (
            SaveOrderRequest request,
            IOrderStore store) =>
        {
            string id = $"ORD-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}";
            var created = BuildOrder(id, request, createdAt: null);
            store.Add(created);
            return TypedResults.Created($"/api/orders/{created.Id}", created.ToResponseDto());
        })
        .AddEndpointFilter<ValidationFilter<SaveOrderRequest>>();

        // PUT /api/orders/{id}
        group.MapPut("/{id}", Results<Ok<OrderResponseDto>, NotFound, ValidationProblem> (
            string id,
            SaveOrderRequest request,
            IOrderStore store) =>
        {
            var existing = store.GetById(id);
            if (existing is null)
                return TypedResults.NotFound();

            if (existing.Status != OrderStatus.Draft)
                throw new DomainException($"Не можна змінювати замовлення {id} у статусі {existing.Status}.");

            var replacement = BuildOrder(id, request, existing.CreatedAt);
            store.Update(replacement);
            return TypedResults.Ok(replacement.ToResponseDto());
        })
        .AddEndpointFilter<ValidationFilter<SaveOrderRequest>>()
        .ProducesProblem(StatusCodes.Status409Conflict);

        // POST /api/orders/{id}/confirm
        group.MapPost("/{id}/confirm", Results<Ok<OrderResponseDto>, NotFound> (string id, IOrderStore store) =>
        {
            var existing = store.GetById(id);
            if (existing is null)
                return TypedResults.NotFound();

            existing.Confirm();
            store.Update(existing);
            return TypedResults.Ok(existing.ToResponseDto());
        })
        .ProducesProblem(StatusCodes.Status409Conflict);

        // DELETE /api/orders/{id}
        group.MapDelete("/{id}", Results<NoContent, NotFound> (string id, IOrderStore store) =>
            store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.NotFound());
    }

    private static Order BuildOrder(string id, SaveOrderRequest request, DateTimeOffset? createdAt)
    {
        var order = Order.Create(id, request.CustomerId, createdAt);
        foreach (var line in request.Lines)
            order.AddLine(OrderLine.Create(line.ProductId, line.Name, line.Price, line.Quantity));

        return order;
    }
}