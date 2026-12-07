using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Storage;

public sealed class FileOrderStore(string path) : IOrderStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _path = Path.GetFullPath(path);
    private readonly Dictionary<string, Order> _cache = new(StringComparer.OrdinalIgnoreCase);
    private bool _loaded;

    public IReadOnlyList<Order> List()
    {
        EnsureLoaded();
        return _cache.Values.ToList();
    }

    public Order? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        EnsureLoaded();
        return _cache.GetValueOrDefault(id);
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureLoaded();

        if (_cache.ContainsKey(item.Id))
            throw new DomainException($"Замовлення з id={item.Id} уже існує.");

        _cache[item.Id] = item;
        Flush();
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureLoaded();

        if (!_cache.ContainsKey(item.Id))
            throw new DomainException($"Немає замовлення з id={item.Id}.");

        _cache[item.Id] = item;
        Flush();
    }

    public bool Remove(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        EnsureLoaded();

        if (!_cache.Remove(id)) return false;
        Flush();
        return true;
    }

    public static void ExportToFile(string path, IEnumerable<Order> orders)
    {
        string fullPath = Path.GetFullPath(path);
        var dtos = orders.Select(o => o.ToDto()).ToList();
        WriteAtomically(fullPath, dtos);
    }

    private void EnsureLoaded()
    {
        if (_loaded) return;

        if (!File.Exists(_path))
        {
            _loaded = true;
            return;
        }

        List<OrderDto> dtos;
        try
        {
            string json = File.ReadAllText(_path);
            dtos = JsonSerializer.Deserialize<List<OrderDto>>(json, JsonOptions)
                ?? throw new DomainException($"Файл {Path.GetFileName(_path)} не містить списку замовлень.");
        }
        catch (JsonException ex)
        {
            throw new DomainException($"Пошкоджений JSON у файлі {Path.GetFileName(_path)}: {ex.Message}", ex);
        }

        _cache.Clear();
        for (int i = 0; i < dtos.Count; i++)
        {
            try
            {
                var order = Order.FromDto(dtos[i]);
                _cache[order.Id] = order;
            }
            catch (Exception ex) when (ex is ArgumentException or DomainException)
            {
                throw new DomainException($"Помилка у записі {i + 1} файлу {Path.GetFileName(_path)}: {ex.Message}", ex);
            }
        }

        _loaded = true;
    }

    private void Flush()
    {
        var dtos = _cache.Values.Select(o => o.ToDto()).ToList();
        WriteAtomically(_path, dtos);
    }

    private static void WriteAtomically(string targetPath, List<OrderDto> dtos)
    {
        string directory = Path.GetDirectoryName(targetPath)!;
        Directory.CreateDirectory(directory);

        string tmpPath = targetPath + ".tmp";
        File.WriteAllText(tmpPath, JsonSerializer.Serialize(dtos, JsonOptions));
        File.Move(tmpPath, targetPath, overwrite: true);
    }
}