using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WbService.Application.Models
{
    public class BoxDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty; 
        public string Date { get; set; } = string.Empty;
        public int Quantity => Items.Count;
        public List<ItemDto> Items { get; set; } = new();
    }
}
