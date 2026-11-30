using System;
using System.IO;
using System.Linq;
using Core;
using Core.Abstractions;
using Core.Storage;

namespace Cli;

public static class StoreFactory
{
    public static string DefaultDataPath =>
        Path.Combine(AppContext.BaseDirectory, "data", "orders.json");

    public static IOrderStore Create(string[] args)
    {
        bool useFile = args.Contains("--file");
        bool useCache = args.Contains("--cache");

        IOrderStore store = useFile
            ? new FileOrderStore(DefaultDataPath)
            : new InMemoryOrderStore(SampleData.Orders());

        return useCache ? new CachingOrderStore(store) : store;
    }
}