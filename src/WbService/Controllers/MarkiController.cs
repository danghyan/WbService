using Microsoft.AspNetCore.Mvc;

namespace FwbService.Controllers;

public class MarkiController : Controller
{
    // GET
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> UploadPdf(IFormFile file)
    {
        return Ok();
    }
}