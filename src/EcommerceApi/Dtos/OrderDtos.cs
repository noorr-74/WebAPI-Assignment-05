using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record OrderItemRequest(int ProductId, [Range(1, 1000)] int Quantity);

public record OrderRequest(int CustomerId, [MinLength(1)] List<OrderItemRequest> Items);

public record OrderItemResponse(int ProductId, string ProductName, decimal UnitPrice, int Quantity);

public record OrderResponse(
    int Id,
    DateTime OrderDate,
    int CustomerId,
    string CustomerName,
    List<OrderItemResponse> Items,
    decimal Total);
