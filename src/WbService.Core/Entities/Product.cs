namespace Fwb.Core.Entities;


public class Product
{
    public int Id { get; set; }
    public long NmId { get; set; }
    public string VendorCode { get; set; }
    public string Title { get; set; }
    public string Brand { get; set; }
    public string Photo { get; set; }

    public int Quantity { get; set; }     // ← нужно для остатков
    public decimal Price { get; set; }    // ← нужно для цены

    public ICollection<ProductSize> Sizes { get; set; }
}
