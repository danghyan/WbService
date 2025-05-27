using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class Order
    {
        public int Id { get; set; }

        public DateTime Date { get; set; }
        public DateTime LastChangeDate { get; set; }

        public string WarehouseName { get; set; }
        public string WarehouseType { get; set; }
        public string RegionName { get; set; }
        public string CountryName { get; set; }
        public string SupplierArticle { get; set; }
        public long NmId { get; set; }
        public string Barcode { get; set; }
        public string Category { get; set; }
        public string Brand { get; set; }
        public string TechSize { get; set; }
        public bool IsRealization { get; set; }

        public decimal TotalPrice { get; set; }
        public int DiscountPercent { get; set; }
        public int Spp { get; set; }
        public decimal FinishedPrice { get; set; }
        public decimal PriceWithDisc { get; set; }

        public string Sticker { get; set; }
        public string GNumber { get; set; }
        public string Srid { get; set; }

        // Вычисляется вручную
        public decimal ForPay { get; set; }

        // 🔗 Связь с ProductSize
        public int? ProductSizeId { get; set; }

        public bool IsNotified { get; set; }

        public ProductSize ProductSize { get; set; }
        public Sale Sale { get; set; }
    }
}
