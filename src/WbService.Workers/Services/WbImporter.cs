//using Fwb.Core.Interfaces;
//using Microsoft.EntityFrameworkCore;
//using WbService.Infrastructure.Data;

//namespace WbService.Workers.Services;

//public class WbImporter
//{
//    private readonly IWbApiClient _client;
//    private readonly AppDbContext _db;

//    public WbImporter(IWbApiClient client, AppDbContext db)
//    {
//        _client = client;
//        _db = db;
//    }

//    public async Task ImportAsync()
//    {
//        var products = await _client.GetAllProductsAsync();

//        foreach (var p in products)
//        {
//            var existing = await _db.Products.FirstOrDefaultAsync(x => x.NmId == p.NmId);
//            if (existing != null)
//            {
//                existing.Quantity = p.Quantity;
//                existing.Price = p.Price;
//            }
//            else
//            {
//                await _db.Products.AddAsync(p);
//            }
//        }

//        await _db.SaveChangesAsync();
//    }
//}