using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Fwb.Core.Entities;
using Fwb.Core.Interfaces;

namespace WbService.Infrastructure.Services;

public class WbApiClient : IWbApiClient
{
    private readonly HttpClient _client;

    public WbApiClient(string token)
    {
        _client = new HttpClient
        {
            BaseAddress = new Uri("https://content-api.wildberries.ru/")
        };
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<List<WbProduct>> GetAllProductsAsync(int offset = 0, int limit = 100)
    {
        var requestBody = new
        {
            limit,
            offset,
            filter = new {}
        };

        var content = new StringContent(JsonSerializer.Serialize(requestBody));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var response = await _client.PostAsync("content/v2/get/cards/list", content);
        response.EnsureSuccessStatusCode();

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Ошибка Wildberries API: {response.StatusCode}\n{error}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(responseContent);

        var result = json.RootElement.GetProperty("cards").Deserialize<List<WbProduct>>();

        if (result == null || result.Count == 0)
            throw new Exception("no respones");
        
        return result.ToList();
    }

}