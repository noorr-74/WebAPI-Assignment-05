using System.Text.Json;
using EcommerceApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Data.Seeding;

public static class StoreSeeder
{
    private record SeedCategory(string Name);
    private record SeedProduct(string Name, decimal Price, string Category);
    private record SeedFile(List<SeedCategory> Categories, List<SeedProduct> Products);

    // Safe to call on every start: it only inserts when the table is empty.
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Categories.AnyAsync()) return;

        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seeding", "seed.json");
        var json = await File.ReadAllTextAsync(path);
        var seed = JsonSerializer.Deserialize<SeedFile>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        var categories = seed.Categories.Select(c => new Category { Name = c.Name }).ToList();
        db.Categories.AddRange(categories);

        foreach (var p in seed.Products)
        {
            db.Products.Add(new Product
            {
                Name = p.Name,
                Price = p.Price,
                Category = categories.Single(c => c.Name == p.Category)
            });
        }

        await db.SaveChangesAsync();
    }
}
