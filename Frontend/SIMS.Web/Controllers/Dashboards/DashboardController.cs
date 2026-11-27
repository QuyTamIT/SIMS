using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Web.Security;

namespace SIMS.Web.Controllers;

[Authorize]
[Route("Dashboard")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        var destinations = DashboardRoutes.Allowed(User);
        if (destinations.Count == 0) return Forbid();
        if (destinations.Count == 1) return LocalRedirect(destinations[0].Path);
        return View(destinations);
    }
}
