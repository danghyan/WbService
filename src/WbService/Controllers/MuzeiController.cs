using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using FwbService.Models;

namespace FwbService.Controllers;

public class MuzeiController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public MuzeiController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }
}