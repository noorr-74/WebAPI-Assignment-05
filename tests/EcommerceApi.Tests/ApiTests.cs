using System.Net;
using System.Net.Http.Json;

namespace EcommerceApi.Tests;

public record Category(int Id, string Name);
public record Product(int Id, string Name, decimal Price, int CategoryId, string CategoryName);
public record Customer(int Id, string Name, string Email);
public record OrderItem(int ProductId, string ProductName, decimal UnitPrice, int Quantity);
public record Order(int Id, DateTime OrderDate, int CustomerId, string CustomerName, List<OrderItem> Items, decimal Total);

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Seeded_categories_are_returned()
    {
        var categories = await _client.GetFromJsonAsync<List<Category>>("/api/categories");

        Assert.NotNull(categories);
        Assert.Contains(categories, c => c.Name == "Electronics");
        Assert.True(categories.Count >= 3);
    }

    [Fact]
    public async Task Category_crud_round_trip()
    {
        var created = await _client.PostAsJsonAsync("/api/categories", new { name = "Garden" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var category = (await created.Content.ReadFromJsonAsync<Category>())!;

        var update = await _client.PutAsJsonAsync($"/api/categories/{category.Id}", new { name = "Garden & Outdoor" });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var fetched = await _client.GetFromJsonAsync<Category>($"/api/categories/{category.Id}");
        Assert.Equal("Garden & Outdoor", fetched!.Name);

        var delete = await _client.DeleteAsync($"/api/categories/{category.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var afterDelete = await _client.GetAsync($"/api/categories/{category.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task Duplicate_category_name_returns_conflict()
    {
        var response = await _client.PostAsJsonAsync("/api/categories", new { name = "Books" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_product_returns_validation_errors()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new { name = "", price = 0, categoryId = 1 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Product_with_unknown_category_is_rejected()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new { name = "Ghost", price = 10, categoryId = 999 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Order_total_merges_duplicate_lines()
    {
        var customerResponse = await _client.PostAsJsonAsync("/api/customers",
            new { name = "Test User", email = $"{Guid.NewGuid():N}@example.com" });
        var customer = (await customerResponse.Content.ReadFromJsonAsync<Customer>())!;

        var productResponse = await _client.PostAsJsonAsync("/api/products",
            new { name = "Cable", price = 50, categoryId = 1 });
        var product = (await productResponse.Content.ReadFromJsonAsync<Product>())!;

        var orderResponse = await _client.PostAsJsonAsync("/api/orders", new
        {
            customerId = customer.Id,
            items = new[]
            {
                new { productId = product.Id, quantity = 2 },
                new { productId = product.Id, quantity = 3 }
            }
        });

        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        var order = (await orderResponse.Content.ReadFromJsonAsync<Order>())!;
        Assert.Single(order.Items);
        Assert.Equal(5, order.Items[0].Quantity);
        Assert.Equal(250m, order.Total);
    }

    [Fact]
    public async Task Product_used_in_an_order_cannot_be_deleted()
    {
        var customer = (await (await _client.PostAsJsonAsync("/api/customers",
            new { name = "Buyer", email = $"{Guid.NewGuid():N}@example.com" })).Content.ReadFromJsonAsync<Customer>())!;
        var product = (await (await _client.PostAsJsonAsync("/api/products",
            new { name = "Adapter", price = 20, categoryId = 1 })).Content.ReadFromJsonAsync<Product>())!;

        await _client.PostAsJsonAsync("/api/orders",
            new { customerId = customer.Id, items = new[] { new { productId = product.Id, quantity = 1 } } });

        var delete = await _client.DeleteAsync($"/api/products/{product.Id}");
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
    }

    [Fact]
    public async Task Responses_carry_timing_and_correlation_headers()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/categories");
        request.Headers.Add("X-Correlation-Id", "test-123");

        var response = await _client.SendAsync(request);

        Assert.True(response.Headers.Contains("X-Elapsed-Ms"));
        Assert.Equal("test-123", response.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task Unexpected_errors_become_problem_details()
    {
        var response = await _client.GetAsync("/api/diagnostics/error");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("An unexpected error occurred.", await response.Content.ReadAsStringAsync());
    }
}
