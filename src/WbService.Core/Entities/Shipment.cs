using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class Shipment
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public bool IsDone { get; set; }

        public List<Box> Boxes { get; set; } = new();
    }
}
