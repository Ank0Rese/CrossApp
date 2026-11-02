using System;
using System.Collections.Generic;
using Core.Dto;
using Core.Domain;

namespace Core.Import;

public static class DomainMapper
{
    public static (IReadOnlyList<Order> ValidOrders, IReadOnlyList<string> DomainErrors) MapToDomain(ImportResult<OrderDto> importResult)
    {
        var validOrders = new List<Order>();
        var errors = new List<string>(importResult.Errors);

        foreach (var dto in importResult.Items)
        {
            try
            {
                var order = Order.FromDto(dto);
                validOrders.Add(order);
            }
            catch (Exception ex)
            {
                errors.Add($"Помилка бізнес-правил у замовленні {dto.Id}: {ex.Message}");
            }
        }

        return (validOrders, errors);
    }
}
