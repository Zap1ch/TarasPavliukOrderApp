namespace Web.Contracts;

// Замовлення так, як його бачить Web: ті самі поля, що в JSON OrderResponse з Api.
public sealed class OrderModel
{
    public string Id { get; set; } = "";
    public string Customer { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
    public List<OrderLineModel> Lines { get; set; } = [];
}

// Рядок замовлення: товар, ціна, кількість.
public sealed class OrderLineModel
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}