namespace Infrastructure.Persistence;

// Рядок таблиці OrderLines: один товар у замовленні.
public sealed class OrderLineRow
{
    // Свій ключ — число, база сама видає 1, 2, 3...
    public int Id { get; set; }

    // Зовнішній ключ: до якого замовлення належить рядок.
    public string OrderId { get; set; } = "";

    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }

    // Навігація назад до свого замовлення.
    public OrderRow Order { get; set; } = null!;
}
