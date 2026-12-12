using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record CustomerResponse(int Id, string Name, string Email);

public record CustomerRequest(
    [Required, StringLength(100)] string Name,
    [Required, EmailAddress, StringLength(150)] string Email);
