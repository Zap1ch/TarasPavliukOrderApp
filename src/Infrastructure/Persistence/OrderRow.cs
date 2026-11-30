namespace Infrastructure.Persistence;

// Рядок таблиці Orders: як замовлення лежить у базі.
// Це НЕ доменна сутність: публічні set і навігація потрібні EF Core, правил тут немає.
public sealed class OrderRow
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";

    // Статус рядком: "Draft", "Confirmed", "Cancelled" (як в OrderDto).
    public string Status { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    // Зв'язок 1:N — рядки цього замовлення. Суму не зберігаємо: вона рахується з рядків.
    public List<OrderLineRow> Lines { get; set; } = [];
}
