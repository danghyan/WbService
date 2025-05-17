using Fwb.Core.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WbService.Infrastructure.Data;

[ApiController]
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
            .OrderByDescending(x => x.Created)
            .ToList();

        return View(orders);
    }

    [HttpGet("requests/{orderId}")]
    public IActionResult GetRequests(Guid orderId)
    {
        var requests = _db.Dms
            .Where(r => r.OrderId == orderId)
            .Select(r => new
            {
                r.Gtin,
                r.DataMatrix,
                r.Status,
                Created = r.Created.ToString("yyyy-MM-dd HH:mm:ss")
            }).ToList();

        return Json(requests);
    }

    [HttpPost("create-request")]
    public async Task<IActionResult> CreateRequest([FromBody] List<DmRequestDto> requests)
    {
        var now = DateTime.UtcNow;
        foreach (var req in requests)
        {
            _db.DmRequests.Add(new DmRequest
            {
                Gtin = req.Gtin,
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
            .Include(x => x.Product)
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
            .Where(x => x.Gtin != null)
            .OrderBy(x => x.VendorCode)
            .ToList();

        return Json(sizes);
    }

    [HttpGet("pending-requests")]
    public IActionResult GetPendingRequests()
    {
        var pending = _db.DmRequests
            .Where(r => r.OrderId == null)
            .Join(_db.ProductSizes.Include(x => x.Product),
                  r => r.Gtin,
                  ps => ps.Gtin,
                  (r, ps) => new
                  {
                      VendorCode = ps.Product.VendorCode,
                      Size = ps.TechSize,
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
