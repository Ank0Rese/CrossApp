using System;
using System.IO;
using Core.Abstractions;

namespace Cli.Sinks;

public sealed class FileSink(string path) : INotificationSink
{
    private readonly string _path = Path.GetFullPath(path);

    public void Write(string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.AppendAllText(_path, message + Environment.NewLine);
        }
        catch (IOException)
        {
            // Помилка запису лога не повинна зривати бізнес-операцію
        }
    }
}