using Core;
using Core.Configuration;
using Core.Domain;
using Core.Storage;

namespace Core.Tests;

public sealed class ConfigurationAndStorageTests
{
    [Fact]
    public void ResolveFullPath_CreatesDirectory_AndResolvesRelativePathAgainstBaseDir()
    {
        string baseDir = Path.Combine(Path.GetTempPath(), $"crossapp-cfg-{Guid.NewGuid():N}");
        try
        {
            var opts = new StorageOptions { DataPath = "data", FileName = "orders.json" };
            string fullPath = opts.ResolveFullPath(baseDir);

            Assert.Equal(Path.GetFullPath(Path.Combine(baseDir, "data", "orders.json")), fullPath);
            Assert.True(Directory.Exists(Path.GetDirectoryName(fullPath)));
        }
        finally
        {
            if (Directory.Exists(baseDir)) Directory.Delete(baseDir, recursive: true);
        }
    }

    [Fact]
    public void FileOrderStore_WritesCamelCaseUtf8Atomically_AndReloads()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"crossapp-store-{Guid.NewGuid():N}");
        string file = Path.Combine(dir, "orders.json");
        try
        {
            var store = new FileOrderStore(file);
            var order = Order.Create("ORD-UTF8", "CUST-1");
            order.AddLine(OrderLine.Create("SKU-1", "Клавіатура механічна", 2400m, 1));
            order.Confirm();

            store.Add(order);

            string rawJson = File.ReadAllText(file);
            Assert.Contains("Клавіатура механічна", rawJson);
            Assert.DoesNotContain("\\u04", rawJson);
            Assert.Contains("\"customerId\"", rawJson);
            Assert.False(File.Exists(file + ".tmp"));

            var reloaded = new FileOrderStore(file).GetById("ORD-UTF8");
            Assert.NotNull(reloaded);
            Assert.Equal(2400m, reloaded!.Total);
            Assert.Equal(OrderStatus.Confirmed, reloaded.Status);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void FileOrderStore_WithCorruptedJson_ThrowsDomainException()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"crossapp-corrupt-{Guid.NewGuid():N}");
        string file = Path.Combine(dir, "orders.json");
        try
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(file, "{ broken json");

            var store = new FileOrderStore(file);
            Assert.Throws<DomainException>(() => store.List());
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }
}