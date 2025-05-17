using Fwb.Core.Entities;
using Fwb.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using WbService.Infrastructure.Data;

namespace WbService.Workers.Services;

public class WbImporter
{
    private readonly IWbApiClient _client;
    private readonly AppDbContext _db;

    public WbImporter(IWbApiClient client, AppDbContext db)
    {
        _client = client;
        _db = db;
    }

    public async Task ImportAsync()
    {
        var products = await _client.GetAllProductsAsync();
        foreach (var p in products)
        {
            var existing = await _db.Products
                .Include(x => x.Sizes)
                .FirstOrDefaultAsync(x => x.NmId == p.NmId);

            if (existing != null)
            {
                existing.VendorCode = p.VendorCode;
                existing.Title = p.Title;
                existing.Brand = p.Brand;
                existing.Photo = p.Photo;
                existing.Quantity = p.Quantity;
                existing.Price = p.Price;

                // Убедимся, что все существующие Sku загружены
                var existingSkus = existing.Sizes.Select(s => s.Sku).ToHashSet();

                foreach (var size in p.Sizes)
                {
                    if (!existingSkus.Contains(size.Sku))
                    {
                        existing.Sizes.Add(new ProductSize
                        {
                            ChrtID = size.ChrtID,
                            TechSize = size.TechSize,
                            WbSize = size.WbSize,
                            Sku = size.Sku,
                            Gtin = size.Gtin,
                            ProductId = existing.Id
                        });
                    }
                }
            }
            else
            {
                await _db.Products.AddAsync(p);
            }
        }
        
        await _db.SaveChangesAsync();
    }

    public async Task ImportSalesAsync()
    {
        var sales = await _client.GetSalesAsync();

        foreach (var s in sales)
        {
            var existing = await _db.Sales.FirstOrDefaultAsync(x => x.SaleId == s.SaleId);

            var size = await _db.ProductSizes.FirstOrDefaultAsync(x => x.Sku == s.Barcode);

            if (existing != null)
            {
                existing.Date = DateTime.SpecifyKind(s.Date, DateTimeKind.Utc);
                existing.LastChangeDate = DateTime.SpecifyKind(s.LastChangeDate, DateTimeKind.Utc);
                existing.WarehouseName = s.WarehouseName;
                existing.RegionName = s.RegionName;
                existing.SupplierArticle = s.SupplierArticle;
                existing.NmId = s.NmId;
                existing.Barcode = s.Barcode;
                existing.TechSize = s.TechSize;
                existing.TotalPrice = s.TotalPrice;
                existing.DiscountPercent = s.DiscountPercent;
                existing.Spp = s.Spp;
                existing.ForPay = s.ForPay;
                existing.FinishedPrice = s.FinishedPrice;
                existing.PriceWithDisc = s.PriceWithDisc;
                existing.Sticker = s.Sticker;
                existing.Srid = s.Srid;
                existing.ProductSizeId = size?.Id;
            }
            else
            {
                var sale = new Sale
                {
                    Date = DateTime.SpecifyKind(s.Date, DateTimeKind.Utc),
                    LastChangeDate = DateTime.SpecifyKind(s.LastChangeDate, DateTimeKind.Utc),
                    WarehouseName = s.WarehouseName,
                    RegionName = s.RegionName,
                    SupplierArticle = s.SupplierArticle,
                    NmId = s.NmId,
                    Barcode = s.Barcode,
                    TechSize = s.TechSize,
                    TotalPrice = s.TotalPrice,
                    DiscountPercent = s.DiscountPercent,
                    Spp = s.Spp,
                    ForPay = s.ForPay,
                    FinishedPrice = s.FinishedPrice,
                    PriceWithDisc = s.PriceWithDisc,
                    SaleId = s.SaleId,
                    Sticker = s.Sticker,
                    Srid = s.Srid,
                    ProductSizeId = size?.Id
                };

                await _db.Sales.AddAsync(sale);
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task ImportOrdersAsync()
    {
        var orders = await _client.GetOrdersAsync();

        foreach (var o in orders)
        {
            var exists = await _db.Orders.AnyAsync(x => x.Srid == o.Srid);
            if (exists)
                continue;

            var size = await _db.ProductSizes.FirstOrDefaultAsync(x => x.Sku == o.Barcode);

            var order = new Order
            {
                Date = DateTime.SpecifyKind(o.Date, DateTimeKind.Utc),
                LastChangeDate = DateTime.SpecifyKind(o.LastChangeDate, DateTimeKind.Utc),
                WarehouseName = o.WarehouseName,
                WarehouseType = o.WarehouseType,
                RegionName = o.RegionName,
                CountryName = o.CountryName,
                SupplierArticle = o.SupplierArticle,
                NmId = o.NmId,
                Barcode = o.Barcode,
                Category = o.Category,
                Brand = o.Brand,
                TechSize = o.TechSize,
                IsRealization = o.IsRealization,
                TotalPrice = o.TotalPrice,
                DiscountPercent = o.DiscountPercent,
                Spp = o.Spp,
                FinishedPrice = o.FinishedPrice,
                PriceWithDisc = o.PriceWithDisc,
                Sticker = o.Sticker,
                GNumber = o.GNumber,
                Srid = o.Srid,
                ForPay = Math.Round(o.PriceWithDisc * (1 - o.Spp / 100m), 2),
                ProductSizeId = size?.Id
            };

            await _db.Orders.AddAsync(order);
        }

        await _db.SaveChangesAsync();
    }

}