using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class Box
    {
        public int Id { get; set; }
        public int ShipmentId { get; set; }
        public string Name { get; set; } = string.Empty; // ← добавляется
        public DateTime Date { get; set; }

        public Shipment Shipment { get; set; } = null!;
        public List<Item> Items { get; set; } = new();
    }
}
