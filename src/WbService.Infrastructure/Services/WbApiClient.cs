using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Fwb.Core.Entities;
using Fwb.Core.Interfaces;

namespace WbService.Infrastructure.Services;

public class WbApiClient : IWbApiClient
{
    private readonly HttpClient _client;
    private readonly HttpClient _statisticsClient;

    public WbApiClient(string token)
    {
        _client = new HttpClient
        {
            BaseAddress = new Uri("https://content-api.wildberries.ru/")
        };
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        _statisticsClient = new HttpClient
        {
            BaseAddress = new Uri("https://statistics-api.wildberries.ru/")
        };
        _statisticsClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<List<Product>> GetAllProductsAsync(int offset = 0, int limit = 100)
    {
        var requestBody = "{\r\n          \"settings\": {                      \r\n            \"cursor\": {\r\n              \"limit\": 100\r\n            },\r\n            \"filter\": {\r\n              \"withPhoto\": -1\r\n            }\r\n          }\r\n        }";

        var content = new StringContent(requestBody);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var response = await _client.PostAsync("content/v2/get/cards/list", content);
        response.EnsureSuccessStatusCode();

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Ошибка Wildberries API: {response.StatusCode}\n{error}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(responseContent);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        var result = new List<Product>();

        var cards = json.RootElement.GetProperty("cards");
        foreach (var item in cards.EnumerateArray())
        {
            var product = new Product
            {
                NmId = item.GetProperty("nmID").GetInt64(),
                VendorCode = item.GetProperty("vendorCode").GetString(),
                Title = item.GetProperty("title").GetString(),
                Brand = item.GetProperty("brand").GetString(),
                Photo = item.TryGetProperty("photos", out var photosElem) && photosElem.ValueKind == JsonValueKind.Array
                        ? photosElem.EnumerateArray().FirstOrDefault().GetProperty("tm").GetString()
                        : null,
                Quantity = 0,
                Price = 0,
                Sizes = new List<ProductSize>()
            };
            if (item.TryGetProperty("sizes", out var sizesElem) && sizesElem.ValueKind == JsonValueKind.Array)
            {
                foreach (var sizeElem in sizesElem.EnumerateArray())
                {
                    var skus = sizeElem.GetProperty("skus").EnumerateArray().Select(s => s.GetString()).ToList();

                    foreach (var sku in skus)
                    {
                        product.Sizes.Add(new ProductSize
                        {
                            ChrtID = sizeElem.GetProperty("chrtID").GetInt64(),
                            TechSize = sizeElem.GetProperty("techSize").GetString(),
                            WbSize = sizeElem.GetProperty("wbSize").GetString(),
                            Sku = sku
                        });
                    }
                }
            }

            result.Add(product);
        }


        if (result == null || result.Count == 0)
            throw new Exception("no respones");
        
        return result.ToList();
    }


    public async Task<List<Sale>> GetSalesAsync()
    {
        var dateFrom = DateTime.UtcNow.AddDays(-3);
        var url = $"api/v1/supplier/sales?dateFrom={dateFrom:yyyy-MM-ddTHH:mm:ss}";
        var response = await _statisticsClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<List<Sale>>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        return result ?? new List<Sale>();
    }

    public async Task<List<Order>> GetOrdersAsync()
    {
        var dateFrom = DateTime.UtcNow.AddDays(-3);
        var url = $"api/v1/supplier/orders?dateFrom={dateFrom:yyyy-MM-ddTHH:mm:ss}&flag=0";
        var response = await _statisticsClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<List<Order>>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        return result ?? new List<Order>();
    }
}