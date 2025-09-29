using System.Runtime.CompilerServices;

namespace WbService.Notification.Interfaces
{
    public interface ITelegramService
    {
        Task SendMessageAsync(long chatId, string text, string? parseMode = "HTML",
                              bool disableWebPreview = true, CancellationToken ct = default);

        Task SendMessageAsync(IEnumerable<long> chatIds, string text, string? parseMode = "HTML",
                              bool disableWebPreview = true, CancellationToken ct = default);

        IAsyncEnumerable<WbService.Notification.TelegramUpdate> ListenUpdatesAsync(long? startOffset = null,
                                                                                   int timeoutSeconds = 50,
                                                                                   CancellationToken ct = default);
    }
}
