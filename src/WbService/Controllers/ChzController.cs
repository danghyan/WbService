using Fwb.Core.Entities;
using FwbService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using Microsoft.AspNetCore.Authorization;
using WbService.Infrastructure.Data;

[ApiController]
[Authorize]
[Route("chz")]
public class ChzController : Controller
{
    private readonly AppDbContext _db;

    public ChzController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public IActionResult Index()
    {
        var orders = _db.DmOrders
            .Select(o => new DmOrderViewModel
            {
                OrderId = o.OrderId,
                Quantity = o.Quantity,
                Status = o.Status,
                Created = o.Created,
                PrintedCount = _db.Dms.Count(dm => dm.OrderId == o.OrderId && dm.IsPrinted)
            })
            .OrderByDescending(x => x.Created)
            .ToList();

        return View(orders);
    }

    [HttpGet("requests/{orderId}")]
    public IActionResult GetRequests(Guid orderId)
    {
        var requests = _db.Dms
            .Where(r => r.OrderId == orderId)
            .Include(r => r.ProductSize)
                .ThenInclude(ps => ps.Product)
           .Select(r => new
           {
               ProductPhoto = r.ProductSize.Product.Photo,
               VendorCode = r.ProductSize.Product.VendorCode,
               TechSize = r.ProductSize.TechSize,
               DataMatrix = r.DataMatrix,
               Status = r.Status,
               StatusLabel = r.Status == 0 ? "Создан" : r.Status == 1 ? "Активен" : r.Status == 2 ? "Закрыт" : $"Неизвестно ({r.Status})",
               IsPrinted = r.IsPrinted,
               Created = r.Created.ToString("yyyy-MM-dd HH:mm:ss")
           })
            .ToList();

        return Json(requests);
    }

    [HttpPost("create-request")]
    public async Task<IActionResult> CreateRequest([FromBody] List<DmRequestDto> requests)
    {
        var now = DateTime.UtcNow;

        foreach (var req in requests)
        {
            var productSize = await _db.ProductSizes
                .FirstOrDefaultAsync(ps => ps.Gtin == req.Gtin);

            if (productSize == null)
                return BadRequest($"Не найден ProductSize для GTIN: {req.Gtin}");

            _db.DmRequests.Add(new DmRequest
            {
                Gtin = req.Gtin,
                ProductSizeId = productSize.Id,
                Quantity = req.Quantity,
                Status = 0,
                Created = now
            });
        }

        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpGet("product-sizes")]
    public IActionResult GetProductSizes()
    {
        var sizes = _db.ProductSizes
            .Where(x => x.Gtin != null)
            .OrderBy(x => x.Product.VendorCode)
            .Select(x => new
            {
                Barcode = x.Sku,
                x.Gtin,
                x.TechSize,
                x.Sku,
                VendorCode = x.Product.VendorCode,
                Title = x.Product.Title,
                Photo = x.Product.Photo
            })
            .ToList();

        return Json(sizes);
    }

    [HttpGet("pending-requests")]
    public IActionResult GetPendingRequests()
    {
        var pending = _db.DmRequests
            .Where(r => r.OrderId == null)
            .Include(r => r.ProductSize)
                .ThenInclude(ps => ps.Product)
            .Select(r => new
            {
                VendorCode = r.ProductSize.Product.VendorCode,
                Size = r.ProductSize.TechSize,
                Quantity = r.Quantity,
                Created = r.Created.ToString("yyyy-MM-dd HH:mm:ss")
            })
            .ToList();

        return Json(pending);
    }
}

public class DmRequestDto
{
    public string Gtin { get; set; }
    public int Quantity { get; set; }
}
