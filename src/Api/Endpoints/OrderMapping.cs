using Core.Domain;
using TarasPavliukOrderApp.Contracts;

namespace Api.Endpoints;

// Перетворення Order -> OrderResponse в одному місці.
// Лишається в Api: src/Contracts не знає про доменний Order.
public static class OrderMapping
{
    public static OrderResponse ToResponse(this Order order) =>
        new(order.Id,
            order.CustomerId,
            order.CreatedAt,
            order.Status.ToString(),
            order.Lines.Select(l => new OrderLineResponse(l.ProductId, l.ProductName, l.Price, l.Quantity)).ToList(),
            order.Total);
}
