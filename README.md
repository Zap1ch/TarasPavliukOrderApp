# TarasPavliukOrderApp

Проєкт з дисципліни «Крос-платформне програмування».

## Архітектура

Залежності спрямовані всередину, до Core:
```
Core            нічого з наших проєктів не використовує (домен Order, IOrderStore, DomainException)
Contracts       нічого не використовує (DTO HTTP-контракту: запити і відповіді Api)
Infrastructure  -> Core                       (EF Core + SQLite: AppDbContext, міграції, EfOrderStore)
Api             -> Core, Infrastructure, Contracts (Minimal API, мапінг, ProblemDetails, DI)
Cli             -> Core                       (консоль; сховища в пам'яті та у файлі, БД не читає)
Web             -> Contracts; до Api лише через HTTP (Blazor)
Core.Tests      -> Core
Api.Tests       -> Api
```
Міграції: `dotnet ef migrations add <Назва> --project src/Infrastructure --startup-project src/Api`,
`dotnet ef database update --project src/Infrastructure --startup-project src/Api`.

## Лабораторна робота 1

### Предметна область

Предметна область: **Замовлення**.

Основні сутності:
- замовлення;
- покупець;
- товар;
- рядок замовлення.

### Збірка і запуск

```bash
dotnet build
dotnet run --project src/Cli
```

Запуск з JSON-виводом:

```bash
dotnet run --project src/Cli -- --json
```

### Середовище

- .NET SDK 10.0
- Windows x64
- RID: win-x64
- Visual Studio Code

### Self-contained публікація

```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained true
dotnet publish src/Cli -c Release -r linux-x64 --self-contained true
```

Розміри:

- win-x64 — 78 MB
- linux-x64 — 80 MB


## Лабораторна робота 2

### Перевірка solution

```bash
dotnet sln list
```

У solution знаходяться два проєкти:

- `src/Cli` — консольний застосунок;
- `src/Core` — бібліотека класів.

### ProjectReference

```bash
cat src/Cli/Cli.csproj
```

`Cli` використовує `Core` через:

```xml
<ProjectReference Include="..\Core\Core.csproj" />
```

### Program.cs

```bash
cat src/Cli/Program.cs
```

`Program.cs` отримує дані з `Core` та виводить їх у консоль.

### Запуск

Без вказаного TFM:

```bash
dotnet run --project src/Cli
```

Оскільки використовується multi-targeting, для запуску можна явно вказати TFM:

```bash
dotnet run --project src/Cli -f net10.0
```

### JSON-вивід

```bash
dotnet run --project src/Cli -f net10.0 -- --json
```

### Запуск з каталогу publish

```bash
cd src/Cli/bin/Release/net10.0/win-x64/publish
./Cli.exe
```

---

### Публікація та порівняння

#### win-x64 self-contained

```bash
dotnet publish src/Cli -c Release -r win-x64 -f net10.0 --self-contained true
du -sh src/Cli/bin/Release/net10.0/win-x64/publish
find src/Cli/bin/Release/net10.0/win-x64/publish -type f | wc -l
```

#### win-x64 framework-dependent

```bash
dotnet publish src/Cli -c Release -r win-x64 -f net10.0 --self-contained false
du -sh src/Cli/bin/Release/net10.0/win-x64/publish
find src/Cli/bin/Release/net10.0/win-x64/publish -type f | wc -l
```

#### linux-x64 self-contained

```bash
dotnet publish src/Cli -c Release -r linux-x64 -f net10.0 --self-contained true
du -sh src/Cli/bin/Release/net10.0/linux-x64/publish
find src/Cli/bin/Release/net10.0/linux-x64/publish -type f | wc -l
```

| RID | Режим | Розмір publish | Кількість файлів | Потрібен runtime |
|---|---|---:|---:|---|
| win-x64 | self-contained | 78 MB | 194 | ні |
| win-x64 | framework-dependent | 229 KB | 7 | так (.NET 10) |
| linux-x64 | self-contained | 80 MB | 194 | ні |

Self-contained містить .NET Runtime, тому має більший розмір і не потребує окремо встановленого Runtime.

Framework-dependent не містить .NET Runtime, тому має значно менший розмір, але потребує встановленого .NET 10.

---

### Додаткові завдання

#### PublishSingleFile

```bash
dotnet publish src/Cli -c Release -r win-x64 -f net10.0 --self-contained true -p:PublishSingleFile=true -o src/Cli/bin/Release/net10.0/win-x64/publish-single
du -sh src/Cli/bin/Release/net10.0/win-x64/publish-single
find src/Cli/bin/Release/net10.0/win-x64/publish-single -type f | wc -l
ls src/Cli/bin/Release/net10.0/win-x64/publish-single
```

#### PublishTrimmed

```bash
dotnet publish src/Cli -c Release -r win-x64 -f net10.0 --self-contained true -p:PublishTrimmed=true -o src/Cli/bin/Release/net10.0/win-x64/publish-trimmed
du -sh src/Cli/bin/Release/net10.0/win-x64/publish-trimmed
find src/Cli/bin/Release/net10.0/win-x64/publish-trimmed -type f | wc -l
ls src/Cli/bin/Release/net10.0/win-x64/publish-trimmed
```

| Варіант | Розмір | Кількість файлів |
|---|---:|---:|
| PublishSingleFile | 71 MB | 3 |
| PublishTrimmed | 20 MB | 35 |

`PublishSingleFile` зменшує кількість окремих файлів, об'єднуючи основні компоненти застосунку в один виконуваний файл.

`PublishTrimmed` видаляє невикористаний код і зменшує загальний розмір збірки. При trimmed-публікації було отримано 2 попередження `IL2026`, пов'язані з використанням JSON-серіалізації при trimming.

---

### Multi-targeting

У `Core.csproj` і `Cli.csproj` використовуються:

```xml
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>
```
Перевірка двох TFM:

```bash
dotnet run --project src/Cli -f net8.0
dotnet run --project src/Cli -f net10.0
```

Для умовної компіляції використовується:

```csharp
#if NET10_0_OR_GREATER
    public const string BuildNote = "збірка під net10.0";
#else
    public const string BuildNote = "збірка під net8.0";
#endif
```




## Лабораторна робота №3

### Основний запуск

```bash
dotnet run --project src/Cli -f net10.0
```

Імпорт даних із `data/sample.csv`. Програма виводить завантажені товари, помилкові рядки та статистику імпорту.

### Основний запуск з JSON-виводом

```bash
dotnet run --project src/Cli -f net10.0 -- --json
```

Імпорт даних із `data/sample.csv` з виведенням результату у форматі JSON.

### Запуск із вказаним CSV-файлом

```bash
dotnet run --project src/Cli -f net10.0 -- data/sample.csv
```

Шлях до CSV-файлу передається через аргумент командного рядка.

### Додаткове завдання 1 — імпорт JSON

```bash
dotnet run --project src/Cli -f net10.0 -- data/sample.json
```

Імпорт товарів із `data/sample.json`. Імпортер автоматично вибирається за розширенням файлу.

```bash
dotnet run --project src/Cli -f net10.0 -- data/sample.json --json
```

Імпорт із `data/sample.json` та виведення результату у форматі JSON.

### Додаткове завдання 2 — різнорідні записи

```bash
dotnet run --project src/Cli -f net10.0 -- --mixed
```

