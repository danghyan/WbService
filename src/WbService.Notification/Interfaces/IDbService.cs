using Fwb.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WbService.Notification.Interfaces
{
    public interface IDbService
    {
        Task LogAsync(NotificationLog entry, CancellationToken ct = default);
    }
}
