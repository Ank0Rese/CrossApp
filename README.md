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

### Інваріанти доменної моделі (Лабораторна 4)
1. **Ідентифікатори**: `Id` замовлення, клієнта та товару не можуть бути порожніми (`ArgumentException`).
2. **Числа**: Ціна товару >= 0, кількість >= 1 (`ArgumentOutOfRangeException`).
3. **Стан**: Не можна підтвердити замовлення без рядків (`InvalidOperationException`).
4. **Стан**: Не можна додавати рядки до замовлення, якщо воно не в статусі `Draft`.
5. **Додаткове 3 (Переходи)**: Допустимі переходи статусу: `Draft -> Confirmed`, `Draft/Confirmed -> Cancelled`.

## Відповідь на Додаткове завдання 2:
Інваріант, що охоплює дві сутності (наприклад, обмеження кількості відкритих замовлень для клієнта), не перевіряється в межах однієї сутності. Доменна сутність не володіє глобальним контекстом або доступом до бази даних. Такі правила реалізуються у Доменних сервісах, які перевіряють стан через сховище перед викликом фабричного методу.

## Сервісний шар і сховища (lab05)
* **Інтерфейс сховища:** `IOrderStore` (`src/Core/Abstractions/IOrderStore.cs`)
* **Реалізації сховища:**
  * `InMemoryOrderStore` — зберігання у пам'яті (`Dictionary<string, Order>`) з початковими даними `SampleData.Orders()`
  * `FileOrderStore` — файлове JSON-сховище (`data/orders.json`) через `OrderDto`
  * `CachingOrderStore` — декоратор кешування поверх будь-якого `IOrderStore` (вмикається прапорцем `--cache`)
* **Сервіс:** `OrderService` (`src/Core/Services/OrderService.cs`)
* **Composition Root:** `StoreFactory.Create(args)` та `Program.cs` у `src/Cli`

Запуск:
* `dotnet run --project src/Cli` — режим у пам'яті (`InMemoryOrderStore`)
* `dotnet run --project src/Cli -- --file` — файловий режим (`FileOrderStore`)
* `dotnet run --project src/Cli -- --file --cache` — файловий режим із декоратором кешу (`CachingOrderStore`)

## Доменні події, делегати та лямбди (lab06)
* **Подія:** `OrderService.Changed` (`EventHandler<OrderChangedEventArgs>`), види змін у `OrderChangeKind` (`OrderCreated`, `LineAdded`, `OrderConfirmed`, `OrderCancelled`). Піднімається лише після успішної зміни стану.
* **Підписники в `Cli`:** локальний метод `OnOrderChanged` (консоль + `logs/app.log`) із демонстрацією відписки `-=` та лямбда-лічильник із замиканням `(_, _) => changes++`.
* **Делегати:** `OrderService.FindAll(Func<Order, bool>)` для фільтрації, `DomainCsvImporter.ParseLines(..., Action<string>? onSkipped)` для звіту про пропущені рядки.
* **Порівняння `INotificationSink` vs `event`:** `INotificationSink` (`ConsoleSink`, `FileSink` у `Cli`) передається через конструктор і краще підходить для одного обов'язкового каналу виводу, тоді як `event` дозволяє довільну кількість незалежних підписників із динамічною підпискою/відпискою без зміни конструктора сервісу.

## Звіти через LINQ to Objects (lab07)
* **Сервіс звітів:** `ReportService` (`src/Core/Reports/ReportService.cs`), DTO-рекорди `OrderReportLine`, `CustomerTopLine`, `StatusSummary`, `CustomerOrdersSummary` та власне розширення `LinqExtensions.TopBy`.
* **Відкладене виконання:** метод `QueryExpensiveDeferred` повертає `IEnumerable<Order>` через `Where`, тому на момент оголошення змінної `query` перебір колекції ще не відбувається. Кожен виклик `query.Count()` заново проходить актуальний список `source`: після додавання `ORD-TMP` результат збільшується на 1, а після `source.Clear()` падає до 0. Виклик `query.ToList()` матеріалізує результат у незалежний знімок `snapshot`, який більше не змінюється.
* **Порівняння синтаксису (`ByStatus` vs `ByStatusQuerySyntax`):** методний синтаксис краще читається зліва направо для лінійних ланцюжків (`Where` -> `OrderBy` -> `Take` -> `Select`), тоді як синтаксис запитів (`from ... group ... into ... let ...`) наочніший у групуваннях із проміжними змінними (`let total = ...`).
* **Підкоманди:** `dotnet run --project src/Cli -- <команда>`, де `<команда>`: `report-top`, `report-top-orders`, `report-expensive`, `report-groups`, `report-groups-query`, `report-sum`, `report-join`, `report-demo`, `report-bench`.