Імпорт із `data/sample-mixed.csv`, де записи з префіксом `P` є товарами, а записи з префіксом `W` — складами.

```bash
dotnet run --project src/Cli -f net10.0 -- --mixed --json
```

Імпорт різнорідних записів із виведенням результату у форматі JSON.

### Додаткове завдання 3 — статистика імпорту

Після звичайного та змішаного імпорту програма виводить статистику:

```text
Статистика: усього 13, прийнято 10, пропущено 3, помилок 23.1%
```



## Лабораторна робота №4

### Доменна модель та інваріанти

Доменні сутності **Order** і **OrderLine** розташовані в `src/Core/Domain`. Замовлення містить колекцію рядків.

- Конструктори приватні, об'єкти створюються лише через фабричні методи `Order.Create` і `OrderLine.Create`.
- Стан замовлення змінюється лише через методи `AddLine`, `Confirm` і `Cancel`.
- Колекція рядків назовні доступна лише для читання (`IReadOnlyList` через `AsReadOnly()`), а `Status` має приватний сеттер.
- Усі перевірки виконуються до створення об'єкта або зміни стану, тому стан не псується при помилці.

### Зв'язок сутностей

`Order` (1) → (0..*) `OrderLine`. Рядок не існує окремо від замовлення: додати його можна лише через `Order.AddLine`, який сам викликає `OrderLine.Create`.

### Інваріанти

| Правило | Виняток | Метод |
|---|---|---|
| Номер замовлення не порожній | ArgumentException | Order.Create |
| Ідентифікатор покупця не порожній | ArgumentException | Order.Create |
| ID і назва товару в рядку не порожні | ArgumentException | OrderLine.Create |
| Ціна ≥ 0 | ArgumentOutOfRangeException | OrderLine.Create |
| Кількість > 0 | ArgumentOutOfRangeException | OrderLine.Create |
| Рядки додаються лише до чернетки (Draft) | InvalidOperationException | Order.AddLine |
| Не підтверджувати порожнє замовлення | InvalidOperationException | Order.Confirm |
| Лише допустимі переходи статусу (повторне підтвердження заборонене) | InvalidOperationException | Order.Confirm, Order.Cancel |
| Статус у DTO має бути відомим | ArgumentException | Order.FromDto |
| Не більше 5 непідтверджених замовлень у покупця | InvalidOperationException | OrderService.CreateOrder |

Перелік інваріантів списком:

- Номер замовлення не може бути порожнім (`Order.Create`, `ArgumentException`).
- Ідентифікатор покупця не може бути порожнім (`Order.Create`, `ArgumentException`).
- ID товару в рядку не може бути порожнім (`OrderLine.Create`, `ArgumentException`).
- Назва товару в рядку не може бути порожньою (`OrderLine.Create`, `ArgumentException`).
- Ціна не може бути від'ємною (`OrderLine.Create`, `ArgumentOutOfRangeException`).
- Кількість у рядку має бути більшою за нуль (`OrderLine.Create`, `ArgumentOutOfRangeException`).
- Рядки можна додавати лише до чернетки, тобто не до підтвердженого чи скасованого замовлення (`Order.AddLine`, `InvalidOperationException`).
- Порожнє замовлення не можна підтвердити (`Order.Confirm`, `InvalidOperationException`).
- Замовлення не можна підтвердити повторно, а скасоване не можна змінити (`Order.Confirm`, `Order.Cancel`, `InvalidOperationException`).
- Статус у DTO має бути одним із `Draft`, `Confirmed`, `Cancelled` (`Order.FromDto`, `ArgumentException`).
- Покупець може мати не більше 5 непідтверджених замовлень (`OrderService.CreateOrder`, `InvalidOperationException`).

Останні три правила з'явилися в додаткових завданнях 2 і 3.

### DTO і сутності

`OrderDto` та `OrderLineDto` (`src/Core/Dto`) — позиційні record, як `ProductDto` з лаби 3. Вони лише переносять дані й не гарантують їх коректності. Сутність захищає правила, тому створити некоректний об'єкт неможливо. Records лаби 3 залишились без змін.

`Order.ToDto` перетворює сутність у DTO. `Order.FromDto` відновлює замовлення тільки через `Create`, `AddLine`, `Confirm` і `Cancel` (статус відновлюється в кінці), а не через приватний конструктор, тому пошкоджені дані відхиляються тими самими інваріантами.

### Запуск

```bash
dotnet run --project src/Cli -f net10.0 -- --domain
```

Сценарій 1: створення замовлення, два рядки, підтвердження.

Сценарій 2: 10 порушень, кожен інваріант спрацьовує хоча б раз. Кожне порушення перехоплюється в try/catch, виводиться тип винятку і `ex.Message` (без stack trace). Наприкінці виводиться стан після відмов, який не змінився.

Сценарій 3: `order.ToDto()` серіалізується в JSON (як у режимі `--json` лаби 3), потім JSON → `OrderDto` → `Order.FromDto` відновлює таке саме замовлення. Той самий JSON із кількістю 0 у рядку відхиляється тим самим інваріантом, що й `AddLine`.

Далі у виводі йдуть розділи трьох додаткових завдань (пункти 12–16).

### Самоперевірка

- `order.Status = ...;` і `order.IsConfirmed = true;` поза класом не компілюються (приватний сеттер / лише обчислення).
- `order.Id = "...";` не компілюється (властивість лише для читання).
- `new Order(...)` і `new OrderLine(...)` поза класом не компілюються (приватні конструктори).
- `order.Lines.Add(...)` не компілюється (`IReadOnlyList` не має `Add`).
- У `src/Core/Domain` немає викликів `Console.` і `File.`, а Core не посилається на Cli.

### Додаткове завдання 1 — ImportResult → сутності

`OrderLineImport.ToEntities` (`src/Core/Domain/OrderLineImport.cs`) бере `ImportResult<OrderLineDto>` (формат лаби 3) і пробує перетворити кожен DTO на `OrderLine` через `OrderLine.Create`. Рядки, що пройшли перевірки, потрапляють у список сутностей, а ті, що порушують інваріанти, у список помилок з номером запису. Помилки читання файлу зберігаються. Результат — `ImportResult<OrderLine>`, тобто та сама ідея «дані + помилки». Domain лише збирає тексти помилок, виводить їх Cli.

