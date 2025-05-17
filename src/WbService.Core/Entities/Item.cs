using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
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

        public Box Box { get; set; } = null!;

        [ForeignKey("BarCode")]
        public ProductSize ProductSize { get; set; } = null!;
    }
}
