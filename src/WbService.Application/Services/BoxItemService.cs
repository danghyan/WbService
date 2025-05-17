using Fwb.Core.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using WbService.Application.Interfaces;
using WbService.Application.Models;
using WbService.Infrastructure.Data;

namespace WbService.Application.Services
{
    public class BoxItemService : IBoxItemService
    {
        private readonly AppDbContext _db;

        public BoxItemService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<BoxDto>> GetBoxesAsync(int shipmentId)
        {
            var shipment = await _db.Shipments
                .Include(s => s.Boxes)
                    .ThenInclude(b => b.Items)
                .ToListAsync();

            var productSizes = await _db.ProductSizes
                .Include(ps => ps.Product)
                .ToListAsync();

            return shipment
                .Where(s => s.Id == shipmentId)
                .SelectMany(s => s.Boxes)
                .Select(b => new BoxDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    Date = b.Date.ToString("yyyy-MM-dd HH:mm"),
                    Items = b.Items
                        .Select(i =>
                        {
                            var ps = productSizes.FirstOrDefault(x => x.Sku == i.BarCode);
                            return ps == null ? null : new ItemDto
                            {
                                BarCode = i.BarCode,
                                DataMatrix = i.DataMatrix,
                                Date = i.Date.ToString("yyyy-MM-dd HH:mm"),
                                Size = ps.TechSize,
                                Name = ps.Product.VendorCode
                            };
                        })
                        .Where(x => x != null)!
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
            
            var dm = _db.Dms
                .AsEnumerable()
                .Where(x => x.DataMatrix != null)
                .FirstOrDefault(x => x.DataMatrix.Replace("\x1D", "") == dataMatrix);

            if (dm == null)
                return "Не найден ДМ!";

            if (await _db.Items.AnyAsync(x => x.DataMatrix == dm.DataMatrix))
                return "Такой DataMatrix уже существует";

            var barcode = _db.ProductSizes.First(x => dm.DataMatrix.Contains(x.Gtin)).Sku;

            box.Items.Add(new Item
            {
                BarCode = barcode,
                DataMatrix = dm.DataMatrix,
                Date = DateTime.UtcNow
            });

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
                Date = DateTime.UtcNow,
                Items = new List<Item>()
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
}
