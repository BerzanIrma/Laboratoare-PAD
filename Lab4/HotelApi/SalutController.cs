using Microsoft.AspNetCore.Mvc;

namespace HotelApi.Controllers;

[ApiController]
[Route("salut")]
public class SalutController : ControllerBase
{
    // GET /salut
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            mesaj = "Salut de la echipa noastra! CI/CD functioneaza.",
            instanta = Environment.MachineName,
            ora = DateTime.UtcNow
        });
    }
}