using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class Sale
    {
        public int Id { get; set; }

        public DateTime Date { get; set; }
        public DateTime LastChangeDate { get; set; }

        public string WarehouseName { get; set; }
        public string RegionName { get; set; }
        public string SupplierArticle { get; set; }
        public long NmId { get; set; }
        public string Barcode { get; set; }
        public string TechSize { get; set; }
        public decimal TotalPrice { get; set; }           // начальная цена (до скидок)
        public int DiscountPercent { get; set; }          // скидка в %
        public int Spp { get; set; }                      // комиссия WB
        public decimal ForPay { get; set; }               // сколько заплатит WB
        public decimal FinishedPrice { get; set; }        // фактическая цена с учётом скидки
        public decimal PriceWithDisc { get; set; }        // цена продажи на сайте

        [Key]
        public string SaleId { get; set; }                // уникальный ID продажи
        public long? IncomeId { get; set; }
        public string Sticker { get; set; }
        public string Srid { get; set; }

        public int? ProductSizeId { get; set; }

        public bool IsNotified { get; set; }

        public ProductSize ProductSize { get; set; }
        public Order Order { get; set; }
    }
}
