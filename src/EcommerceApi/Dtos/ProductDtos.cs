using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record ProductResponse(int Id, string Name, decimal Price, int CategoryId, string CategoryName);

public record ProductRequest(
    [Required, StringLength(150)] string Name,
    [Range(0.01, 1_000_000)] decimal Price,
    int CategoryId);
