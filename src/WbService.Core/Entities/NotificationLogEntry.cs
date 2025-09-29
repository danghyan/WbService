using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class NotificationLog
    {
        public int Id { get; init; }
        public string Channel { get; init; }
        public string Recipient { get; init; } = default!;
        public string Message { get; init; } = default!;
        public bool Success { get; init; }
        public string? Error { get; init; }
        public DateTime Created { get; set; }
    }
}
