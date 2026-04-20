using Hospital.Data;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SeedController : ControllerBase
{
    private readonly IDbInitializer _initializer;

    public SeedController(IDbInitializer initializer)
    {
        _initializer = initializer;
    }

    [HttpPost]
    public async Task<IActionResult> Seed([FromQuery] int count = 10000)
    {
        await _initializer.SeedAsync(count);
        return Ok(new { Message = $"Successfully seeded ~{count} records." });
    }

}
