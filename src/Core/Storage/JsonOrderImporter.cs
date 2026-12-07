using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Storage;

public sealed class JsonOrderImporter : IOrderImporter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<Order>> LoadAsync(string path, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        await using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);

        List<OrderDto>? dtos;
        try
        {
            dtos = await JsonSerializer.DeserializeAsync<List<OrderDto>>(stream, Options, ct);
        }
        catch (JsonException ex)
        {
            throw new DomainException(
                $"Некоректний JSON у файлі {Path.GetFileName(path)}: {ex.Message}", ex);
        }

        if (dtos is null)
            throw new DomainException($"Файл {Path.GetFileName(path)} не містить списку замовлень.");

        var result = new List<Order>(dtos.Count);
        for (int i = 0; i < dtos.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                result.Add(Order.FromDto(dtos[i]));
            }
            catch (Exception ex) when (ex is ArgumentException or DomainException or InvalidOperationException)
            {
                throw new DomainException($"Запис {i + 1}: {ex.Message}", ex);
            }
        }

        return result;
    }

    // Додаткове 1: потоковий імпорт через IAsyncEnumerable<Order> з [EnumeratorCancellation]
    public async IAsyncEnumerable<Order> LoadStreamAsync(
        string path,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        await using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);

        await using var enumerator = JsonSerializer
            .DeserializeAsyncEnumerable<OrderDto>(stream, Options, ct)
            .GetAsyncEnumerator(ct);

        int index = 0;
        while (true)
        {
            ct.ThrowIfCancellationRequested();

            bool hasNext;
            try
            {
                hasNext = await enumerator.MoveNextAsync();
            }
            catch (JsonException ex)
            {
                throw new DomainException(
                    $"Некоректний JSON у файлі {Path.GetFileName(path)}: {ex.Message}", ex);
            }

            if (!hasNext)
                yield break;

            index++;
            OrderDto? dto = enumerator.Current;
            if (dto is null)
                throw new DomainException($"Запис {index}: порожній об'єкт замовлення.");

            Order order;
            try
            {
                order = Order.FromDto(dto);
            }
            catch (Exception ex) when (ex is ArgumentException or DomainException or InvalidOperationException)
            {
                throw new DomainException($"Запис {index}: {ex.Message}", ex);
            }

            yield return order;
        }
    }
}