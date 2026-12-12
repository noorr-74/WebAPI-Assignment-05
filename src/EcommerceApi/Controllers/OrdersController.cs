using EcommerceApi.Data;
using EcommerceApi.Dtos;
using EcommerceApi.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(AppDbContext db) : ControllerBase
{
    private IQueryable<Order> OrdersWithDetails()
        => db.Orders
            .Include(o => o.Customer)
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product);

    private static OrderResponse ToResponse(Order o) => new(
        o.Id,
        o.OrderDate,
        o.CustomerId,
        o.Customer.Name,
        o.OrderDetails
            .Select(od => new OrderItemResponse(od.ProductId, od.Product.Name, od.Product.Price, od.Quantity))
            .ToList(),
        o.OrderDetails.Sum(od => od.Product.Price * od.Quantity));

    [HttpGet]
    public async Task<ActionResult<List<OrderResponse>>> GetAll()
    {
        var orders = await OrdersWithDetails().AsNoTracking().ToListAsync();
        return orders.Select(ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderResponse>> GetById(int id)
    {
        var order = await OrdersWithDetails().AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? NotFound() : ToResponse(order);
    }

    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(OrderRequest request)
    {
        var error = await ValidateAsync(request);
        if (error is not null) return BadRequest(error);

        var order = new Order { OrderDate = DateTime.UtcNow, CustomerId = request.CustomerId };
        foreach (var item in Merge(request.Items))
            order.OrderDetails.Add(new OrderDetail { ProductId = item.ProductId, Quantity = item.Quantity });

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var created = await OrdersWithDetails().AsNoTracking().FirstAsync(o => o.Id == order.Id);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToResponse(created));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, OrderRequest request)
    {
        var order = await db.Orders.Include(o => o.OrderDetails).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        var error = await ValidateAsync(request);
        if (error is not null) return BadRequest(error);

        order.CustomerId = request.CustomerId;
        db.OrderDetails.RemoveRange(order.OrderDetails);
        order.OrderDetails = Merge(request.Items)
            .Select(i => new OrderDetail { OrderId = id, ProductId = i.ProductId, Quantity = i.Quantity })
            .ToList();

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await db.Orders.Include(o => o.OrderDetails).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        db.OrderDetails.RemoveRange(order.OrderDetails);
        db.Orders.Remove(order);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // The same product listed twice becomes one line with the summed quantity.
    private static List<OrderItemRequest> Merge(IEnumerable<OrderItemRequest> items)
        => items.GroupBy(i => i.ProductId)
            .Select(g => new OrderItemRequest(g.Key, g.Sum(i => i.Quantity)))
            .ToList();

    private async Task<string?> ValidateAsync(OrderRequest request)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId))
            return "Customer does not exist.";

        var ids = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var found = await db.Products.CountAsync(p => ids.Contains(p.Id));
        return found == ids.Count ? null : "One or more products do not exist.";
    }
}
