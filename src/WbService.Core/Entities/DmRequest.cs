using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class DmRequest
    {
        public int Id { get; set; }
        public Guid? OrderId { get; set; }
        public string Gtin { get; set; }
        public int Quantity { get; set; }
        public int Status { get; set; }
        public int ProductSizeId { get; set; }
        public DateTime Created { get; set; }

        public ProductSize ProductSize { get; set; }
    }

}
