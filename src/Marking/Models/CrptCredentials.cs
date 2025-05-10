using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Marking.Models
{
    public class CrptCredentials
    {
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string CertPath { get; set; } = string.Empty;
        public string CertPassword { get; set; } = string.Empty;
    }
}
