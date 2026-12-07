using Core.Domain;

namespace Core.Reports;

public sealed record StatusSummary(
    OrderStatus Status,
    int OrdersCount,
    decimal TotalAmount);