У демо з 4 записів прийнято 2, відхилено 2 (від'ємна ціна, нульова кількість).

### Додаткове завдання 2 — правило на дві сутності

Правило: покупець може мати не більше 5 непідтверджених замовлень (чернеток). Його перевіряє `OrderService.CreateOrder` (`src/Core/Services/OrderService.cs`): спочатку `Order.Create` перевіряє аргументи, потім рахуються чернетки цього покупця, і якщо їх уже 5, виникає `InvalidOperationException`.

Чому в сервісі, а не в `Order`: одне замовлення знає лише свої рядки і свій стан, а для перевірки потрібні всі замовлення покупця. Якби правило було в сутності, вона мала б зберігати чужі замовлення й залежати від того, де вони зберігаються. Сервіс отримує список ззовні (на тижні 5 його дасть сховище), а сутності відповідають лише за власні інваріанти.

У демо: 5 чернеток створено, шосте відхилено (пункт 12), після підтвердження одного замовлення нове створюється, інших покупців правило не зачіпає.

### Додаткове завдання 3 — статус замовлення

`bool IsConfirmed` замінено на `enum OrderStatus { Draft, Confirmed, Cancelled }` (`src/Core/Domain/OrderStatus.cs`). `Status` має приватний сеттер і змінюється лише методами `Confirm()` і `Cancel()`. `IsConfirmed` залишено як обчислювану властивість (`Status == Confirmed`).

Допустимі переходи описані через switch expression у `Order.CanTransition`:

| Звідки | Куди | Дозволено |
|---|---|---|
| Draft | Confirmed | так (якщо є хоча б один рядок) |
| Draft | Cancelled | так |
| Confirmed | Cancelled | так |
| Confirmed | Draft | ні |
| Cancelled | будь-який | ні (кінцевий стан) |
| будь-який | той самий | ні |

`OrderDto` зберігає статус рядком. `Order.FromDto` розбирає його через switch expression: невідомий статус дає `ArgumentException`, а потрібний стан відновлюється викликами `Confirm()` / `Cancel()`. `OrderService` рахує лише чернетки, тому скасовані замовлення не займають ліміт.

У демо: таблиця переходів, скасування чернетки й підтвердженого замовлення, 4 заборонені дії (пункти 13–16) і відновлення скасованого замовлення через `ToDto` → `FromDto`.







## Лабораторна робота 5

### Сервісний шар: інтерфейс, два сховища, ручний DI

- Інтерфейс сховища: `IOrderStore` (`src/Core/Abstractions/IOrderStore.cs`) — методи `List`, `GetById`, `Add`, `Update`, `Remove`.
- Реалізації:
  - `InMemoryOrderStore` (`src/Core/Storage/InMemoryOrderStore.cs`) — `Dictionary` у пам'яті, початкові дані з `SampleData`, після виходу дані зникають;
  - `FileOrderStore` (`src/Core/Storage/FileOrderStore.cs`) — JSON-файл `data/orders.json` у папці запуску програми (`src/Cli/bin/Debug/net10.0/data/orders.json`), кеш у пам'яті, читання при першому зверненні, запис після кожної зміни. На диск пишуться `OrderDto` через `ToDto` / `FromDto`.
- Сервіс: `OrderService` (`src/Core/Services/OrderService.cs`) — отримує `IOrderStore` через конструктор; операції `CreateOrder`, `AddLine`, `Confirm`, `All`, `Find`, `Search`; правило «не більше 5 чернеток у покупця».
- Тестові дані: `SampleData.Orders()` — 16 замовлень.

Схема залежностей:

```
Cli (Program.cs) → OrderService → IOrderStore → InMemoryOrderStore | FileOrderStore
```

### Composition root

Основне завдання — вибір сховища тернарним оператором у `Program.cs`:

```csharp
bool useFile = args.Contains("--file");
string dataPath = Path.Combine(AppContext.BaseDirectory, "data", "orders.json");

IOrderStore store = useFile
    ? new FileOrderStore(dataPath)
    : new InMemoryOrderStore(SampleData.Orders());

var service = new OrderService(store);
```

Після додаткового завдання 3 цей вибір винесено у фабрику `StoreFactory` (теж у Cli), а в `Program.cs` залишився один рядок:

```csharp
IOrderStore store = StoreFactory.Create(args);
var service = new OrderService(store);
```

Конкретні класи сховищ створюються лише в Cli (`Program.cs` / `StoreFactory.cs`), Core про них у сервісі нічого не знає. `Microsoft.Extensions.DependencyInjection` не підключено.

### Запуск

```bash
dotnet run --project src/Cli -f net10.0 -- --store   # сховище в пам'яті
dotnet run --project src/Cli -f net10.0 -- --file    # файлове сховище
```

Сценарій: створення замовлення, додавання двох рядків, підтвердження, список усіх замовлень, пошук за id, сценарій відмови (дубль id і неіснуюче замовлення) з повідомленням у `try/catch`.

- `--store`: щоразу 17 замовлень (16 тестових + 1 нове), після виходу нове замовлення зникає;
- `--file`: кожен запуск додає до файлу одне замовлення, дані зберігаються між запусками.

### Самоперевірка

- пошук `FileOrderStore` у `src/Core` — лише у файлі реалізації; `Console.` у Core — нічого;
- два запуски з `--file` дають накопичення, а не обнулення файлу;
- з закоментованим `FileOrderStore` проєкт Core компілюється;
- параметр конструктора `OrderService` — інтерфейс `IOrderStore`.

### Додаткові завдання

**1. Декоратор `CachingOrderStore`** (`src/Core/Storage/CachingOrderStore.cs`) — реалізує `IOrderStore` і приймає інший `IOrderStore` у конструкторі. Кешує результат `List()`, після `Add` / `Update` / `Remove` кеш скидається. Працює з обома сховищами; `OrderService` не змінювався.

```bash
dotnet run --project src/Cli -f net10.0 -- --store --cache
```

У кінці виводиться статистика: `Кеш: відповідей з кешу 1, звернень до сховища 2`.

**2. Пошук `OrderService.Search(Func<Order, bool> filter)`** — повертає замовлення, для яких виконується передана умова. У демо три пошуки: чернетки, замовлення покупця C-100, сума понад 10000.

```bash
dotnet run --project src/Cli -f net10.0 -- --store --search
```

**3. Фабрика `StoreFactory.Create(args)`** (`src/Cli/StoreFactory.cs`) — вибір сховища винесено з `Program.cs` у фабрику в Cli: з `--file` повертає `FileOrderStore`, інакше `InMemoryOrderStore`.




## Лабораторна робота 6

### Доменні події, делегати Action/Func, лямбди

`OrderService` повідомляє про зміни замовлень через подію `Changed`. Core лише піднімає подію, а що з нею робити (консоль, файл), вирішують підписники в Cli.

**Нові / змінені файли:**
- `src/Core/Events/OrderChangeKind.cs` — вид зміни: `OrderCreated`, `LineAdded`, `OrderConfirmed`;
- `src/Core/Events/OrderChangedEventArgs.cs` — дані події: `OrderId`, `Kind`, `LinesCount`, `Total`, `At`;
- `src/Core/Services/OrderService.cs` — `event EventHandler<OrderChangedEventArgs>? Changed` і метод `OnChanged`;
- `src/Cli/EventsDemo.cs` — підписники, відписка, сценарій;
- `src/Cli/Program.cs` — режими `--events`, `--sinks`, `--report`.

**Правила:**
- подія піднімається через `Changed?.Invoke(...)` в кінці `CreateOrder`, `AddLine`, `Confirm` — лише після успішної зміни; якщо інваріант кинув виняток, події немає;
- у Core немає `Console` і запису в лог-файл.

**Підписники (Cli):**
1. локальний метод `OnOrderChanged` — рядок у консоль і в `logs/app.log` (шлях через `Path.Combine(AppContext.BaseDirectory, "logs", "app.log")`, каталог створюється кодом);
2. лямбда `(_, _) => changes++` — лічильник подій (замикання).

Після `service.Changed -= OnOrderChanged;` операції виконуються, але рядків у консолі й лозі немає, а лічильник рахує далі.

### Запуск

```bash
dotnet run --project src/Cli -f net10.0 -- --events
```
Сховище в пам'яті. Створення замовлення, 2 рядки, підтвердження → 4 рядки подій у консолі й `app.log`; сценарій відмови (від'ємна кількість, `O-999`) — помилка є, події немає; відписка `-=` → нове замовлення без рядка в лозі; пошук через `Func`: `Search(o => o.Total < 1000m)`.

