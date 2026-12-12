using Core.Domain;

namespace Core.Tests;

public class ArchitectureTests
{
    [Fact]   // «вартовий»: Core не має залежати від EF Core і від зовнішніх шарів
    public void Core_DoesNotReference_EntityFramework_OrOuterLayers()
    {
        // збірка Core.dll, беремо її через будь-який її тип
        var core = typeof(Order).Assembly;

        // імена всіх збірок, на які посилається Core
        var references = core.GetReferencedAssemblies()
            .Select(a => a.Name ?? "")
            .ToList();

        // заборонені залежності
        string[] forbidden = ["Microsoft.EntityFrameworkCore", "Infrastructure", "Api", "Contracts", "Web"];

        var bad = references
            .Where(name => forbidden.Any(f => name.StartsWith(f, StringComparison.Ordinal)))
            .ToList();

        // якщо список не порожній, тест упаде і покаже, що саме знайшлося
        Assert.Empty(bad);
    }
}
