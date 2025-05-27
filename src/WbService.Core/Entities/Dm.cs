using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class Dm
    {
        public int Id { get; set; }
        public string Gtin { get; set; }
        public string? PublicDataMatrix { get; set; }
        public string? DataMatrix { get; set; }
        public Guid OrderId { get; set; }
        public int Status { get; set; }
        public bool IsPrinted { get; set; }

        public int ProductSizeId { get; set; }

        public DateTime Created { get; set; }
        public ProductSize ProductSize { get; set; }
    }
}
