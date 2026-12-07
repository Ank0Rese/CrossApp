using Core.Domain;

namespace Core.Reports;

public sealed record OrderReportLine(
    string OrderId,
    string CustomerId,
    OrderStatus Status,
    int LinesCount,
    decimal Total);