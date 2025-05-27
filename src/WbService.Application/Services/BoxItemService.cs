using Fwb.Core.Entities;
using Microsoft.EntityFrameworkCore;
using WbService.Application.Interfaces;
using WbService.Application.Models;
using WbService.Infrastructure.Data;

public class BoxItemService : IBoxItemService
{
    private readonly AppDbContext _db;

    public BoxItemService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<BoxDto>> GetBoxesAsync(int shipmentId)
    {
        var boxes = await _db.Boxes
            .Where(b => b.ShipmentId == shipmentId)
            .Include(b => b.Items)
                .ThenInclude(i => i.ProductSize)
                    .ThenInclude(ps => ps.Product)
            .ToListAsync();

        return boxes
            .Select(b => new BoxDto
            {
                Id = b.Id,
                Name = b.Name,
                Date = b.Date.ToString("yyyy-MM-dd HH:mm"),
                Items = b.Items
                    .Select(i => new ItemDto
                    {
                        BarCode = i.BarCode,
                        DataMatrix = i.DataMatrix,
                        Date = i.Date.ToString("yyyy-MM-dd HH:mm"),
                        Size = i.ProductSize?.TechSize ?? "Не найден размер",
                        Name = i.ProductSize?.Product?.VendorCode ?? "Не найден товар"
                    })
                    .OrderByDescending(x => x.Date)
                    .ToList()
            })
            .OrderByDescending(x => x.Date)
            .ToList();
    }

    public async Task<string?> AddItemAsync(int shipmentId, int boxId, string dataMatrix)
    {
        var box = await _db.Boxes
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == boxId && b.ShipmentId == shipmentId);

        if (box == null)
            return "Короб не найден";

        // Поиск Dm по точному совпадению DataMatrix без выгрузки в память
        var dm = await _db.Dms
            .FirstOrDefaultAsync(x => x.DataMatrix != null && x.DataMatrix.Replace("\x1D", "") == dataMatrix);

        if (dm == null)
            return "Не найден ДМ!";

        if (await _db.Items.AnyAsync(x => x.DataMatrix == dm.DataMatrix))
            return "Такой DataMatrix уже существует";

        var productSize = await _db.ProductSizes.FirstOrDefaultAsync(ps => ps.Gtin == dm.Gtin);
        if (productSize == null)
            return "Не найден ProductSize для Dm";

        var item = new Item
        {
            BarCode = productSize.Sku,
            DataMatrix = dm.DataMatrix,
            Date = DateTime.UtcNow,
            ProductSizeId = productSize.Id,
            DataMatrixId = dm.Id
        };

        box.Items.Add(item);
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> CreateBoxAsync(int shipmentId, string name)
    {
        var exists = await _db.Boxes.AnyAsync(b => b.ShipmentId == shipmentId && b.Name.ToLower() == name.ToLower());
        if (exists)
            return null;

        _db.Boxes.Add(new Box
        {
            ShipmentId = shipmentId,
            Name = name,
            Date = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return null;
    }

    public async Task DeleteBoxAsync(int shipmentId, int boxId)
    {
        var box = await _db.Boxes.FirstOrDefaultAsync(b => b.Id == boxId && b.ShipmentId == shipmentId);
        if (box != null)
        {
            _db.Boxes.Remove(box);
            await _db.SaveChangesAsync();
        }
    }

    public async Task DeleteItemAsync(int shipmentId, int boxId, string dataMatrix)
    {
        var box = await _db.Boxes
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == boxId && b.ShipmentId == shipmentId);

        var item = box?.Items.FirstOrDefault(i => i.DataMatrix == dataMatrix);
        if (item != null)
        {
            box.Items.Remove(item);
            await _db.SaveChangesAsync();
        }
    }

    public class ProductItem
    {
        public string Barcode { get; set; }
        public string Brand { get; set; }
        public string ItemName { get; set; }
        public string WbArticle { get; set; }
        public string SellerArticle { get; set; }
        public string Size { get; set; }
        public string Color { get; set; }
        public int Quantity { get; set; }
    }
}
