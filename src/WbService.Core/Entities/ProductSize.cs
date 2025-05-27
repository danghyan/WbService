namespace Fwb.Core.Entities;


public class ProductSize
{
    public int Id { get; set; } // Primary Key
    public long ChrtID { get; set; }
    public string TechSize { get; set; }
    public string WbSize { get; set; }
    public string Sku { get; set; }

    public int ProductId { get; set; }

    public string? Gtin { get; set; }
    public Product Product { get; set; }


    public ICollection<Sale> Sales { get; set; }
    public ICollection<Order> Orders { get; set; }
    public ICollection<Dm> Dms { get; set; }
    public ICollection<DmRequest> DmRequests { get; set; }
    public ICollection<Item> Items { get; set; }
}
