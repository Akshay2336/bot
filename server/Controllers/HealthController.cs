using Microsoft.AspNetCore.Mvc;

namespace PdfAiAssistant.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "healthy",
            service = "PDF AI Assistant API"
        });
    }
}
