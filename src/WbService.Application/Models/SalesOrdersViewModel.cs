using Fwb.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WbService.Application.Models
{
    public class SalesOrdersViewModel
    {
        public List<Sale> Sales { get; set; }
        public List<Order> Orders { get; set; }
    }
}
