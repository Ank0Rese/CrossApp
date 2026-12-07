namespace Core.Reports;

public sealed record CustomerTopLine(
    string CustomerId,
    int OrdersCount,
    decimal TotalAmount);