```bash
dotnet run --project src/Cli -f net10.0 -- --events --file
```
Те саме з файловим сховищем.

Лог: `src/Cli/bin/Debug/net10.0/logs/app.log`
```
23:57:22 OrderCreated   89f0e233 рядків: 0 → сума 0,00
23:57:22 LineAdded      89f0e233 рядків: 1 → сума 500,00
23:57:22 LineAdded      89f0e233 рядків: 2 → сума 5500,00
23:57:22 OrderConfirmed 89f0e233 рядків: 2 → сума 5500,00
```

### Додаткові завдання

```bash
dotnet run --project src/Cli -f net10.0 -- --sinks
```
Сповіщення через інтерфейс `INotificationSink` (Core) з реалізаціями `ConsoleSink` і `FileSink` (Cli, `logs/sinks.log`), які передаються в `OrderService` через конструктор. На відміну від події, одержувачі видно в конструкторі, але змінити їх після створення сервісу не можна.

```bash
dotnet run --project src/Cli -f net10.0 -- --report
```
`ProductCsvImporter.Load(path, Action<string>? onSkipped)`: кожен пропущений рядок `data/sample.csv` одразу виводиться як `[пропущено] ...`. Без `--report` імпорт працює як у лабі 3.





## Лабораторна робота 7

### Звіти через LINQ: фільтри, проєкції, групування, топ-N, агрегати

Усі запити лежать у Core, у статичному класі `ReportService` (`src/Core/Reports/ReportService.cs`). Кожен звіт приймає `IEnumerable<Order>`, а не сховище, і повертає готовий результат (`IReadOnlyList` DTO або кортеж), а не сутності `Order`. Cli (`src/Cli/ReportsDemo.cs`) лише вибирає звіт за командою і друкує результат; у `Program.cs` немає жодного `Where` чи `GroupBy`.

**Нові / змінені файли:**
- `src/Core/Reports/OrderReportLine.cs` — DTO рядка про замовлення: `OrderId`, `CustomerId`, `Status`, `LinesCount`, `Total`;
- `src/Core/Reports/GroupSummary.cs` — DTO групи: `Key`, `Count`, `TotalSum`;
- `src/Core/Reports/ReportService.cs` — усі звіти;
- `src/Core/SampleData.cs` — розширено до 20 замовлень;
- `src/Cli/ReportsDemo.cs` — команди звітів і вивід;
- `src/Cli/Program.cs` — режим для команд, що починаються з `report-`.

**Звіти основного завдання:**
- `ExpensiveOrders` — замовлення дорожчі за N: `Where`, `OrderByDescending`, `ThenBy`, `Select`;
- `TopCustomers` — топ-5 клієнтів за сумою: `GroupBy`, `Select`, `OrderByDescending`, `ThenBy`, `Take`;
- `ByStatus` — кількість і сума замовлень за статусом: `GroupBy`, `Select`, `OrderByDescending`, `ThenBy`;
- `Totals` — кількість, загальна сума, середній чек, максимальне замовлення: `Count`, `Sum`, `Average`, `Max`; для порожнього джерела повертає нулі.

У топ-N після основного ключа стоїть `ThenBy` за кодом, тому порядок однаковий за кожного запуску.

### Запуск

```bash
dotnet run --project src/Cli -f net10.0 -- report-top          # топ-5 клієнтів за сумою
dotnet run --project src/Cli -f net10.0 -- report-expensive    # замовлення дорожчі за 10000
dotnet run --project src/Cli -f net10.0 -- report-groups       # групування за статусом
dotnet run --project src/Cli -f net10.0 -- report-sum          # підсумки
dotnet run --project src/Cli -f net10.0 -- report-deferred     # демо відкладеного виконання
```

Додатково: `--file` бере дані з файлового сховища, `--empty` передає звітам порожній список (перевірка, що нічого не падає).

```
Топ-5 клієнтів за сумою замовлень:
  C-101      замовлень:   3   сума:   34650,00
  C-105      замовлень:   2   сума:   30100,00
  C-108      замовлень:   1   сума:   28900,00
  C-104      замовлень:   2   сума:   13500,00
  C-100      замовлень:   3   сума:   10100,00
Замовлень: 20, загальна сума: 147500,00, середній чек: 7375,00, максимальне: 28900,00
```

### Відкладене виконання

Запит `source.Where(o => o.Total > 10000m)` у моєму коді в момент оголошення не виконується: програма лише запам'ятовує умову. Виконується він під час кожного виклику `Count()` або `ToList()`, і щоразу заново перебирає джерело. Тому перший `Count()` дав 4, а після додавання в джерело ще одного замовлення на 28000 той самий запит дав 5. Після `ToList()` результат зафіксовано в окремому списку: коли джерело очистили, запит дав 0, а знімок і далі містить 5 замовлень.

### Додаткові завдання

```bash
dotnet run --project src/Cli -f net10.0 -- report-customers      # 1. GroupJoin клієнтів із замовленнями
dotnet run --project src/Cli -f net10.0 -- report-top-orders     # 2. топ-5 замовлень через TopBy
dotnet run --project src/Cli -f net10.0 -- report-top-named      # 2. топ-5 клієнтів з іменами через TopBy
dotnet run --project src/Cli -f net10.0 -- report-groups-query   # 3. групування в синтаксисі запитів
dotnet run --project src/Cli -f net10.0 -c Release -- report-bench   # 4. Stopwatch на 100 000 замовлень
```

1. **GroupJoin.** `CustomersWithOrders` з'єднує клієнтів (`SampleData.Customers()`, `CustomerDto`) із замовленнями за кодом клієнта і будує DTO `CustomerReport`. На відміну від `Join`, клієнт без замовлень (C-109) теж потрапляє у звіт із нулями.
2. **Метод-розширення.** `TopBy<T>(this IEnumerable<T>, Func<T, decimal>, Func<T, string>, int)` у `EnumerableExtensions.cs` — топ-N з другим ключем; використано у звітах `TopOrders` і `TopNamedCustomers`.
3. **Синтаксис запитів.** `ByStatusQuery` записано через `from ... group ... by ... into ... orderby ... select` і дає той самий результат, що `ByStatus`. Синтаксис запитів читається як речення і наочніший для групування; методний синтаксис коротший для простих ланцюжків і дозволяє вільно використовувати `Take`, `ToList` чи `TopBy`, тому в основних звітах залишено його.
4. **Stopwatch.** На 100 000 згенерованих замовлень (`OrderGenerator`) варіант без `ToList` у середині ланцюжка виконувався в середньому за ~19 мс, а з `ToList` у середині (усі замовлення спершу перетворюються на DTO) — за 31–49 мс. Фільтр варто ставити якомога раніше, а `ToList` — у кінці.




## Лабораторна робота 8 — async/await, скасування, доменні винятки, unit-тести

