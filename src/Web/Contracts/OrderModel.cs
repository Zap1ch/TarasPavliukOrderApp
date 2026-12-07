using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

// Замовлення так, як його бачить Web: ті самі поля, що в JSON OrderResponse з Api.
// Атрибути — лише для зручності в браузері; остаточно перевіряє Api.
public sealed class OrderModel
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Покупець обов'язковий, до 50 символів.")]
    [StringLength(50, ErrorMessage = "Покупець обов'язковий, до 50 символів.")]
    public string Customer { get; set; } = "";

    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "";
    public decimal Total { get; set; }

    [MinLength(1, ErrorMessage = "Замовлення має містити хоча б один рядок.")]
    public List<OrderLineModel> Lines { get; set; } = [];
}

// Рядок замовлення: товар, ціна, кількість. Поля рядків перевіряє сервер (помилки Lines[0].Price тощо).
public sealed class OrderLineModel
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}