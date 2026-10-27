# CrossApp
Наскрізний проєкт з крос-платформного програмування.
Предметна область: Замовлення. Сутності: Customer, Product, Order, OrderLine.
Призначення: оформлення замовлень і підрахунок сум.

## Лабораторна 1: Налаштування середовища і старт проєкту

### Запуск
dotnet build
dotnet run --project src/Cli

## Середовище
.NET SDK 10.0.401
Windows
RID: win-x64

## Додаткові завдання лабораторна 1:

### Self-contained publish
win-x64: 153 МБ
linux-x64: 157 МБ

### JSON
Запуск програми у форматі JSON:
dotnet run --project src/Cli -- --json

## Лабораторна 2: Відокремлення Core та публікація

### Структура Solution
CrossApp/
├── CrossApp.sln
├── README.md
├── .gitignore
└── src/
    ├── Core/
    │   ├── Domain/
    │   ├── Dto/
    │   ├── Storage/
    │   ├── Core.csproj
    │   └── EnvironmentInfo.cs
    └── Cli/
        ├── Cli.csproj
        └── Program.cs

### Домовленість про каталоги в Core
* `Core/Dto/` – record-типи формату даних.
* `Core/Domain/` – сутності з поведінкою та інваріантами.
* `Core/Storage/` – реалізації сховищ.

### Основні команди
* Збірка: `dotnet build`
* Запуск: `dotnet run --project src/Cli`
* Публікація (Self-contained): `dotnet publish src/Cli -c Release -r win-x64 --self-contained true -f net10.0`
* Публікація (Framework-dependent): `dotnet publish src/Cli -c Release -r win-x64 --self-contained false -f net10.0`

### Режими публікації (RID: win-x64)

| Режим | Розмір publish | Потрібен runtime | Примітки |
| framework-dependent | ~0,2 МБ | так (.NET 10) | Базовий режим, 7 файлів |
| self-contained | ~76,8 МБ | ні | Автономний, 192 файли |
| self-contained + SingleFile | ~70,1 МБ | ні | Об'єднано в один .exe |
| self-contained + Trimmed | ~19,5 МБ | ні | Розмір зменшено (35 файлів) |

**Чому trimming небезпечний для коду з рефлексією:**
Trimming видаляє класи та методи, які явно не викликаються в коді. Якщо код використовує рефлексію для динамічного виклику типів, статичний аналізатор може помилково видалити ці типи, що призведе до збоїв роботи програми.

### Лабораторна №3

## Формат даних
Файли імпорту (CSV) використовують роздільник `;`. Підтримуються два типи записів: Товари (P) та Клієнти (C).