### Що додано
- `src/Core/DomainException.cs` — виняток для порушень бізнес-правил: рядок у не-чернетку, підтвердження порожнього, повторне підтвердження, шоста чернетка в покупця. Погані аргументи (порожня назва, кількість 0, від'ємна ціна) лишаються `ArgumentException`.
- `IOrderImporter` / `JsonOrderImporter` — асинхронне читання замовлень з JSON (`FileStream` з `useAsync: true`, `DeserializeAsync`), токен перевіряється на початку і на кожному записі. Поганий запис → `DomainException` з номером запису, початкова помилка зберігається в `InnerException`.
- `OrderService.ImportAsync(importer, path, ct)` — додає імпортовані замовлення в сховище, піднімає `Changed` на кожне додане. Імпорт ідемпотентний: замовлення з наявним `Id` пропускається.
- `src/Cli/ImportDemo.cs` — запуск імпорту з Ctrl+C і тайм-аутом; скасування, тайм-аут, погані дані, відсутній файл і пошкоджений JSON обробляються окремими `catch`.
- `tests/Core.Tests` — xUnit-тести, посилаються лише на Core.

### Тести
```bash
dotnet test
dotnet test --logger "console;verbosity=normal"   # з назвою кожного тесту
dotnet test --collect:"XPlat Code Coverage"       # з покриттям (TestResults/*/coverage.cobertura.xml)
```
20 тестів: правила замовлення та сума (`OrderServiceTests`), звіти (`ReportServiceTests`), імпорт і скасування (`ImportTests`), тайм-аут (`TimeoutTests`), прогрес (`ProgressTests`). Сховище — `InMemoryOrderStore`, диск не використовується, крім тимчасових файлів, які видаляються у `finally`.

### Імпорт
```bash
dotnet run --project src/Cli -- --import                               # data/import-orders.json → +3 замовлення
dotnet run --project src/Cli -- --import --file                        # у файлове сховище; повторний запуск додасть 0
dotnet run --project src/Cli -- --import data/import-bad.json          # Дані відхилено: Запис 2: ...
dotnet run --project src/Cli -- --import data/import-broken.json       # пошкоджений JSON
dotnet run --project src/Cli -- --import data/nope.json                # файл не знайдено
```

### Перевірка скасування
```bash
dotnet run --project src/Cli -- --gen-big                                    # data/import-big.json, 200 000 замовлень (~73 МБ, не в git)
dotnet run --project src/Cli -- --import data/import-big.json --timeout 300  # Імпорт скасовано: тайм-аут
```
Ctrl+C: запустити імпорт великого файлу без `--timeout` (або з `--progress`) і натиснути Ctrl+C — «Імпорт скасовано користувачем.», а не стектрейс. Запускати в PowerShell: Git Bash часто не передає Ctrl+C у .NET-програму.

Коди виходу: `0` — успіх, `1` — помилка даних чи файлу, `2` — скасовано.

### Додаткові завдання
1. **Потоковий імпорт** (`--stream`): `StreamAsync` повертає `IAsyncEnumerable<Order>` через `DeserializeAsyncEnumerable`, токен з `[EnumeratorCancellation]`; сервіс перебирає через `await foreach`. Замовлення додаються одразу, без читання всього файлу в пам'ять, але імпорт не атомарний (з `import-bad.json` встигає додатися перший запис).
2. **Зв'язані токени**: `Timeouts.RunAsync` поєднує токен користувача і тайм-аут через `CreateLinkedTokenSource`; якщо спрацював тайм-аут — `TimeoutException`, якщо Ctrl+C — `OperationCanceledException`. Тест доводить, що спрацював саме тайм-аут.
3. **Прогрес** (`--progress`, вмикає потоковий режим): `IProgress<int>` отримує відсоток прочитаних байтів, `ConsoleProgress` у Cli малює смужку кожні 10%.
   ```bash
   dotnet run --project src/Cli -- --import data/import-big.json --progress
   dotnet run --project src/Cli -- --import data/import-big.json --progress --timeout 1000
   ```
4. **Покриття**: `dotnet test --collect:"XPlat Code Coverage"` — близько 32% рядків Core. Код лаби 8 (імпорт, тайм-аут, `DomainException`, сервіс) покритий на 70–100%; не покриті імпортери лаби 3, `FileOrderStore`/`CachingOrderStore` і демо-дані.




## Лабораторна робота 9 — шляхи, JSON, конфігурація, secrets

### Що додано
- `src/Core/Configuration/AppOptions.cs` — класи налаштувань (`Storage`, `Logging`, `Orders`), без залежностей від пакетів.
- `src/Cli/appsettings.json` + `appsettings.Development.json` / `appsettings.Production.json` — профілі; копіюються в `bin` (`CopyToOutputDirectory`).
- `src/Cli/AppConfig.cs` — збирає конфігурацію: `appsettings.json` → `appsettings.{Environment}.json` → user-secrets → змінні `CROSSAPP_*` → аргументи командного рядка (кожне наступне перекриває попереднє).
- `FileOrderStore` — шлях з конфігурації, JSON у `camelCase` з читабельною кирилицею, атомарний запис (`.tmp` + `File.Move`).
- Команди `config`, `export`, `import`; секрет `Integration:ApiKey` з user-secrets (друкується лише довжина).
- Шлях до даних рахується від `AppContext.BaseDirectory`, тому не залежить від папки запуску.

### Команди
```bash
dotnet run --project src/Cli -- config    # налаштування, шлях до файлу даних, наявність ApiKey
dotnet run --project src/Cli -- export    # уся колекція (20 замовлень) → файл даних
dotnet run --project src/Cli -- import    # читання колекції з файлу даних
```

### Профілі
| Профіль | Рівень логу | Каталог даних |
|---|---|---|
| Development (за замовчуванням) | Debug | `bin/.../data` |
| Production | Warning | `bin/.../prod-data` |

Профіль вибирається змінною `CROSSAPP_ENVIRONMENT` (без неї — `Development`).

### Ключі конфігурації
| Ключ | Значення за замовчуванням | Змінна середовища |
|---|---|---|
| `EnvironmentName` | `Development` | `CROSSAPP_EnvironmentName` |
| `Logging:MinimumLevel` | `Information` (Development: `Debug`, Production: `Warning`) | `CROSSAPP_Logging__MinimumLevel` |
| `Storage:DataPath` | `data` (Production: `prod-data`) | `CROSSAPP_Storage__DataPath` або просто `CROSSAPP_DATA_PATH` (має пріоритет) |
| `Storage:FileName` | `orders.json` | `CROSSAPP_Storage__FileName` |
| `Orders:Currency` | `UAH` | `CROSSAPP_Orders__Currency` |
| `Integration:ApiKey` | — (лише user-secrets або змінна) | `CROSSAPP_Integration__ApiKey` |

Двокрапка у вкладеному ключі в змінній середовища замінюється подвійним підкресленням: `Storage:DataPath` → `CROSSAPP_Storage__DataPath`. Відносний `DataPath` рахується від каталогу програми, абсолютний береться як є.

### Змінні середовища
PowerShell (змінна живе до закриття вікна):
```powershell
$env:CROSSAPP_DATA_PATH = "$env:USERPROFILE\crossapp-data"
$env:CROSSAPP_ENVIRONMENT = "Production"
dotnet run --project src/Cli -- export
Remove-Item Env:CROSSAPP_DATA_PATH, Env:CROSSAPP_ENVIRONMENT
```

bash / Git Bash (змінна діє лише на одну команду):
```bash
CROSSAPP_DATA_PATH=/tmp/crossapp-data dotnet run --project src/Cli -- export
CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli -- config
CROSSAPP_Integration__ApiKey=from-env dotnet run --project src/Cli -- config
```

### Секрет
```bash
dotnet user-secrets init --project src/Cli                                  # UserSecretsId у Cli.csproj (комітиться)
dotnet user-secrets set "Integration:ApiKey" "<ваш-ключ>" --project src/Cli
dotnet user-secrets list --project src/Cli
```
Значення зберігається поза репозиторієм: Windows — `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`, Linux/macOS — `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`. В `appsettings.json` секретів немає.



## Лабораторна робота 10 — Minimal API: CRUD над Core, валідація, OpenAPI (Scalar)

### Що додано
- `src/Api` — друга точка входу (ASP.NET Core Minimal API) поруч із Cli; використовує той самий Core.
- `Contracts/` — DTO: вихідний `OrderResponse` (id, customer, createdAt, status, lines, total), вхідний `SaveOrderRequest` (customer, lines) і `PagedResponse` (items, total) для списку.
- `Validation/` — правила перевірки `SaveOrderRequest` на FluentValidation і фільтр `ValidationFilter`, підключений до POST і PUT через `AddEndpointFilter`.
- `Endpoints/OrderEndpoints.cs` — маршрути `/api/orders`.
- Сховище `IOrderStore` зареєстроване в DI як Singleton (потокобезпечне, під `lock`); стартові дані — 20 замовлень.
- Помилки — у форматі ProblemDetails (RFC 9457) без stack trace; `DomainException` перетворює на 409 окремий обробник `Errors/DomainExceptionHandler.cs`.
- OpenAPI і Scalar — лише в Development.
- `Api.http` — готові запити для повного циклу CRUD, помилок і додаткових завдань.
- `tests/Api.Tests` — інтеграційні тести на `WebApplicationFactory`.

### Запуск
Порт зафіксовано в `src/Api/Properties/launchSettings.json` — **5080**.
```bash
dotnet run --project src/Api                                   # http://localhost:5080, Development
dotnet run --project src/Api --urls http://localhost:5080      # те саме, порт явно
```
- Scalar UI: http://localhost:5080/scalar/v1
- OpenAPI: http://localhost:5080/openapi/v1.json
- Перевірка: http://localhost:5080/health

### Маршрути
| Метод | Шлях | Тіло | Відповіді |
|---|---|---|---|
| GET | `/api/orders?page=1&pageSize=20&search=...` | — | 200 `{ items, total }` |
| GET | `/api/orders/{id}` | — | 200, 404 |
| GET | `/api/orders/{id}/total` | — | 200, 404 |
| POST | `/api/orders` | `SaveOrderRequest` | 201 + Location, 400 |
| PUT | `/api/orders/{id}` | `SaveOrderRequest` | 200, 400, 404, 409 (не чернетка) |
| POST | `/api/orders/{id}/confirm` | — | 200, 404, 409 (недопустимий перехід) |
| POST | `/api/orders/{id}/cancel` | — | 200, 404, 409 (недопустимий перехід) |
| DELETE | `/api/orders/{id}` | — | 204, 404 |

### Приклади curl (Git Bash)
```bash
curl -i http://localhost:5080/api/orders/O-001

curl -i http://localhost:5080/api/orders/O-001/total    # {"id":"O-001","total":2100,"linesCount":2}

curl "http://localhost:5080/api/orders?page=2&pageSize=5"   # O-006…O-010, "total":20
curl "http://localhost:5080/api/orders?search=C-100"        # O-001, O-002, O-013, "total":3

curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" \
  -d '{"customer":"C-500","lines":[{"productId":"P-1","productName":"Keyboard","price":1200,"quantity":1}]}'

curl -i -X PUT http://localhost:5080/api/orders/<id> -H "Content-Type: application/json" \
  -d '{"customer":"C-500","lines":[{"productId":"P-1","productName":"Keyboard","price":1200,"quantity":3}]}'

curl -i -X DELETE http://localhost:5080/api/orders/<id>

# 400 з переліком полів
curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" \
  -d '{"customer":"","lines":[]}'

# 409: повторне підтвердження (DomainException)
curl -i -X POST http://localhost:5080/api/orders/O-001/confirm
```
`<id>` — номер з відповіді POST (заголовок `Location`).

Усі запити разом (повний цикл CRUD, помилки, пагінація, confirm/cancel) — у файлі `src/Api/Api.http` (VS Code + розширення REST Client, кнопка «Send Request»; запити надсилати зверху вниз).

Примітки:
- без `-H "Content-Type: application/json"` сервер відповідає 415;
- у Git Bash на Windows кирилицю в `-d` краще не писати (передається не в UTF-8 → 400); для кирилиці — тіло у файлі (`--data-binary @order.json`) або `Api.http`;
- у Windows PowerShell замість `curl` пишіть `curl.exe`.

### Тести
```bash
dotnet test                   # усі тести: Core.Tests (20) + Api.Tests (2)
dotnet test tests/Api.Tests   # лише інтеграційні
```
Сервер для тестів запускати не треба: `WebApplicationFactory<Program>` піднімає API в пам'яті. Перед `dotnet test` зупиніть запущений `dotnet run --project src/Api`, інакше Windows не дасть перезібрати `Api.dll`.

### Додаткові завдання
1. **Пагінація і пошук** — `GET /api/orders?page=&pageSize=&search=` повертає `{ items, total }`. Пошук без урахування регістру за номером, покупцем або назвою товару; сортування за номером; `page < 1` → 1, `pageSize` обмежується 1–100.
2. **DomainException → 409** — `DomainExceptionHandler` (`IExceptionHandler`, реєстрація `AddExceptionHandler`) ловить лише `DomainException` і повертає 409 ProblemDetails з текстом винятку в `detail`; інші винятки, як і раніше, дають 500. Демонстрація — `POST /api/orders/{id}/confirm` і `/cancel`.
3. **FluentValidation** — правила з колишнього `TryValidate` перенесено в `SaveOrderRequestValidator`; `ValidationFilter<T>` викликає валідатор до обробника через `AddEndpointFilter` і при помилках повертає 400 ValidationProblem. Ключі й тексти помилок не змінилися.
4. **Інтеграційні тести** — `tests/Api.Tests` (`Microsoft.AspNetCore.Mvc.Testing` версії `10.*`, бо 11.x лише для net11.0): POST → 201 + `Location`, GET за `Location` → 200; некоректний POST → 400.

## Лабораторна робота 11 — EF Core + SQLite: міграції, зв'язок 1:N, заміна файлового сховища

### Що додано
- `src/Infrastructure` — новий проєкт з EF Core і SQLite:
  - `Persistence/OrderRow.cs`, `Persistence/OrderLineRow.cs` — моделі таблиць, зв'язок 1:N;
  - `Persistence/AppDbContext.cs` — контекст і Fluent API (ключі, довжини, зовнішній ключ, каскад, унікальний індекс);
  - `EfOrderStore.cs` — реалізація `IOrderStore` (читання `AsNoTracking`, запис `SaveChanges`, `OrderRow` → `Order` через `Order.Create` і `AddLine`);
  - `Migrations/` — міграція `InitialCreate` і знімок моделі.
- Api реєструє `AppDbContext` і `EfOrderStore` як Scoped. Маршрути, DTO і формат JSON лаби 10 не змінилися.
- Залежності: Core — без EF Core; Infrastructure → Core; Api → Core, Infrastructure; Cli → Core.

### База даних
- Файл `src/Api/data/app.db` — шлях рахується від папки Api (`ContentRootPath`), а не від папки запуску.
- Таблиці:
  - `Orders` — номер (рядковий ключ, без урахування регістру), покупець, статус, дата створення;
  - `OrderLines` — рядки замовлення, зовнішній ключ `OrderId` з `ON DELETE CASCADE`, унікальний індекс `OrderId` + `ProductId`;
  - `__EFMigrationsHistory` — застосовані міграції.
- Сума замовлення в базі не зберігається, вона рахується з рядків.
- `*.db`, `*.db-shm`, `*.db-wal` — у `.gitignore`. База відтворюється з міграцій.
- На відміну від лаби 10, стартових 20 замовлень немає: база починається порожньою, тож приклади з `O-001` працюють лише після створення замовлень через POST.

### Рядок підключення
Ключ `ConnectionStrings:AppDb` у `src/Api/appsettings.json`:
```json
"ConnectionStrings": { "AppDb": "Data Source=data/app.db" }
```
Перевизначення змінною середовища (Git Bash):
```bash
ConnectionStrings__AppDb="Data Source=data/other.db" dotnet run --project src/Api
```
При запуску Api пише в журнал повний шлях до бази: `SQLite database file: ...`.

### Міграції
```bash
dotnet tool install --global dotnet-ef --version "10.*"    # один раз на комп'ютер
dotnet ef migrations add <Назва> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
sqlite3 src/Api/data/app.db ".tables"                       # перевірити таблиці
```
У Development Api при запуску сам застосовує міграції (`Database.Migrate()` у `Program.cs`), тому після `git clone` досить `dotnet run --project src/Api` — база створиться сама. У Production міграції застосовуються лише командою `dotnet ef database update`.

### Як скинути базу
Спершу зупинити Api (Ctrl+C), потім:
```bash
dotnet ef database drop --force --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```
Або видалити файли бази і застосувати міграції заново:
```bash
rm -f src/Api/data/app.db src/Api/data/app.db-shm src/Api/data/app.db-wal
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```
У Development замість `database update` можна просто запустити Api — міграції застосуються при старті.

### Примітки
- Дані зберігаються між запусками: POST → Ctrl+C → `dotnet run --project src/Api` → GET `/api/orders` — замовлення на місці.
- SQLite зберігає `decimal` як `TEXT`, тому після читання з бази ціни в JSON мають вигляд `1200.0`. Значення і тип поля ті самі.

## Лабораторна робота 12 — Blazor-клієнт до власного API: перегляд, створення, редагування

### Що додано
- `src/Web` — Blazor Web App (.NET 10, Interactive Server), клієнт до Api:
  - `Services/OrdersApiClient.cs` — усі запити до Api; типізований `HttpClient` через `AddHttpClient` з адресою `Api:BaseUrl`;
  - `Contracts/OrderModel.cs`, `Contracts/ApiResult.cs` — модель замовлення для сторінок і результат запису (успіх, повідомлення, помилки полів з 400);
  - `Components/Pages/Orders.razor` — список `/orders`: таблиця, «Завантаження…», порожній стан, помилка;
  - `Components/Pages/OrderEdit.razor` — форма `/orders/new` (POST) і `/orders/{id}` (PUT) з динамічними рядками, DataAnnotations і серверними помилками;
  - пункт «Замовлення» в меню; шаблонні сторінки Counter і Weather прибрано.
- Api: CORS-політика `web` з origin із `Cors:WebOrigin`, `UseCors("web")` до маршрутів.
- Залежності: Web звертається до Api лише через HTTP; на Core та Infrastructure не посилається.

### Режим Blazor і де виконується код
- `src/Web` — Blazor Web App (.NET 10), створений командою:
  ```bash
  dotnet new blazor -n Web -o src/Web -f net10.0 --interactivity Server --all-interactive
  ```
- Режим — **Interactive Server**, заданий глобально в `Components/App.razor` (`<Routes @rendermode="InteractiveServer" />`), тому на окремих сторінках `@rendermode` не потрібен.
- Код компонентів (`.razor`) виконується **на сервері**, у процесі Web (порт 5090). Браузер отримує HTML, а кліки й зміни інтерфейсу передаються через постійне з'єднання SignalR (WebSocket `/_blazor`).
- Запити до Api (порт 5080) робить сервер Web через `HttpClient` — це виклик «сервер → сервер», тому браузерний CORS до нього не застосовується. У режимі WebAssembly той самий код виконувався б у браузері, і Api мав би дозволити origin Web через CORS.
- Web не посилається на Core та Infrastructure і не має рядка підключення до бази: він знає лише адресу Api, маршрути й формат JSON.

### Запуск (два процеси)
Спершу Api, потім Web — у двох терміналах, з кореня репозиторію:
```bash
# Термінал 1 — Api: http://localhost:5080
dotnet run --project src/Api

# Термінал 2 — Web: http://localhost:5090
dotnet run --project src/Web
```
- Порти зафіксовано в `src/Api/Properties/launchSettings.json` (5080) і `src/Web/Properties/launchSettings.json` (5090). Явно те саме: `--urls http://localhost:5080` / `--urls http://localhost:5090`.
- Web: http://localhost:5090/orders
- Api / Scalar: http://localhost:5080/scalar/v1
- Перед `dotnet test` зупиніть обидва процеси.

### Ключі конфігурації
| Проєкт | Ключ | Значення | Для чого |
|---|---|---|---|
| Web | `Api:BaseUrl` | `http://localhost:5080` | адреса Api для `OrdersApiClient` (`AddHttpClient`) |
| Api | `Cors:WebOrigin` | `http://localhost:5090` | origin Web у CORS-політиці `web` |
| Api | `ConnectionStrings:AppDb` | `Data Source=data/app.db` | база SQLite (лаба 11) |

Перевизначення змінними середовища: `Api__BaseUrl`, `Cors__WebOrigin`, `ConnectionStrings__AppDb`.

### Сторінки
| Сторінка | Маршрут UI | Виклик Api | Коди відповіді |
|---|---|---|---|
| Список замовлень | `/orders` | `GET /api/orders?pageSize=100` | 200 |
| Нове замовлення | `/orders/new` | `POST /api/orders` | 201, 400 |
| Редагування | `/orders/{id}` | `GET /api/orders/{id}`, `PUT /api/orders/{id}` | 200, 400, 404, 409 |

### Обробка помилок
- Api не запущений → «Api недоступний. Перевірте, чи запущено src/Api.»
- 404 (немає такого id) → «Замовлення … не знайдено.»
- 400 → «Дані не пройшли перевірку.», перелік полів і повідомлення біля полів (ключі `Customer`, `Lines[0].Price` …)
- 409 (зміна не-чернетки) → пояснення сервера над формою

### Скріншот списку
![Список замовлень у Web](docs/lab12-orders.png)

### Додаткові завдання
1. **Видалення з підтвердженням** — кнопка «Видалити» у списку: вікно `confirm` браузера (через `IJSRuntime`), потім `DELETE /api/orders/{id}`. Після 204 рядок прибирається зі списку в пам'яті сторінки, без нового запиту й перезавантаження; помилка (404, Api недоступний) показується над таблицею. Новий виклик: `/orders` (кнопка «Видалити») → `DELETE /api/orders/{id}` → 204, 404.
2. **Пошук і сортування на боці Api** — `GET /api/orders?search=...&sort=id|customer|date|total&desc=true`. Пошук (з лаби 10) і сортування виконує Api до розбиття на сторінки, з досортуванням за номером; невідоме `sort` → за номером. У Web — поле пошуку, вибір сортування, «за спаданням» і кнопка «Знайти»; сторінка лише передає query-параметри. Список тепер викликає `GET /api/orders?pageSize=100&search=...&sort=...&desc=true`.
   ```bash
   curl "http://localhost:5080/api/orders?sort=total&desc=true"
   curl "http://localhost:5080/api/orders?search=C-10&sort=customer"
   ```
3. **Спільний проєкт `src/Contracts`** — DTO `OrderResponse` (з `OrderLineResponse`, `OrderTotalResponse`), `SaveOrderRequest` (з `SaveOrderLineRequest`) і `PagedResponse<T>` перенесено з `src/Api/Contracts` в окремий проєкт `src/Contracts` (простір імен `TarasPavliukOrderApp.Contracts`). На нього посилаються Api і Web, а сам Contracts не посилається на Core чи Infrastructure.
   - Після цього Web посилається лише на `src/Contracts`; на Core та Infrastructure, як і раніше, не посилається.
   - В Api лишилися перетворення `Order → OrderResponse` (`Endpoints/OrderMapping.cs`) і валідатори FluentValidation.
   - У Web лишилася модель форми `OrderModel` (змінні властивості, DataAnnotations) з перетвореннями `FromResponse` і `ToRequest`; свій `PagedResult<T>` прибрано.
   - Плюси: контракт описаний один раз, розбіжність полів ламає збірку Web, а не дає порожні дані; Web надсилає рівно `SaveOrderRequest`.
   - Мінуси: Api і Web змінюються й оновлюються разом; спільні типи корисні лише .NET-клієнтам; ризик тягнути в Contracts логіку чи атрибути UI, тому модель форми й перетворення з домену лишилися у своїх проєктах.
4. **Скасування запитів** — `Orders.razor` і `OrderEdit.razor` реалізують `IDisposable` і мають власний `CancellationTokenSource`; токен іде в `ListAsync` / `FindAsync` і далі в `HttpClient`. Вихід зі сторінки (`Dispose`) або новий пошук скасовує попередній запит. Скасування (`OperationCanceledException`) не показується як помилка, а пишеться в журнал Web: «Завантаження списку скасовано», «Завантаження замовлення … скасовано».

## Лабораторна робота 13 — рефакторинг за шарами, контракти API, .editorconfig

### Що зроблено
- **Шари й залежності.** Посилання між проєктами спрямовані всередину, до Core. Схема — у розділі «Архітектура» на початку README. Core не посилається ні на EF Core, ні на Infrastructure, Api чи Web.
- **Контракти API.**
  - JSON явно у camelCase: `ConfigureHttpJsonOptions` з `JsonNamingPolicy.CamelCase` у `src/Api/Program.cs`.
  - Усі помилки повертаються у форматі ProblemDetails (`application/problem+json`):
    - 400 — помилки валідації з полем `errors` (ключі `Customer`, `Lines` …);
    - 404 — `title` «Замовлення не знайдено» і `detail` з номером замовлення (метод `NotFoundProblem` в `OrderEndpoints.cs`);
    - 409 — доменний виняток (`DomainExceptionHandler`);
    - 500 — без стеку викликів.
  - Web на 404 показує `detail` з відповіді Api.
- **Єдиний стиль коду.**
  - `.editorconfig` — UTF-8, LF, 4 пробіли (2 для json/yml/csproj/props), фігурні дужки завжди, file-scoped namespace, `using System…` першими.
  - `.gitattributes` — `* text=auto eol=lf`, щоб у репозиторії були однакові кінці рядків на Windows і Linux.
  - `Directory.Build.props` — спільні налаштування й аналізатори .NET (`AnalysisLevel` latest-recommended) для всіх проєктів.
  - Увесь код відформатовано `dotnet format` окремим комітом, без змін логіки.
  - Виправлено попередження аналізаторів: `CultureInfo.InvariantCulture` у `int.Parse`, `StringComparison.Ordinal` у `StartsWith`, `CancellationToken` останнім параметром, простір імен `Cli` для файлів консолі, `static readonly` для `JsonSerializerOptions`.
- **Мертвий код.** Видалено `src/Core/EnvironmentInfo.cs` (класи `EnvironmentInfo` і `EnvironmentReport` з лаб 1–2), на які не було жодного посилання.

Винятки в `.editorconfig`:
- `src/Infrastructure/Migrations/*.cs` — згенерований код, аналізатори його не перевіряють;
- `tests/**.cs` — дозволено підкреслення в назвах тестів (CA1707) і масиви в аргументах `Assert` (CA1861);
- `src/Api/Program.cs` — звичайні `LogInformation` без `LoggerMessage` (CA1848, CA1873).

### Перевірка
З кореня репозиторію, Api і Web зупинені:
```bash
dotnet format --verify-no-changes    # код виходу 0 — код відповідає .editorconfig
dotnet build -warnaserror            # збірка без жодного попередження
dotnet test                          # 23 тести: Core.Tests 21, Api.Tests 2
```
Приклади помилок у форматі ProblemDetails:
```bash
curl -i -X POST http://localhost:5080/api/v1/orders -H "Content-Type: application/json" -d '{"customer":"","lines":[]}'   # 400, errors
curl -i http://localhost:5080/api/v1/orders/nope                                                                          # 404, title і detail
```

### Версіонування API
Усі маршрути замовлень тепер мають префікс версії: `/api/v1/orders`, `/api/v1/orders/{id}`, `/api/v1/orders/{id}/total` тощо. У розділах лаб 10–12 вони записані ще без `v1`. Старі адреси `/api/orders…` більше не працюють і повертають 404.

Що буде з v1 після змін контракту:
- **сумісні зміни** (нове необов'язкове поле у відповіді, новий маршрут) додаються прямо у v1, старі клієнти нові поля просто ігнорують;
- **несумісні зміни** (перейменування чи видалення поля, зміна типу, інший код статусу або формат відповіді) робляться тільки в новій версії `/api/v2/...`, а v1 лишається без змін і працює далі для старих клієнтів (Web, тести);
- v1 позначається як застаріла лише тоді, коли всі клієнти перейдуть на v2, і видаляється окремим рішенням, а не разом зі зміною контракту.

### Додаткові завдання
1. **Directory.Build.props** — у корені рішення задано спільні для всіх проєктів `LangVersion` (latest), `Nullable`, `ImplicitUsings` і `TreatWarningsAsErrors`. З файлів `.csproj` ці рядки прибрано, там лишилися тільки цільова платформа, пакети й посилання на проєкти. Будь-яке попередження тепер зупиняє збірку і без `-warnaserror`.
2. **Тест-«вартовий» архітектури** — `tests/Core.Tests/ArchitectureTests.cs`. Тест рефлексією (`GetReferencedAssemblies`) читає, на які збірки посилається `Core.dll`, і падає, якщо серед них є `Microsoft.EntityFrameworkCore` або зовнішні шари (`Infrastructure`, `Api`, `Contracts`, `Web`).
   ```bash
   dotnet test tests/Core.Tests --filter ArchitectureTests
   ```
3. **Версіонування маршрутів** — група маршрутів у `OrderEndpoints.cs` має префікс `/api/v1/orders`, заголовок `Location` після POST теж містить `v1`. Разом з Api оновлено його клієнтів: `OrdersApiClient` у Web, `Api.Tests` і `Api.http`. Що буде з v1 після змін контракту — у розділі «Версіонування API» вище.