## Асинхронний імпорт, скасування, доменні винятки та тести (lab08)
* **Асинхронність і скасування:** `IOrderImporter` (`JsonOrderImporter`) виконує асинхронне читання через `FileStream(..., useAsync: true)`, `JsonSerializer.DeserializeAsync` та потоковий `DeserializeAsyncEnumerable` (`IAsyncEnumerable<Order>` з `[EnumeratorCancellation]`). `OrderService.ImportAsync` і `ImportStreamAsync` підтримують `CancellationToken` та `IProgress<int>`.
* **Винятки:** бізнес-правила кидають `DomainException`, перевірки параметрів — `ArgumentException`/`ArgumentOutOfRangeException`, скасування — `OperationCanceledException` (обробляється окремим `catch` із розрізненням `Ctrl+C` та таймауту через `CreateLinkedTokenSource`).
* **Запуск тестів і покриття:**
  * `dotnet test`
  * `dotnet test --collect:"XPlat Code Coverage"` (непокриті частини `Core` — допоміжний генератор `SampleData`, бенчмарк `BenchmarkMidToList` та старий CSV-імпортер, що прийнятно, оскільки критична бізнес-логіка, події, звіти й асинхронний імпорт покриті тестами).
* **Перевірка імпорту та скасування:**
  * `dotnet run --project src/Cli -- import`
  * `dotnet run --project src/Cli -- import-stream`
  * `dotnet run --project src/Cli -- import-timeout`
  * `dotnet run --project src/Cli -- import-bad`

  ## Шляхи, JSON, конфігурація та Secrets (lab09)
* **Профілі:** `appsettings.json` (базовий профіль `Production`, рівень логу `Information`) та `appsettings.Development.json` (профіль `Development`, рівень логу `Debug`). Профіль перемикається змінною `CROSSAPP_ENVIRONMENT`.
* **Порядок джерел конфігурації:** `appsettings.json` -> `appsettings.{Environment}.json` -> `user-secrets` -> змінні середовища (`CROSSAPP_`) -> аргументи командного рядка (`--Key=Value`); окремо `CROSSAPP_DATA_PATH` перекриває `Storage:DataPath`.
* **Атомарний JSON:** `FileOrderStore` серіалізує дані в `CamelCase` із `UnsafeRelaxedJsonEscaping` (читабельна кирилиця без `\uXXXX`) через тимчасовий файл `.tmp` + `File.Move(..., overwrite: true)`.

| Ключ конфігурації | Значення за замовчуванням | Змінна середовища (префікс `CROSSAPP_`) | Призначення |
| :--- | :--- | :--- | :--- |
| `EnvironmentName` | `Production` / `Development` | `CROSSAPP_EnvironmentName` | Активний профіль |
| `Logging:MinimumLevel` | `Information` / `Debug` | `CROSSAPP_Logging__MinimumLevel` | Мінімальний рівень логування |
| `Storage:DataPath` | `data` | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` | Каталог збереження даних |
| `Storage:FileName` | `orders.json` | `CROSSAPP_Storage__FileName` | Ім'я файлу даних |
| `Orders:Currency` | `UAH` | `CROSSAPP_Orders__Currency` | Валюта замовлень |
| `Integration:ApiKey` | *(у `user-secrets`)* | `CROSSAPP_Integration__ApiKey` | Навчальний секрет (поза Git) |

* **Приклади запуску зі змінними середовища:**
  * **Git Bash:** `CROSSAPP_DATA_PATH=/tmp/crossapp-data dotnet run --project src/Cli -- export`
  * **PowerShell:** `$env:CROSSAPP_DATA_PATH = "$env:TEMP\crossapp-data"; dotnet run --project src/Cli -- export`
  * **Ініціалізація локального секрету:** `dotnet user-secrets set "Integration:ApiKey" "<your-api-key>" --project src/Cli`

## Minimal API, валідація, OpenAPI / Scalar (lab10)
* **Запуск API (фіксований порт `5080`, профіль `Development`):**
```bash
dotnet run --project src/Api --urls http://localhost:5080
```
* **OpenAPI та Scalar UI (лише в `Development`):**
  * Документ OpenAPI: `http://localhost:5080/openapi/v1.json`
  * Інтерактивний UI: `http://localhost:5080/scalar/v1`
