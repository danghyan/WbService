using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using WbService.Infrastructure.Data;

public class TelegramService
{
    private readonly AppDbContext _db;
    private readonly HttpClient _http;
    private readonly string _token;
    private readonly string _apiUrl;

    public TelegramService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _token = config["TelegramToken"].ToString();
        _apiUrl = $"https://api.telegram.org/bot{_token}";
        _http = new HttpClient();
    }

    public async Task ListenForNewUsersAsync(CancellationToken cancellationToken)
    {
        long offset = -1;

        while (!cancellationToken.IsCancellationRequested)
        {
            var res = await _http.GetFromJsonAsync<TelegramUpdatesResponse>($"{_apiUrl}/getUpdates?offset={offset + 1}");
            if (res?.result != null)
            {
                foreach (var update in res.result)
                {
                    offset = update.update_id;
                    var chatId = update.message.chat.id;

                    if (!await _db.Subscribers.AnyAsync(s => s.ChatId == chatId, cancellationToken))
                    {
                        _db.Subscribers.Add(new Fwb.Core.Entities.Subscriber { ChatId = chatId });
                        await _db.SaveChangesAsync(cancellationToken);
                    }

                    // Ответить пользователю
                    await SendMessageAsync(chatId, "Вы подписаны на уведомления о продажах ниже минимальной цены.");
                }
            }

            await Task.Delay(2000, cancellationToken);
        }
    }

    public async Task SendMessageAsync(long chatId, string text)
    {
        var url = $"{_apiUrl}/sendMessage";
        var payload = new { chat_id = chatId, text = text };
        await _http.PostAsJsonAsync(url, payload);
    }

    public async Task BroadcastAsync(string text)
    {
        var subscribers = await _db.Subscribers.Select(s => s.ChatId).ToListAsync();
        foreach (var chatId in subscribers)
        {
            await SendMessageAsync(chatId, text);
        }
    }
}

// Telegram API модель
public class TelegramUpdatesResponse
{
    public List<TelegramUpdate> result { get; set; } = new();
}

public class TelegramUpdate
{
    public long update_id { get; set; }
    public TelegramMessage message { get; set; }
}

public class TelegramMessage
{
    public TelegramChat chat { get; set; }
}

public class TelegramChat
{
    public long id { get; set; }
}
