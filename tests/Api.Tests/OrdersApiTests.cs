using System.Net;
using System.Net.Http.Json;
using System.Text;
using Api.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

public sealed class OrdersApiTests
{
    [Fact]
    public async Task PostOrder_Returns201WithLocation_AndGetByLocationReturns200()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var request = new SaveOrderRequest(
            "CUST-777",
            [new SaveOrderLineRequest("SKU-1", "Монітор 27", 8500m, 1)]);

        var postResponse = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        Assert.NotNull(postResponse.Headers.Location);

        var created = await postResponse.Content.ReadFromJsonAsync<OrderResponseDto>();
        Assert.NotNull(created);
        Assert.Equal("CUST-777", created!.CustomerId);
        Assert.Equal(8500m, created.Total);

        var getResponse = await client.GetAsync(postResponse.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var fetched = await getResponse.Content.ReadFromJsonAsync<OrderResponseDto>();
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched!.Id);
    }

    [Fact]
    public async Task FullCrudCycle_CreateUpdateDelete_ThenGetReturns404()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var createReq = new SaveOrderRequest(
            "CUST-800",
            [new SaveOrderLineRequest("SKU-1", "Миша", 1000m, 1)]);

        var postResp = await client.PostAsJsonAsync("/api/orders", createReq);
        var created = (await postResp.Content.ReadFromJsonAsync<OrderResponseDto>())!;

        var updateReq = new SaveOrderRequest(
            "CUST-800",
            [new SaveOrderLineRequest("SKU-1", "Миша Pro", 1500m, 2)]);

        var putResp = await client.PutAsJsonAsync($"/api/orders/{created.Id}", updateReq);
        Assert.Equal(HttpStatusCode.OK, putResp.StatusCode);
        var updated = (await putResp.Content.ReadFromJsonAsync<OrderResponseDto>())!;
        Assert.Equal(3000m, updated.Total);

        var totalResp = await client.GetAsync($"/api/orders/{created.Id}/total");
        Assert.Equal(HttpStatusCode.OK, totalResp.StatusCode);
        var totalDto = (await totalResp.Content.ReadFromJsonAsync<OrderTotalDto>())!;
        Assert.Equal(3000m, totalDto.Total);

        var deleteResp = await client.DeleteAsync($"/api/orders/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var afterDelete = await client.GetAsync($"/api/orders/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task PostOrder_WithInvalidData_Returns400ValidationProblem()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var invalid = new SaveOrderRequest("", []);
        var response = await client.PostAsJsonAsync("/api/orders", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("CustomerId", problem!.Errors.Keys);
        Assert.Contains("Lines", problem.Errors.Keys);
    }

    [Fact]
    public async Task PostOrder_WithEmptyOrMalformedJson_Returns400WithoutExceptionDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var badContent = new StringContent(
            """{"customerId":"CUST-1","lines":[{"productId":"P1","name":"X","price":10,"quantity":"abc"}]}""",
            Encoding.UTF8,
            "application/json");

        var badResp = await client.PostAsync("/api/orders", badContent);
        string badBody = await badResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);
        Assert.DoesNotContain("Exception", badBody, StringComparison.OrdinalIgnoreCase);

        using var emptyContent = new StringContent("", Encoding.UTF8, "application/json");
        var emptyResp = await client.PostAsync("/api/orders", emptyContent);
        string emptyBody = await emptyResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, emptyResp.StatusCode);
        Assert.DoesNotContain("Exception", emptyBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConfirmOrder_Twice_Returns409ConflictProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var createReq = new SaveOrderRequest(
            "CUST-900",
            [new SaveOrderLineRequest("SKU-1", "Клавіатура", 2000m, 1)]);
        var postResp = await client.PostAsJsonAsync("/api/orders", createReq);
        var created = (await postResp.Content.ReadFromJsonAsync<OrderResponseDto>())!;

        var firstConfirm = await client.PostAsync($"/api/orders/{created.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, firstConfirm.StatusCode);

        var secondConfirm = await client.PostAsync($"/api/orders/{created.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, secondConfirm.StatusCode);

        var problem = await secondConfirm.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(409, problem!.Status);
    }

    [Fact]
    public async Task GetOrders_WithPaginationAndSearch_ReturnsExpectedSliceAndTotal()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/orders?page=1&pageSize=2&search=CUST-001");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var paged = await response.Content.ReadFromJsonAsync<PagedOrdersResponse>();
        Assert.NotNull(paged);
        Assert.Equal(1, paged!.Page);
        Assert.Equal(2, paged.PageSize);
        Assert.True(paged.Total >= 2);
        Assert.Equal(2, paged.Items.Count);
        Assert.All(paged.Items, item => Assert.Equal("CUST-001", item.CustomerId));
    }
}