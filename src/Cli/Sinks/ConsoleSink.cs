using System;
using Core.Abstractions;

namespace Cli.Sinks;

public sealed class ConsoleSink : INotificationSink
{
    public void Write(string message) => Console.WriteLine($"  [ConsoleSink] {message}");
}