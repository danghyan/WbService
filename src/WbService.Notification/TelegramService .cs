using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Fwb.Core.Entities;
using Microsoft.Extensions.Configuration;
using WbService.Notification.Interfaces;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace WbService.Notification
{
    public class TelegramService : WbService.Notification.Interfaces.ITelegramService
    {
        private readonly HttpClient _http;
        private readonly string _apiUrl;
        private readonly IDbService _dbService;

        public TelegramService(IConfiguration config, IDbService dbService)
        {
            var token = config["TelegramTokenVisa"]
                        ?? throw new InvalidOperationException("Config key 'TelegramTokenVisa' is missing.");
            _apiUrl = $"https://api.telegram.org/bot{token}";
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(100) };
            _dbService = dbService;
        }

        private async Task EnsureNoWebhookAsync(CancellationToken ct)
        {
            try
            {
                await _http.GetAsync($"{_apiUrl}/deleteWebhook?drop_pending_updates=true", ct);
            }
            catch { /* игнор */ }
        }

        public async Task SendMessageAsync(long chatId, string text, string? parseMode = "HTML",
                                           bool disableWebPreview = true, CancellationToken ct = default)
        {
            var url = $"{_apiUrl}/sendMessage";
            var payload = new
            {
                chat_id = chatId,
                text,
                parse_mode = parseMode,
                disable_web_page_preview = disableWebPreview
            };

            using var resp = await _http.PostAsJsonAsync(url, payload, ct);
            resp.EnsureSuccessStatusCode();
        }

        public async Task SendMessageAsync(IEnumerable<long> chatIds, string text, string? parseMode = "HTML",
                                           bool disableWebPreview = true, CancellationToken ct = default)
        {
            if (chatIds is null) throw new ArgumentNullException(nameof(chatIds));

            var url = $"{_apiUrl}/sendMessage";
            const int batchSize = 25;
            var batch = new List<long>(batchSize);

            foreach (var id in chatIds.Distinct())
            {
                batch.Add(id);
                if (batch.Count < batchSize) continue;

                await SendBatchAsync(batch, url, text, parseMode, disableWebPreview, ct);
                batch.Clear();
                await Task.Delay(200, ct); // лёгкий троттлинг
            }

            if (batch.Count > 0)
                await SendBatchAsync(batch, url, text, parseMode, disableWebPreview, ct);
        }

        private async Task SendBatchAsync(IEnumerable<long> ids, string url, string text, string? parseMode,
                                          bool disableWebPreview, CancellationToken ct)
        {
            var tasks = ids.Select(async chatId =>
            {
                var payload = new
                {
                    chat_id = chatId,
                    text,
                    parse_mode = parseMode,
                    disable_web_page_preview = disableWebPreview
                };

                try
                {
                    using var resp = await _http.PostAsJsonAsync(url, payload, ct);
                    resp.EnsureSuccessStatusCode();

                    await Log(payload.chat_id.ToString(), payload.text);
                }
                catch
                {
                    // не валим всю рассылку
                }
            });

            await Task.WhenAll(tasks);
        }

        public async IAsyncEnumerable<TelegramUpdate> ListenUpdatesAsync(long? startOffset = null,
                                                                         int timeoutSeconds = 50,
                                                                         [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            await EnsureNoWebhookAsync(ct);

            long offset = startOffset ?? -1;

            while (!ct.IsCancellationRequested)
            {
                TelegramUpdatesResponse? res = null;
                try
                {
                    var url = $"{_apiUrl}/getUpdates?offset={(offset + 1)}&timeout={timeoutSeconds}&allowed_updates=%5B%22message%22%5D";
                    res = await _http.GetFromJsonAsync<TelegramUpdatesResponse>(url, ct);
                }
                catch (OperationCanceledException) { yield break; }
                catch
                {
                    await Task.Delay(2000, ct);
                    continue;
                }

                if (res?.result is { Count: > 0 })
                {
                    foreach (var update in res.result)
                    {
                        offset = update.update_id;
                        yield return update;
                    }
                }
            }
        }

        private async Task Log(string recipient, string subject, bool success = true, string? error = null)
        {

            // лог
            await _dbService.LogAsync(new NotificationLog
            {
                Channel = "Tg",
                Recipient = recipient,
                Message = subject,
                Success = success,
                Error = error,
                Created = DateTime.UtcNow
            }, CancellationToken.None);
        }
    }

    // ====== МОДЕЛИ Telegram API ======
    public class TelegramUpdatesResponse
    {
        public bool ok { get; set; }
        public List<TelegramUpdate> result { get; set; } = new();
    }

    public class TelegramUpdate
    {
        public long update_id { get; set; }
        public TelegramMessage? message { get; set; }
    }

    public class TelegramMessage
    {
        public long message_id { get; set; }
        public TelegramChat? chat { get; set; }
        public string? text { get; set; }
    }

    public class TelegramChat
    {
        public long id { get; set; }
        public string? type { get; set; }
        public string? username { get; set; }
        public string? first_name { get; set; }
        public string? last_name { get; set; }
    }
}
