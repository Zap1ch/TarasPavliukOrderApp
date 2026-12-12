using Core.Abstractions;
using Core.Domain;
using Core.Events;

namespace Core.Services;

// Бізнес-операції із замовленнями. Знає лише інтерфейс сховища, а не пам'ять чи файл.
// sinks — необов'язкові одержувачі сповіщень (додаткове 1).
public sealed class OrderService(IOrderStore store, IReadOnlyList<INotificationSink>? sinks = null)
{
    public const int MaxDraftOrders = 5;

    private readonly IOrderStore _store = store ?? throw new ArgumentNullException(nameof(store));

    // Якщо одержувачів не передали — порожній список.
    private readonly IReadOnlyList<INotificationSink> _sinks = sinks ?? new List<INotificationSink>();

    // Подія: сервіс повідомляє про зміну, а що з цим робити, вирішує той, хто підписався.
    public event EventHandler<OrderChangedEventArgs>? Changed;

    // Єдине місце сповіщення: спершу подія, потім одержувачі з конструктора.
    private void OnChanged(Order order, OrderChangeKind kind)
    {
        var args = new OrderChangedEventArgs(order.Id, kind, order.Lines.Count, order.Total);

        Changed?.Invoke(this, args);

        foreach (var sink in _sinks)
            sink.Notify(args);
    }

    public Order CreateOrder(string customerId)
    {
        // Короткий унікальний номер: перші 8 символів Guid.
        var order = Order.Create(Guid.NewGuid().ToString("N")[..8], customerId);

        // Правило на кілька замовлень (з лаби 4): не більше 5 чернеток у покупця.
        int drafts = CountDrafts(order.CustomerId);
        if (drafts >= MaxDraftOrders)
            throw new DomainException(
                $"Покупець {order.CustomerId} вже має {drafts} непідтверджених замовлень, нове створити не можна.");

        _store.Add(order);
        OnChanged(order, OrderChangeKind.OrderCreated);   // після зміни, не до
        return order;
    }

    public void AddLine(string orderId, string productId, string productName, decimal price, int quantity)
    {
        var order = GetOrThrow(orderId);
        order.AddLine(productId, productName, price, quantity); // якщо тут виняток — події не буде
        _store.Update(order);
        OnChanged(order, OrderChangeKind.LineAdded);
    }

    public void Confirm(string orderId)
    {
        var order = GetOrThrow(orderId);
        order.Confirm();
        _store.Update(order);
        OnChanged(order, OrderChangeKind.OrderConfirmed);
    }

    // Асинхронний імпорт: імпортер приходить параметром (ручний DI), токен передається далі.
    // Повертає, скільки замовлень реально додано.
    public async Task<int> ImportAsync(IOrderImporter importer, string path, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(importer);

        var orders = await importer.LoadAsync(path, ct);

        var added = 0;
        foreach (var order in orders)
        {
            ct.ThrowIfCancellationRequested();
            if (TryAddImported(order))
                added++;
        }

        return added;
    }

    // Додаткове 1: потоковий імпорт — кожне замовлення додається, щойно прочитане.
    // Не атомарний: при помилці на N-му записі попередні вже в сховищі (повторний запуск безпечний).
    // Додаткове 3: progress передається імпортеру — відсоток прочитаного файлу.
    public async Task<int> ImportStreamAsync(IOrderImporter importer, string path,
                                             IProgress<int>? progress = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(importer);

        var added = 0;
        await foreach (var order in importer.StreamAsync(path, progress, ct))
        {
            if (TryAddImported(order))
                added++;
        }

        return added;
    }

    public IReadOnlyList<Order> All() => _store.List();

    public Order? Find(string id) => _store.GetById(id);

    public int CountDrafts(string customerId) =>
        _store.List().Count(o => o.CustomerId == customerId && o.Status == OrderStatus.Draft);

    // Пошук за будь-якою умовою (Func). Умову передає той, хто викликає.
    public IReadOnlyList<Order> Search(Func<Order, bool> filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var result = new List<Order>();
        foreach (var order in _store.List())
        {
            if (filter(order))
                result.Add(order);
        }
        return result;
    }

    // Спільне для обох імпортів. Ідемпотентність: таке замовлення вже є — пропускаємо.
    private bool TryAddImported(Order order)
    {
        if (_store.GetById(order.Id) is not null)
            return false;

        _store.Add(order);
        OnChanged(order, OrderChangeKind.OrderCreated);   // подія лише після успішного додавання
        return true;
    }

    // Відсутнє замовлення — помилка пошуку, не бізнес-правило, тому лишається InvalidOperationException.
    private Order GetOrThrow(string id) =>
        _store.GetById(id) ?? throw new InvalidOperationException($"Немає замовлення з id={id}.");
}
