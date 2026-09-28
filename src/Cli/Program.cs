using System.Runtime.InteropServices;
using System.Text.Json;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var appInfo = new
{
    Title = "CrossApp — практикум з крос-платформного програмування",
    Student = "Юрій Лящук, група ФЕІ-35",
    OSDescription = RuntimeInformation.OSDescription,
    EnvironmentOS = Environment.OSVersion.ToString(),
    ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
    DotNetVersion = Environment.Version.ToString(),
    Runtime = RuntimeInformation.FrameworkDescription,
    AppDirectory = AppContext.BaseDirectory,
    CurrentDirectory = Environment.CurrentDirectory,
    Domain = "Замовлення (клієнти, товари, замовлення, рядки замовлення)"
};

if (args.Contains("--json"))
{
    var jsonOptions = new JsonSerializerOptions 
    { 
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping 
    };
    Console.WriteLine(JsonSerializer.Serialize(appInfo, jsonOptions));
}
else
{
    Console.WriteLine(appInfo.Title);
    Console.WriteLine($"Студент: {appInfo.Student}");
    Console.WriteLine(new string('-', 52));
    Console.WriteLine($"OC (OSDescription): {appInfo.OSDescription}");
    Console.WriteLine($"OC (Environment) : {appInfo.EnvironmentOS}");
    Console.WriteLine($"Архітектура процесу: {appInfo.ProcessArchitecture}");
    Console.WriteLine($"Версія.NET (CLR): {appInfo.DotNetVersion}");
    Console.WriteLine($"Runtime : {appInfo.Runtime}");
    Console.WriteLine($"Каталог застосунку: {appInfo.AppDirectory}");
    Console.WriteLine($"Поточний каталог : {appInfo.CurrentDirectory}");
    Console.WriteLine(new string('-', 52));
    Console.WriteLine($"Предметна область: {appInfo.Domain}");
}