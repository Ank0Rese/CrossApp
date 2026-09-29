using Core;
using System.Text.Json;

Console.OutputEncoding = System.Text.Encoding.UTF8;

EnvironmentReport report = EnvironmentInfo.Collect();

var appInfo = new
{
    Title = "CrossApp — практикум з крос-платформного програмування",
    Student = "Юрій Лящук, група ФЕІ-35",
    OSDescription = report.OsDescription,
    ProcessArchitecture = report.ProcessArchitecture,
    Runtime = report.FrameworkDescription,
    DetectedRid = report.DetectedRid,
    ReportedRid = report.ReportedRid,
    AppDirectory = report.BaseDirectory,
    BuildNote = report.BuildNote,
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
    Console.WriteLine($"OC               : {appInfo.OSDescription}");
    Console.WriteLine($"Runtime          : {appInfo.Runtime}");
    Console.WriteLine($"Архітектура      : {appInfo.ProcessArchitecture}");
    Console.WriteLine($"RID (визначено)  : {appInfo.DetectedRid}");
    Console.WriteLine($"RID (від .NET)   : {appInfo.ReportedRid}");
    Console.WriteLine($"Каталог          : {appInfo.AppDirectory}");
    Console.WriteLine($"Додатково        : {appInfo.BuildNote}");
    Console.WriteLine(new string('-', 52));
    Console.WriteLine($"Предметна область: {appInfo.Domain}");
}