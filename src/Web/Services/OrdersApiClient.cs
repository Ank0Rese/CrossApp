using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Contracts.Orders;
using Web.Models;

namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    private const string UnavailableMessage = "API недоступний. Перевірте, чи запущено src/Api.";

    public async Task<ApiResult<PagedOrdersResponse>> ListAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? sortBy = "createdAt",
        string? sortDir = "desc",
        CancellationToken ct = default)
    {
        var query = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}"
        };

        if (!string.IsNullOrWhiteSpace(search))
            query.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (!string.IsNullOrWhiteSpace(sortBy))
            query.Add($"sortBy={Uri.EscapeDataString(sortBy)}");
        if (!string.IsNullOrWhiteSpace(sortDir))
            query.Add($"sortDir={Uri.EscapeDataString(sortDir)}");

        string url = $"api/orders?{string.Join('&', query)}";

        try
        {
            using var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await ReadErrorAsync(response, ct);
                return new ApiResult<PagedOrdersResponse>(false, Message: err.Message, StatusCode: err.StatusCode);
            }

            var data = await response.Content.ReadFromJsonAsync<PagedOrdersResponse>(ct)
                ?? new PagedOrdersResponse([], 0, page, pageSize);

            return new ApiResult<PagedOrdersResponse>(true, data, StatusCode: (int)response.StatusCode);
        }
        catch (HttpRequestException)
        {
            return new ApiResult<PagedOrdersResponse>(false, Message: UnavailableMessage);
        }
    }

    public async Task<ApiResult<OrderResponseDto>> GetByIdAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.GetAsync($"api/orders/{Uri.EscapeDataString(id)}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult<OrderResponseDto>(
                    false,
                    Message: "Замовлення не знайдено — можливо, його вже видалили.",
                    StatusCode: StatusCodes.Status404NotFound);
            }

            if (!response.IsSuccessStatusCode)
            {
                var err = await ReadErrorAsync(response, ct);
                return new ApiResult<OrderResponseDto>(false, Message: err.Message, StatusCode: err.StatusCode);
            }

            var dto = await response.Content.ReadFromJsonAsync<OrderResponseDto>(ct);
            return new ApiResult<OrderResponseDto>(true, dto, StatusCode: (int)response.StatusCode);
        }
        catch (HttpRequestException)
        {
            return new ApiResult<OrderResponseDto>(false, Message: UnavailableMessage);
        }
    }

    public Task<ApiResult> CreateAsync(SaveOrderRequest request, CancellationToken ct = default) =>
        SendJsonAsync(HttpMethod.Post, "api/orders", request, ct);

    public Task<ApiResult> UpdateAsync(string id, SaveOrderRequest request, CancellationToken ct = default) =>
        SendJsonAsync(HttpMethod.Put, $"api/orders/{Uri.EscapeDataString(id)}", request, ct);

    public Task<ApiResult> ConfirmAsync(string id, CancellationToken ct = default) =>
        SendEmptyAsync(HttpMethod.Post, $"api/orders/{Uri.EscapeDataString(id)}/confirm", ct);

    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendEmptyAsync(HttpMethod.Delete, $"api/orders/{Uri.EscapeDataString(id)}", ct);

    private async Task<ApiResult> SendJsonAsync(HttpMethod method, string url, SaveOrderRequest payload, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(payload)
            };
            using var response = await http.SendAsync(request, ct);
            return response.IsSuccessStatusCode
                ? new ApiResult(true, StatusCode: (int)response.StatusCode)
                : await ReadErrorAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, UnavailableMessage);
        }
    }

    private async Task<ApiResult> SendEmptyAsync(HttpMethod method, string url, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            using var response = await http.SendAsync(request, ct);
            return response.IsSuccessStatusCode
                ? new ApiResult(true, StatusCode: (int)response.StatusCode)
                : await ReadErrorAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, UnavailableMessage);
        }
    }

    private static async Task<ApiResult> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        int code = (int)response.StatusCode;

        if (response.StatusCode == HttpStatusCode.NotFound)
            return new ApiResult(false, "Замовлення не знайдено — можливо, його вже видалили.", StatusCode: code);

        ProblemResponse? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
        }
        catch (JsonException)
        {
        }

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return new ApiResult(
                false,
                problem?.Title ?? "Дані не пройшли перевірку.",
                problem?.Errors,
                code);
        }

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return new ApiResult(
                false,
                problem?.Detail ?? problem?.Title ?? "Конфлікт бізнес-правила.",
                StatusCode: code);
        }

        return new ApiResult(false, problem?.Detail ?? problem?.Title ?? $"Сервер повернув помилку {code}.", StatusCode: code);
    }
}