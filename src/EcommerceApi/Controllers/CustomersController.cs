using EcommerceApi.Data;
using EcommerceApi.Dtos;
using EcommerceApi.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CustomerResponse>>> GetAll()
        => await db.Customers.AsNoTracking()
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Email))
            .ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerResponse>> GetById(int id)
    {
        var customer = await db.Customers.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Email))
            .FirstOrDefaultAsync();

        return customer is null ? NotFound() : customer;
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(CustomerRequest request)
    {
        if (await db.Customers.AnyAsync(c => c.Email == request.Email))
            return Conflict("A customer with this email already exists.");

        var customer = new Customer { Name = request.Name, Email = request.Email };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = customer.Id },
            new CustomerResponse(customer.Id, customer.Name, customer.Email));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CustomerRequest request)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return NotFound();

        if (await db.Customers.AnyAsync(c => c.Email == request.Email && c.Id != id))
            return Conflict("A customer with this email already exists.");

        customer.Name = request.Name;
        customer.Email = request.Email;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return NotFound();

        if (await db.Orders.AnyAsync(o => o.CustomerId == id))
            return Conflict("Customer has orders.");

        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
