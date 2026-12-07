using Core.Reports;

namespace Core.Tests;

public sealed class ReportServiceTests
{
    [Theory]
    [InlineData(4000, 2)]
    [InlineData(1000, 3)]
    [InlineData(5000, 0)]
    public void ExpensiveOrders_CountsOnlyAtOrAboveThreshold(decimal minTotal, int expectedCount)
    {
        var result = ReportService.ExpensiveOrders(TestData.Orders(), minTotal);
        Assert.Equal(expectedCount, result.Count);
    }

    [Fact]
    public void TopCustomersByTotal_IsDeterministicOnEqualTotals()
    {
        // CUST-A і CUST-B мають по 4000; другий ключ сортування (CustomerId) гарантує порядок CUST-A, CUST-B
        var top = ReportService.TopCustomersByTotal(TestData.Orders(), 2);
        Assert.Equal(["CUST-A", "CUST-B"], top.Select(c => c.CustomerId));
    }

    [Fact]
    public void Totals_OnEmptyCollection_ReturnsZerosWithoutException()
    {
        var totals = ReportService.Totals([]);
        Assert.Equal((0, 0m, 0m, 0m), totals);
    }
}