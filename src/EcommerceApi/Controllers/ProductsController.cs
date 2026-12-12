using EcommerceApi.Data;
using EcommerceApi.Dtos;
using EcommerceApi.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProductResponse>>> GetAll()
        => await db.Products.AsNoTracking()
            .Select(p => new ProductResponse(p.Id, p.Name, p.Price, p.CategoryId, p.Category.Name))
            .ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponse>> GetById(int id)
    {
        var product = await db.Products.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductResponse(p.Id, p.Name, p.Price, p.CategoryId, p.Category.Name))
            .FirstOrDefaultAsync();

        return product is null ? NotFound() : product;
    }

    [HttpPost]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request)
    {
        var category = await db.Categories.FindAsync(request.CategoryId);
        if (category is null) return BadRequest("Category does not exist.");

        var product = new Product { Name = request.Name, Price = request.Price, CategoryId = category.Id };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = product.Id },
            new ProductResponse(product.Id, product.Name, product.Price, category.Id, category.Name));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductRequest request)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();

        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return BadRequest("Category does not exist.");

        product.Name = request.Name;
        product.Price = request.Price;
        product.CategoryId = request.CategoryId;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();

        if (await db.OrderDetails.AnyAsync(od => od.ProductId == id))
            return Conflict("Product is used in existing orders.");

        db.Products.Remove(product);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
