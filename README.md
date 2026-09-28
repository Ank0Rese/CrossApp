# CrossApp
Наскрізний проєкт з крос-платформного програмування.
Предметна область: Замовлення. Сутності: Customer, Product, Order, OrderLine.
Призначення: оформлення замовлень і підрахунок сум.

## Запуск
dotnet build
dotnet run --project src/Cli

## Середовище
.NET SDK 10.0.401
Windows
RID: win-x64

## Додаткове завдання

### Self-contained publish
win-x64: 153 МБ
linux-x64: 157 МБ

### JSON
Запуск програми у форматі JSON:
dotnet run --project src/Cli -- --json