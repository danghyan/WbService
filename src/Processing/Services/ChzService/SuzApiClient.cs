
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text;
using WbService.Infrastructure.Data;
using Fwb.Core.Entities;

public class SuzApiClient
{
    private readonly AppDbContext _db;
    private readonly CryptoProSigner _signer;
    private readonly HttpClient _http;

    public SuzApiClient(AppDbContext db, CryptoProSigner signer)
    {
        _db = db;
        _signer = signer;
        _http = new HttpClient();
    }

    public async Task<string> ProcessRequestsAsync(string token)
    {
        var requests = await _db.DmRequests
    .Where(x => x.Status == 0)
    .Take(10)
    .ToListAsync();

        if (!requests.Any()) return "Нет необработанных заявок";

        // Группируем одинаковые GTIN и считаем сумму quantity
        var groupedProducts = requests
            .GroupBy(x => x.Gtin)
            .Select(g => new
            {
                Gtin = g.Key,
                Quantity = g.Sum(x => x.Quantity)
            })
            .ToList();

        var payload = new
        {
            productGroup = "lp",
            omsId = "4e6a6437-ba1b-40f0-8ce1-da0f0dc4fd4f",
            products = groupedProducts.Select(x => new
            {
                gtin = x.Gtin,
                quantity = x.Quantity,
                serialNumberType = "OPERATOR",
                templateId = 10,
                cisType = "UNIT"
            }).ToArray(),
            attributes = new
            {
                contactPerson = "Дангян Г.Г.",
                releaseMethodType = "PRODUCTION",
                createMethodType = "SELF_MADE"
            }
        };

        var json = JsonSerializer.Serialize(payload);
        var signature = _signer.CreateSignature(json, true);

        var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://suzgrid.crpt.ru/api/v3/order?omsId=4e6a6437-ba1b-40f0-8ce1-da0f0dc4fd4f")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("clientToken", token);
        request.Headers.Add("X-Signature", signature);

        var response = await _http.SendAsync(request);
        var result = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception($"Order Error: {result}");

        var parsed = JsonDocument.Parse(result);
        var orderId = parsed.RootElement.GetProperty("orderId").GetGuid();

        var dmOrder = new DmOrder
        {
            OrderId = orderId,
            Quantity = requests.Sum(x => x.Quantity),
            Status = 0,
            Created = DateTime.UtcNow
        };
        _db.DmOrders.Add(dmOrder);

        // Обновляем статус заявок и создаём Dm
        foreach (var req in requests)
        {
            req.Status = 1;
            req.OrderId = orderId;

            for (int i = 0; i < req.Quantity; i++)
            {
                _db.Dms.Add(new Dm
                {
                    Gtin = req.Gtin,
                    OrderId = orderId,
                    Status = 0,
                    Created = DateTime.UtcNow
                });
            }
        }

        await _db.SaveChangesAsync();
        return result;

    }

    public async Task FetchAndSaveDataMatrixCodesAsync(string token)
    {
        var orders = await _db.DmOrders
            .Where(x => x.Status == 0)
            .ToListAsync();

        foreach (var order in orders)
        {
            var requests = await _db.DmRequests
                .Where(r => r.OrderId == order.OrderId)
                .ToListAsync();

            foreach (var reqEntry in requests)
            {
                var gtin = reqEntry.Gtin;
                var quantity = reqEntry.Quantity;

                var url = $"https://suzgrid.crpt.ru/api/v3/codes?omsId=4e6a6437-ba1b-40f0-8ce1-da0f0dc4fd4f&orderId={order.OrderId}&quantity={quantity}&gtin={gtin}";
                var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Add("clientToken", token);

                var response = await _http.SendAsync(req);
                var result = await response.Content.ReadAsStringAsync();

                if (result.Contains("EXHAUSTED"))
                {
                    order.Status = 2;
                    await _db.SaveChangesAsync();
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                    throw new Exception($"Codes Error: {result}");

                var parsed = JsonDocument.Parse(result);
                var codes = parsed.RootElement.GetProperty("codes")
                    .EnumerateArray()
                    .Select(x => x.GetString())
                    .ToList();

                var dms = await _db.Dms
                    .Where(d => d.OrderId == order.OrderId && d.Gtin == gtin && d.Status == 0)
                    .OrderBy(d => d.Id)
                    .Take(codes.Count)
                    .ToListAsync();

                for (int i = 0; i < codes.Count && i < dms.Count; i++)
                {
                    dms[i].DataMatrix = codes[i];
                    dms[i].Status = 1;
                }

                await _db.SaveChangesAsync();
            }

            order.Status = 2;
            await _db.SaveChangesAsync();

        }
    }

    public async Task UpdateOrderStatusesAsync(string token)
    {
        var url = "https://suzgrid.crpt.ru/api/v3/order/list?omsId=4e6a6437-ba1b-40f0-8ce1-da0f0dc4fd4f";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("clientToken", token);

        var response = await _http.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"Ошибка обновления статусов заказов: {content}");
            return;
        }

        var json = JsonDocument.Parse(content);
        var orders = json.RootElement.GetProperty("orderInfos").EnumerateArray();

        foreach (var item in orders)
        {
            if (item.TryGetProperty("orderId", out var idProp) && Guid.TryParse(idProp.GetString(), out var orderId))
            {
                var order = await _db.DmOrders.FirstOrDefaultAsync(x => x.OrderId == orderId);
                if (order != null && item.TryGetProperty("orderStatus", out var statusProp))
                {
                    var statusStr = statusProp.GetString();
                    order.Status = statusStr switch
                    {
                        "READY" => 1,
                        "DECLINED" => -1,
                        _ => order.Status
                    };
                }
            }
        }

        await _db.SaveChangesAsync();
    }
}
