using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Fwb.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using WbService.Infrastructure.Data;
using WbService.Application.Models;

namespace WbService.Web.Controllers;

[Authorize]
public class SalesController : Controller
{
    private readonly AppDbContext _db;

    public SalesController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var twoDaysAgo = DateTime.UtcNow.Date.AddDays(-2);

        var sales = await _db.Sales
            .Include(s => s.ProductSize)
            .ThenInclude(ps => ps.Product)
            .Where(s => s.Date >= twoDaysAgo)
            .ToListAsync();

        var orders = await _db.Orders
            .Include(o => o.ProductSize)
            .ThenInclude(ps => ps.Product)
            .Where(o => o.Date >= twoDaysAgo)
            .ToListAsync();

        return View(new SalesOrdersViewModel
        {
            Sales = sales,
            Orders = orders
        });
    }
}
