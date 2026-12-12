using Microsoft.AspNetCore.Mvc;

namespace EcommerceApi.Controllers;

/// <summary>Small endpoints used to demonstrate the filters.</summary>
[ApiController]
[Route("api/[controller]")]
public class DiagnosticsController : ControllerBase
{
    [HttpGet("slow")]
    public async Task<IActionResult> Slow()
    {
        await Task.Delay(300);
        return Ok("done");
    }

    [HttpGet("error")]
    public IActionResult Error() => throw new InvalidOperationException("Demo failure");

    [HttpGet("missing")]
    public IActionResult Missing() => throw new KeyNotFoundException("Demo missing item");
}
