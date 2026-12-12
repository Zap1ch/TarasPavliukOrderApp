using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// Сховище замовлень у SQLite через EF Core — за тим самим IOrderStore, що з лаби 5.
public sealed class EfOrderStore(AppDbContext db) : IOrderStore
{
    // Рядок бази -> Order лише через Create / AddLine / Confirm / Cancel (інваріанти лаби 4).
    private static Order ToDomain(OrderRow row)
    {
        var createdAt = DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc);   // SQLite не пам'ятає UTC
        var order = Order.Create(row.Id, row.CustomerId, createdAt);

        foreach (var line in row.Lines.OrderBy(l => l.Id))
            order.AddLine(line.ProductId, line.ProductName, line.Price, line.Quantity);

        // статус — в кінці, бо рядки додаються лише до чернетки
        if (row.Status == "Confirmed") order.Confirm();
        if (row.Status == "Cancelled") order.Cancel();

        return order;
    }

    private static List<OrderLineRow> ToLineRows(Order order) =>
        order.Lines.Select(l => new OrderLineRow
        {
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList();

    public IReadOnlyList<Order> List() =>
        db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .OrderBy(o => o.Id)
            .AsEnumerable()          // далі — у пам'яті
            .Select(ToDomain)
            .ToList();

    public Order? GetById(string id) =>
        db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .SingleOrDefault(o => o.Id == id) is { } row
            ? ToDomain(row)
            : null;

    public void Add(Order item)
    {
        db.Orders.Add(new OrderRow
        {
            Id = item.Id,
            CustomerId = item.CustomerId,
            Status = item.Status.ToString(),
            CreatedAt = item.CreatedAt,
            Lines = ToLineRows(item)
        });
        Save(item.Id);
    }

    public void Update(Order item)
    {
        var row = db.Orders.Include(o => o.Lines).Single(o => o.Id == item.Id);

        row.CustomerId = item.CustomerId;
        row.Status = item.Status.ToString();
        row.CreatedAt = item.CreatedAt;

        // рядки замінюємо повністю: старі EF видалить, нові додасть
        row.Lines.Clear();
        row.Lines.AddRange(ToLineRows(item));

        Save(item.Id);
    }

    public bool Remove(string id)
    {
        var row = db.Orders.SingleOrDefault(o => o.Id == id);
        if (row is null)
            return false;

        db.Orders.Remove(row);   // рядки видалить каскад
        db.SaveChanges();
        return true;
    }

    // SaveChanges + порушення UNIQUE (код SQLite 19) -> DomainException -> 409, а не 500
    private void Save(string orderId)
    {
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            throw new DomainException(
                $"Замовлення {orderId} не збережено: номер замовлення або товар у рядках повторюється.");
        }
    }
}
