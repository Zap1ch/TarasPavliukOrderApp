using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

// Контекст бази: через нього EF Core читає і пише таблиці Orders і OrderLines.
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<OrderLineRow> OrderLines => Set<OrderLineRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---------- таблиця Orders ----------
        var order = modelBuilder.Entity<OrderRow>();

        order.HasKey(o => o.Id);   // string-ключ: номер замовлення

        // NOCASE: "o-001" і "O-001" — те саме замовлення, як у сховищі в пам'яті
        order.Property(o => o.Id).HasMaxLength(32).UseCollation("NOCASE");

        // довжини як у валідаторі API
        order.Property(o => o.CustomerId).IsRequired().HasMaxLength(50);
        order.Property(o => o.Status).IsRequired().HasMaxLength(20);
        order.Property(o => o.CreatedAt).IsRequired();

        // 1:N — одне замовлення, багато рядків; видалили замовлення -> рядки видаляються теж
        order.HasMany(o => o.Lines)
             .WithOne(l => l.Order)
             .HasForeignKey(l => l.OrderId)
             .OnDelete(DeleteBehavior.Cascade);

        // ---------- таблиця OrderLines ----------
        var line = modelBuilder.Entity<OrderLineRow>();

        line.HasKey(l => l.Id);   // число, база видає сама
        line.Property(l => l.ProductId).IsRequired().HasMaxLength(20);
        line.Property(l => l.ProductName).IsRequired().HasMaxLength(200);
        line.Property(l => l.Price).IsRequired();
        line.Property(l => l.Quantity).IsRequired();

        // замість унікального Sku: в одному замовленні один товар — один рядок
        line.HasIndex(l => new { l.OrderId, l.ProductId }).IsUnique();
    }
}
