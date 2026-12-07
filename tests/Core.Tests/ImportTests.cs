using System.Runtime.CompilerServices;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

public sealed class ImportTests
{
    [Fact]
    public async Task ImportAsync_WhenAlreadyCancelled_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var service = new OrderService(new InMemoryOrderStore());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ImportAsync(new JsonOrderImporter(), "any.json", cts.Token));
    }

    [Fact]
    public async Task ImportAsync_WithInvalidRecordInTempFile_ThrowsDomainException()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"test-bad-{Guid.NewGuid():N}.json");
        try
        {
            const string json = """
            [
              {
                "Id": "ORD-BAD",
                "CustomerId": "CUST-1",
                "Status": "Draft",
                "Lines": [
                  { "ProductId": "SKU-1", "Name": "Товар", "Price": -5, "Quantity": 1 }
                ]
              }
            ]
            """;
            await File.WriteAllTextAsync(tempFile, json);

            var service = new OrderService(new InMemoryOrderStore());
            var ex = await Assert.ThrowsAsync<DomainException>(
                () => service.ImportAsync(new JsonOrderImporter(), tempFile));

            Assert.Contains("Запис 1", ex.Message);
            Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    // Додаткове 2: доведення спрацювання саме таймауту через CreateLinkedTokenSource
    [Fact]
    public async Task ImportAsync_LinkedToken_TriggersTimeoutBeforeUserCancel()
    {
        using var userCts = new CancellationTokenSource();
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(40));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(userCts.Token, timeoutCts.Token);

        var service = new OrderService(new InMemoryOrderStore());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ImportAsync(new SlowFakeImporter(), "ignored.json", linkedCts.Token));

        Assert.True(timeoutCts.IsCancellationRequested);
        Assert.False(userCts.IsCancellationRequested);
    }

    // Додаткове 1 + 3: потоковий імпорт IAsyncEnumerable + IProgress<int> + ідемпотентність
    [Fact]
    public async Task ImportStreamAsync_StreamsOrders_ReportsProgress_AndIsIdempotent()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"test-stream-{Guid.NewGuid():N}.json");
        try
        {
            const string json = """
            [
              {
                "Id": "ORD-S1",
                "CustomerId": "CUST-1",
                "Status": "Confirmed",
                "Lines": [{ "ProductId": "SKU-1", "Name": "Монітор", "Price": 5000, "Quantity": 1 }]
              },
              {
                "Id": "ORD-S2",
                "CustomerId": "CUST-2",
                "Status": "Draft",
                "Lines": [{ "ProductId": "SKU-2", "Name": "Миша", "Price": 900, "Quantity": 2 }]
              }
            ]
            """;
            await File.WriteAllTextAsync(tempFile, json);

            var store = new InMemoryOrderStore();
            var service = new OrderService(store);
            var importer = new JsonOrderImporter();
            var reported = new List<int>();
            var progress = new SyncProgress<int>(v => reported.Add(v));

            int firstAdded = await service.ImportStreamAsync(importer, tempFile, CancellationToken.None, progress);
            int secondAdded = await service.ImportStreamAsync(importer, tempFile);

            Assert.Equal(2, firstAdded);
            Assert.Equal(0, secondAdded);
            Assert.Equal([1, 2], reported);
            Assert.Equal(2, store.List().Count);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    private sealed class SlowFakeImporter : IOrderImporter
    {
        public async Task<IReadOnlyList<Order>> LoadAsync(string path, CancellationToken ct = default)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return [];
        }

        public async IAsyncEnumerable<Order> LoadStreamAsync(
            string path,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            yield break;
        }
    }

    private sealed class SyncProgress<T>(Action<T> onReport) : IProgress<T>
    {
        public void Report(T value) => onReport(value);
    }
}