using Fwb.Core.Entities;

namespace WbService.Application.Services;

public static class SaleAmounts
{
    public const decimal Production = 550m;
    public const decimal Materials = 500m;
    public const decimal Delivery = 200m;
    public const decimal UnitCost = Production + Materials + Delivery;

    public static bool IsReturn(Sale sale) =>
        sale.FinishedPrice < 0 || sale.ForPay < 0 ||
        sale.SaleId?.StartsWith("R", StringComparison.OrdinalIgnoreCase) == true;

    public static decimal? AverageCheck(IEnumerable<Sale> sales) =>
        sales.Where(sale => !IsReturn(sale) && sale.FinishedPrice > 0)
            .Select(sale => (decimal?)sale.FinishedPrice)
            .Average();
}
