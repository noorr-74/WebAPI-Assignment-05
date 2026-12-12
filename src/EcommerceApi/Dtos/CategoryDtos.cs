using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record CategoryResponse(int Id, string Name);

public record CategoryRequest([Required, StringLength(100)] string Name);
