using Fwb.Core.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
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
                .FirstOrDefaultAsync(s => s.Id == shipmentId);

            if (shipment == null) return new List<BoxDto>();

            return shipment.Boxes.Select(b => new BoxDto
            {
                Id = b.Id,
                Name = b.Name,
                Date = b.Date.ToString("yyyy-MM-dd HH:mm"),
                Items = b.Items.Select(i => new ItemDto
                {
                    BarCode = i.BarCode,
                    DataMatrix = i.DataMatrix,
                    Date = i.Date.ToString("yyyy-MM-dd HH:mm")
                }).OrderByDescending(x => x.Date).ToList()
            }).OrderByDescending(x => x.Date).ToList();
        }

        public async Task<string?> AddItemAsync(int shipmentId, int boxId, string barCode, string dataMatrix)
        {
            if (await _db.Items.AnyAsync(x => x.DataMatrix == dataMatrix))
                return "Такой DataMatrix уже существует";

            var box = await _db.Boxes
                .Include(b => b.Items)
                .FirstOrDefaultAsync(b => b.Id == boxId && b.ShipmentId == shipmentId);

            if (box == null)
                return "Короб не найден";

            box.Items.Add(new Item
            {
                BarCode = barCode,
                DataMatrix = dataMatrix,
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
    }
}
