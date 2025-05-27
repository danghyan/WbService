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
    public class ShipmentService : IShipmentService
    {
        private readonly AppDbContext _db;

        public ShipmentService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<ShipmentDto>> GetAllAsync()
        {
            var shipments = await _db.Shipments
                .Include(s => s.Boxes)
                    .ThenInclude(b => b.Items)
                        .ThenInclude(i => i.ProductSize)
                .ToListAsync();

            return shipments
                .Select(s => new ShipmentDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    IsDone = s.IsDone,
                    Date = s.Date,
                    Quantity = s.Boxes.SelectMany(b => b.Items).Count()
                })
                .OrderByDescending(x => x.Id)
                .ToList();
        }

        public async Task<ShipmentDto> GetShipment(int shipmentId)
        {
            var shipments = await _db.Shipments
                .Include(s => s.Boxes)
                    .ThenInclude(b => b.Items)
                        .ThenInclude(i => i.ProductSize)
                .ToListAsync();

            return shipments
                .Select(s => new ShipmentDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    IsDone = s.IsDone,
                    Date = s.Date,
                    Quantity = s.Boxes.SelectMany(b => b.Items).Count()
                })
                .OrderByDescending(x => x.Id)
                .Where(x => x.Id == shipmentId)
                .First();
        }

        public async Task CreateAsync()
        {
            var lastShipment = await _db.Shipments
                .OrderByDescending(s => s.Id)
                .FirstOrDefaultAsync();

            var nextNumber = lastShipment != null ? lastShipment.Id + 1 : 1;

            var shipment = new Shipment
            {
                Name = $"Поставка WB-{nextNumber:D3}",
                Date = DateTime.UtcNow.Date
            };

            _db.Shipments.Add(shipment);
            await _db.SaveChangesAsync();
        }

        public async Task RenameAsync(int id, string name)
        {
            var shipment = await _db.Shipments.FindAsync(id);
            if (shipment != null)
            {
                shipment.Name = name;
                await _db.SaveChangesAsync();
            }
        }

        public async Task DeleteAsync(int id)
        {
            var shipment = await _db.Shipments
                .Include(s => s.Boxes)
                    .ThenInclude(b => b.Items)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shipment != null)
            {
                _db.Shipments.Remove(shipment);
                await _db.SaveChangesAsync();
            }
        }
    }
}
