using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class Item
    {
        public int Id { get; set; }
        public int BoxId { get; set; }
        public string BarCode { get; set; } = string.Empty;
        public string DataMatrix { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public int ProductSizeId { get; set; }
        public int DataMatrixId { get; set; }

        public Box Box { get; set; } = null!;
        public ProductSize ProductSize { get; set; }
        public Dm Dm { get; set; }
    }
}