* **Основні маршрути:** `GET /health`, `GET /api/orders?page=1&pageSize=20&search=...`, `GET /api/orders/{id}`, `GET /api/orders/{id}/total`, `POST /api/orders`, `PUT /api/orders/{id}`, `POST /api/orders/{id}/confirm`, `DELETE /api/orders/{id}`.
* **Приклади `curl`:**
```bash
# Створення (201 Created + Location)
curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" \
  -d '{"customerId":"CUST-101","lines":[{"productId":"SKU-101","name":"Кабель UTP cat6","price":25.50,"quantity":20}]}'

# Пагінація і пошук (200 OK)
curl -i "http://localhost:5080/api/orders?page=1&pageSize=5&search=CUST-001"

# Помилка валідації (400 Bad Request + ValidationProblemDetails)
curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" \
  -d '{"customerId":"","lines":[]}'

# Неіснуючий id (404 Not Found)
curl -i http://localhost:5080/api/orders/ORD-MISSING
```
* **Інтеграційні тести:** `dotnet test` (запускає `Core.Tests` і `Api.Tests` із `WebApplicationFactory`).

## Зберігання даних (EF Core + SQLite, ЛР №11)

* **Рядок підключення:** `ConnectionStrings:AppDb` у `src/Api/appsettings.json` (за замовчуванням `Data Source=data/app.db`; відносний шлях розв'язується від `ContentRootPath` проєкту `src/Api`).
* **Таблиці БД:** `Orders` (`1`) → `OrderLines` (`N`, каскадне видалення `DeleteBehavior.Cascade`) та `__EFMigrationsHistory`.
* **Створення міграції:** `dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api`
* **Застосування міграцій:** `dotnet ef database update --project src/Infrastructure --startup-project src/Api`
* **Скидання БД:** зупинити `src/Api`, видалити `src/Api/data/app.db` (`-wal`/`-shm`) і виконати `dotnet ef database update --project src/Infrastructure --startup-project src/Api`.

## Blazor-клієнт до власного API (ЛР №12)

* **Режим Blazor:** `Blazor Web App` у режимі **Interactive Server** (`@rendermode InteractiveServer`). C#-код компонентів і типізований `OrdersApiClient` виконуються на сервері `src/Web`, а оновлення DOM і події користувача передаються в браузер через SignalR.
* **Незалежність шарів:** `src/Web` не посилається на `src/Infrastructure` і не містить рядка підключення до БД — уся робота з даними йде виключно через HTTP-контракт `src/Api`.
* **Конфігурація:**
  * `src/Web/appsettings.json` → `Api:BaseUrl` (`http://localhost:5080`)
  * `src/Api/appsettings.json` → `Cors:WebOrigin` (`http://localhost:5090`)
* **CORS:** налаштовано політику `"web"` у `src/Api` до реєстрації маршрутів (`app.UseCors("web")`). Для server-to-server запитів у режимі `InteractiveServer` браузерний CORS не блокує `HttpClient`, але політика потрібна, щоб той самий API без змін працював із Blazor WebAssembly або будь-яким іншим браузерним клієнтом із іншого origin.
* **Спільний проєкт `src/Contracts` (додаткове 3):** винесено DTO `Contracts.Orders` для `src/Api` і `src/Web`. *Плюси:* єдине джерело правди для JSON-контракту, перевірка типів на етапі компіляції, відсутність дублювання. *Мінуси:* сильніше зв'язування клієнта й сервера під час релізу (зміна DTO вимагає спільного оновлення) та обмеженість екосистемою .NET.
* **Запуск двох процесів:**
  * Термінал 1 (`Api`, порт `5080`): `dotnet run --project src/Api --urls http://localhost:5080`
  * Термінал 2 (`Web`, порт `5090`): `dotnet run --project src/Web --urls http://localhost:5090`
  * Відкрити у браузері: `http://localhost:5090/orders` (API Scalar UI: `http://localhost:5080/scalar/v1`)