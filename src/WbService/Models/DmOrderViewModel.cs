using Microsoft.AspNetCore.Mvc;

namespace FwbService.Models
{
    public class DmOrderViewModel
    {
        public Guid OrderId { get; set; }
        public int Quantity { get; set; }
        public int Status { get; set; }
        public DateTime Created { get; set; }
        public int PrintedCount { get; set; }
    }

}
