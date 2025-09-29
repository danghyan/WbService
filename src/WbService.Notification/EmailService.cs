using System.Net;
using System.Net.Mail;
using System.Text;
using Fwb.Core.Entities;
using Microsoft.Extensions.Configuration;
using WbService.Notification.Interfaces;


namespace WbService.Notification
{
    public sealed class EmailService : IEmailService
    {
        private readonly SmtpClient _smtp;
        private readonly string _fromAddress;
        private readonly string? _fromName;
        private readonly IDbService _db;

        public EmailService(IConfiguration config, IDbService db)
        {
            _db = db;

            var host = config["Smtp:Host"] ?? throw new InvalidOperationException("Smtp:Host is missing");
            var port = int.TryParse(config["Smtp:Port"], out var p) ? p : 587;
            var user = config["Smtp:Username"];
            var pass = config["Smtp:Password"];
            var enableSsl = bool.TryParse(config["Smtp:Ssl"], out var ssl) ? ssl : true;

            _fromAddress = config["Smtp:From"] ?? throw new InvalidOperationException("Smtp:From is missing");
            _fromName = config["Smtp:FromName"];

            _smtp = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = string.IsNullOrWhiteSpace(user) ? CredentialCache.DefaultNetworkCredentials : new NetworkCredential(user, pass)
            };
        }

        public Task SendAsync(string to, string subject, string body, bool isHtml = true, CancellationToken ct = default)
            => SendAsync(new[] { to }, subject, body, isHtml, ct);

        public async Task SendAsync(IEnumerable<string> to, string subject, string body, bool isHtml = true, CancellationToken ct = default)
        {
            if (to is null) throw new ArgumentNullException(nameof(to));

            foreach (var recipient in to.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                bool success = false;
                string? error = null;

                try
                {
                    using var msg = BuildMessage(recipient, subject, body, isHtml);
#if NET6_0_OR_GREATER
                    await _smtp.SendMailAsync(msg, ct);
#else
                    await _smtp.SendMailAsync(msg);
#endif
                    success = true;
                }
                catch (OperationCanceledException)
                {
                    error = "Canceled";
                    throw;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                finally
                {
                    // лог
                    await _db.LogAsync(new NotificationLog
                    {
                        Channel = "Email",
                        Recipient = recipient,
                        Message = subject,
                        Success = success,
                        Error = error,
                        Created = DateTime.UtcNow
                    }, ct);
                }
            }
        }

        private MailMessage BuildMessage(string to, string subject, string body, bool isHtml)
        {
            var from = string.IsNullOrWhiteSpace(_fromName)
                ? new MailAddress(_fromAddress)
                : new MailAddress(_fromAddress, _fromName, Encoding.UTF8);

            var msg = new MailMessage
            {
                From = from,
                Subject = subject,
                Body = body,
                IsBodyHtml = isHtml,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };

            msg.To.Add(new MailAddress(to));
            return msg;
        }

        private static string BuildMeta(string subject, string body, bool isHtml)
            => $"{{\"subjectLength\":{(subject?.Length ?? 0)},\"bodyLength\":{(body?.Length ?? 0)},\"isHtml\":{(isHtml ? "true" : "false")}}}";
    }

}