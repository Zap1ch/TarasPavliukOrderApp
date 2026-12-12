namespace TarasPavliukOrderApp.Contracts;

// Вихідний DTO: те, що API віддає клієнту замість доменного Order.
// Лаба 12: спільний для Api і Web; перетворення з Order — в Api (Endpoints/OrderMapping.cs).
public sealed record OrderLineResponse(string ProductId, string ProductName, decimal Price, int Quantity);

public sealed record OrderResponse(
    string Id,
    string Customer,
    DateTime CreatedAt,
    string Status,
    IReadOnlyList<OrderLineResponse> Lines,
    decimal Total);

// Варіант «Замовлення»: відповідь маршруту GET /api/v1/orders/{id}/total.
public sealed record OrderTotalResponse(string Id, decimal Total, int LinesCount);
