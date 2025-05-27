using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fwb.Core.Entities
{
    public class Subscriber
    {
        public int Id { get; set; }  // Primary Key
        public long ChatId { get; set; }  // Telegram chat_id
        public DateTime SubscribedAt { get; set; } = DateTime.UtcNow;
    }
}
