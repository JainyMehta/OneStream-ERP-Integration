
using Microsoft.AspNetCore.Mvc;

namespace ERPIntegrationService.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            service = "ERP Integration Service",
            status = "Healthy",
            version = "1.0.0",
            timestamp = DateTime.UtcNow
        });
    }
}
