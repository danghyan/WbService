using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WbService.Notification.Interfaces
{
    public interface IEmailService
    {
        Task SendAsync(string to, string subject, string body, bool isHtml = true, CancellationToken ct = default);
        Task SendAsync(IEnumerable<string> to, string subject, string body, bool isHtml = true, CancellationToken ct = default);
    }
}
