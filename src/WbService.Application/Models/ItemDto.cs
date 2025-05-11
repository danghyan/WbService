using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WbService.Application.Models
{
    public class ItemDto
    {
        public string Name { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string BarCode { get; set; } = string.Empty;
        public string DataMatrix { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
    }
}
