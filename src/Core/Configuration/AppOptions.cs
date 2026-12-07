using System.IO;

namespace Core.Configuration;

public sealed class AppOptions
{
    public string EnvironmentName { get; init; } = "Production";
    public LoggingOptions Logging { get; init; } = new();
    public StorageOptions Storage { get; init; } = new();
    public OrdersOptions Orders { get; init; } = new();
}

public sealed class LoggingOptions
{
    public string MinimumLevel { get; init; } = "Information";
}

public sealed class OrdersOptions
{
    public string Currency { get; init; } = "UAH";
}

public sealed class StorageOptions
{
    public string DataPath { get; init; } = "data";
    public string FileName { get; init; } = "orders.json";

    public string ResolveFullPath(string baseDir)
    {
        string root = Path.IsPathRooted(DataPath)
            ? DataPath
            : Path.Combine(baseDir, DataPath);

        Directory.CreateDirectory(root);
        return Path.GetFullPath(Path.Combine(root, FileName));
    }
}