using System.ComponentModel.DataAnnotations;
using TarasPavliukOrderApp.Contracts;

namespace Web.Contracts;

// Модель форми у Web: змінні властивості і DataAnnotations для EditForm.
// По мережі йдуть спільні DTO з src/Contracts: OrderResponse (читання) і SaveOrderRequest (запис).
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

    // Додаткове 3: перетворення між моделлю форми і спільними DTO — лише тут.
    public static OrderModel FromResponse(OrderResponse r) => new()
    {
        Id = r.Id,
        Customer = r.Customer,
        CreatedAt = r.CreatedAt,
        Status = r.Status,
        Total = r.Total,
        Lines = r.Lines.Select(l => new OrderLineModel
        {
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList()
    };

    // Для POST/PUT — лише покупець і рядки; номер, статус і суму задає сервер.
    public SaveOrderRequest ToRequest() =>
        new(Customer, Lines.Select(l => new SaveOrderLineRequest(l.ProductId, l.ProductName, l.Price, l.Quantity)).ToList());
}

// Рядок замовлення: товар, ціна, кількість. Поля рядків перевіряє сервер (помилки Lines[0].Price тощо).
public sealed class OrderLineModel
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
