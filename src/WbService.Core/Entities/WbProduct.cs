namespace Fwb.Core.Entities;


public class WbProduct
{
    public long NmId { get; set; }
    public string VendorCode { get; set; }
    public string Title { get; set; }
    public string Subject { get; set; }
    public string Brand { get; set; }

    public int Quantity { get; set; }     // ← нужно для остатков
    public decimal Price { get; set; }    // ← нужно для цены
}
