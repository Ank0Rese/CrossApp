using System.ComponentModel.DataAnnotations;
using Contracts.Orders;

namespace Web.Models;

public sealed class OrderFormModel
{
    [Required(ErrorMessage = "Ідентифікатор клієнта обов'язковий.")]
    [StringLength(50, ErrorMessage = "Ідентифікатор клієнта не може перевищувати 50 символів.")]
    public string CustomerId { get; set; } = "";

    public List<OrderLineFormModel> Lines { get; set; } = [];

    public SaveOrderRequest ToRequest() =>
        new(
            CustomerId,
            Lines.Select(l => new SaveOrderLineRequest(l.ProductId, l.Name, l.Price, l.Quantity)).ToList());

    public static OrderFormModel FromDto(OrderResponseDto dto) => new()
    {
        CustomerId = dto.CustomerId,
        Lines = dto.Lines.Select(l => new OrderLineFormModel
        {
            ProductId = l.ProductId,
            Name = l.Name,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList()
    };
}

public sealed class OrderLineFormModel
{
    [Required(ErrorMessage = "Артикул товару обов'язковий.")]
    [StringLength(50, ErrorMessage = "Артикул не може перевищувати 50 символів.")]
    public string ProductId { get; set; } = "";

    [Required(ErrorMessage = "Назва товару обов'язкова.")]
    [StringLength(200, ErrorMessage = "Назва не може перевищувати 200 символів.")]
    public string Name { get; set; } = "";

    [Range(0.01, 100000000, ErrorMessage = "Ціна має бути додатною.")]
    public decimal Price { get; set; } = 100m;

    [Range(1, 1000000, ErrorMessage = "Кількість має бути більшою за 0.")]
    public int Quantity { get; set; } = 1;
}

public sealed record ApiResult(
    bool Ok,
    string? Message = null,
    Dictionary<string, string[]>? Errors = null,
    int? StatusCode = null);

public sealed record ApiResult<T>(
    bool Ok,
    T? Data = default,
    string? Message = null,
    int? StatusCode = null);

public sealed record ProblemResponse(
    string? Title,
    string? Detail,
    int? Status,
    Dictionary<string, string[]>? Errors);