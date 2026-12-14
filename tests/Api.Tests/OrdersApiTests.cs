using System.Net;
using System.Net.Http.Json;
using System.Text;
using Contracts.Orders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Api.Tests;

public sealed class OrdersApiTests
{
    private sealed class SqliteApiFactory(string? existingDbPath = null, bool deleteOnDispose = true)
        : WebApplicationFactory<Program>
    {
        public string DbPath { get; } = existingDbPath
            ?? Path.Combine(Path.GetTempPath(), $"crossapp-api-test-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:AppDb", $"Data Source={DbPath}");
            builder.UseSetting("Cors:WebOrigin", "http://localhost:5090");
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            SqliteConnection.ClearAllPools();

            if (!deleteOnDispose)
                return;

            TryDelete(DbPath);
            TryDelete(DbPath + "-wal");
            TryDelete(DbPath + "-shm");
        }

        private static void TryDelete(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public async Task PostOrder_Returns201WithLocation_AndGetByLocationReturns200()
    {
        await using var factory = new SqliteApiFactory();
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
        await using var factory = new SqliteApiFactory();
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
        await using var factory = new SqliteApiFactory();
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
        await using var factory = new SqliteApiFactory();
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
        await using var factory = new SqliteApiFactory();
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
        await using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();

        for (int i = 1; i <= 3; i++)
        {
            var req = new SaveOrderRequest(
                "CUST-001",
                [new SaveOrderLineRequest($"SKU-{i}", $"Товар {i}", 100m * i, 1)]);
            var resp = await client.PostAsJsonAsync("/api/orders", req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        }

        var other = new SaveOrderRequest(
            "CUST-002",
            [new SaveOrderLineRequest("SKU-9", "Інший товар", 500m, 1)]);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/orders", other)).StatusCode);

        var response = await client.GetAsync("/api/orders?page=1&pageSize=2&search=CUST-001");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var paged = await response.Content.ReadFromJsonAsync<PagedOrdersResponse>();
        Assert.NotNull(paged);
        Assert.Equal(1, paged!.Page);
        Assert.Equal(2, paged.PageSize);
        Assert.Equal(3, paged.Total);
        Assert.Equal(2, paged.Items.Count);
        Assert.All(paged.Items, item => Assert.Equal("CUST-001", item.CustomerId));
    }

    [Fact]
    public async Task OrderPersists_AcrossHostRestarts()
    {
        string sharedDbPath = Path.Combine(Path.GetTempPath(), $"crossapp-persist-{Guid.NewGuid():N}.db");
        string createdId;

        await using (var firstHost = new SqliteApiFactory(sharedDbPath, deleteOnDispose: false))
        using (var client1 = firstHost.CreateClient())
        {
            var req = new SaveOrderRequest(
                "CUST-PERSIST",
                [
                    new SaveOrderLineRequest("SKU-A", "Кабель UTP", 25.50m, 10),
                    new SaveOrderLineRequest("SKU-B", "Конектор RJ45", 5m, 20)
                ]);

            var postResp = await client1.PostAsJsonAsync("/api/orders", req);
            Assert.Equal(HttpStatusCode.Created, postResp.StatusCode);
            createdId = (await postResp.Content.ReadFromJsonAsync<OrderResponseDto>())!.Id;
        }

        await using (var secondHost = new SqliteApiFactory(sharedDbPath, deleteOnDispose: true))
        using (var client2 = secondHost.CreateClient())
        {
            var getResp = await client2.GetAsync($"/api/orders/{createdId}");
            Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

            var restored = await getResp.Content.ReadFromJsonAsync<OrderResponseDto>();
            Assert.NotNull(restored);
            Assert.Equal("CUST-PERSIST", restored!.CustomerId);
            Assert.Equal(2, restored.Lines.Count);
            Assert.Equal(355m, restored.Total);
        }
    }

    [Fact]
    public async Task GetOrders_WithServerSideSorting_ReturnsOrderedByTotal()
    {
        await using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();

        decimal[] totals = [500m, 150m, 1200m];
        foreach (decimal price in totals)
        {
            var req = new SaveOrderRequest("CUST-SORT", [new SaveOrderLineRequest("SKU-S", "Item", price, 1)]);
            Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/orders", req)).StatusCode);
        }

        var ascResp = await client.GetFromJsonAsync<PagedOrdersResponse>("/api/orders?sortBy=total&sortDir=asc");
        Assert.NotNull(ascResp);
        Assert.Equal([150m, 500m, 1200m], ascResp!.Items.Select(x => x.Total).ToArray());

        var descResp = await client.GetFromJsonAsync<PagedOrdersResponse>("/api/orders?sortBy=total&sortDir=desc");
        Assert.NotNull(descResp);
        Assert.Equal([1200m, 500m, 150m], descResp!.Items.Select(x => x.Total).ToArray());
    }

    [Fact]
    public async Task CorsPolicy_ReturnsAllowOriginHeader_ForConfiguredWebOrigin()
    {
        await using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/orders");
        request.Headers.Add("Origin", "http://localhost:5090");

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values));
        Assert.Contains("http://localhost:5090", values);
    }
}