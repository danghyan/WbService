
// TokenService.cs
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

public class TokenService
{
    private readonly AuthService _authService;
    private readonly CryptoProSigner _signer;
    private const string TokenCacheFile = "token.cache";

    public TokenService(AuthService authService, CryptoProSigner signer)
    {
        _authService = authService;
        _signer = signer;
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
                    Console.WriteLine("✅ Используется сохранённый токен");
                    return cached.token;
                }
            }
            catch
            {
                Console.WriteLine("⚠️ Ошибка при чтении токена. Перезапрашиваем.");
            }
        }


        var authKeyData = await _authService.GetAuthKey();
        string signedData = _signer.CreateSignature(authKeyData.data, false);

        string newToken = await signInFunc(authKeyData.uuid, signedData);
        var newCached = new CachedToken { token = newToken, timestamp = DateTime.Now };
        string newJson = JsonSerializer.Serialize(newCached);
        await File.WriteAllTextAsync(TokenCacheFile, newJson);
        Console.WriteLine("💾 Новый токен сохранён в файл");
        return newToken;
    }
}

public class CachedToken
{
    public string token { get; set; }
    public DateTime timestamp { get; set; }
}