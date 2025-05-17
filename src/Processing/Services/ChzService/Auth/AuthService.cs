
// AuthService.cs
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

public class AuthService
{
    private const string OMSID = "f16f7210-ba1d-4214-93ea-a328885385fc";
    private readonly HttpClient client = new HttpClient();

    public async Task<AuthKeyResponse> GetAuthKey()
    {
        var response = await client.GetAsync("https://markirovka.crpt.ru/api/v3/true-api/auth/key");
        response.EnsureSuccessStatusCode();
        string content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<AuthKeyResponse>(content);
    }

    public async Task<string> SignIn(string uuid, string signedData)
    {
        var content = new StringContent(JsonSerializer.Serialize(new { uuid, data = signedData }), Encoding.UTF8, "application/json");
        var response = await client.PostAsync($"https://markirovka.crpt.ru/api/v3/true-api/auth/simpleSignIn/{OMSID}", content);
        string responseText = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(responseText);
        return doc.RootElement.GetProperty("token").GetString();
    }
}
public class AuthKeyResponse
{
    public string uuid { get; set; }
    public string data { get; set; }
}

