using System.ComponentModel.DataAnnotations.Schema;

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

    [ForeignKey("Sku")]
    public ICollection<Item> Items { get; set; }

    public ICollection<Sale> Sales { get; set; }
    public ICollection<Order> Orders { get; set; }
}
