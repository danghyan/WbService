using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

public class TokenService
{
    private readonly AuthService _authService;
    private readonly CryptoProSigner _signer;
    private readonly ILogger<TokenService> _logger;
    private const string TokenCacheFile = "token.cache";

    public TokenService(AuthService authService, CryptoProSigner signer, ILogger<TokenService> logger)
    {
        _authService = authService;
        _signer = signer;
        _logger = logger;
    }

    public async Task<string> GetOrRefreshToken(Func<string, string, Task<string>> signInFunc)
    {
        if (File.Exists(TokenCacheFile))
        {
            try
            {
                string json = await File.ReadAllTextAsync(TokenCacheFile);
                var cached = JsonSerializer.Deserialize<CachedToken>(json);

                if (cached != null && (DateTime.Now - cached.timestamp).TotalHours < 10)
                {
                    _logger.LogInformation("✅ Используется сохранённый токен из кэша. Время: {Time}", cached.timestamp);
                    return cached.token;
                }

                _logger.LogInformation("⏰ Токен устарел. Запрашиваем новый.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ Ошибка при чтении токена из файла. Запрашиваем новый.");
            }
        }
        else
        {
            _logger.LogInformation("📂 Файл с токеном не найден. Запрашиваем новый.");
        }

        var authKeyData = await _authService.GetAuthKey();
        _logger.LogInformation("🔐 Получен authKey. UUID: {UUID}", authKeyData.uuid);

        string signedData = _signer.CreateSignature(authKeyData.data, false);

        string newToken = await signInFunc(authKeyData.uuid, signedData);
        var newCached = new CachedToken { token = newToken, timestamp = DateTime.Now };
        string newJson = JsonSerializer.Serialize(newCached);

        await File.WriteAllTextAsync(TokenCacheFile, newJson);
        _logger.LogInformation("💾 Новый токен сохранён в {Path}", Path.GetFullPath(TokenCacheFile));

        return newToken;
    }
}

public class CachedToken
{
    public string token { get; set; }
    public DateTime timestamp { get; set; }
}
