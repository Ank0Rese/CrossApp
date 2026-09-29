using System.Runtime.InteropServices;
namespace Core;

// Record відповідає виключно за зберігання незмінних даних звіту про середовище.
// Використовується замість class, оскільки це DTO (Data Transfer Object) без стану, що змінюється, та поведінки.
public sealed record EnvironmentReport(
    string OsDescription,
    string FrameworkDescription,
    string ProcessArchitecture,
    string DetectedRid,
    string ReportedRid,
    string BaseDirectory,
    string BuildNote);

// Статичний клас містить алгоритми збору даних, не потребує створення екземплярів.
public static class EnvironmentInfo
{
    // Точка взаємодії з класом. Формує та повертає готовий об'єкт звіту.
    public static EnvironmentReport Collect()
    {
// Директиви препроцесора для умовної компіляції (multi-targeting).
// Залежно від вибраного цільового фреймворку (TFM) компілятор ігнорує зайву гілку.
#if NET10_0_OR_GREATER
        const string buildNote = "збірка під net10.0";
#else
        const string buildNote = "збірка під net8.0";
#endif

        return new EnvironmentReport(
            RuntimeInformation.OSDescription,
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
            DetectRid(), // Виклик допоміжного внутрішнього методу
            RuntimeInformation.RuntimeIdentifier,
            AppContext.BaseDirectory,
            buildNote);
    }

    // Ручне збирання RID (Runtime Identifier) для демонстрації логіки його формування.
    private static string DetectRid()
    {
        // Визначення операційної системи за допомогою ланцюжка тернарних операторів.
        string os =
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "win" :
            RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "linux" :
            RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "osx" : "unknown";

        // Визначення архітектури процесора за допомогою виразу зіставлення зі зразком (switch expression).
        string arch = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.X86 => "x86",
            Architecture.Arm64 => "arm64",
            Architecture.Arm => "arm",
            _ => "unknown" // Дискерд (discard): гілка за замовчуванням для неврахованих значень
        };
        
        // Інтерполяція отриманих значень у фінальний рядок формату os-arch (наприклад, win-x64)
        return $"{os}-{arch}";
    }
}