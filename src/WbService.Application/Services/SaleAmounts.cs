using Fwb.Core.Entities;

namespace WbService.Application.Services;

public static class SaleAmounts
{
    public const decimal Production = 550m;
    public const decimal Materials = 500m;
    public const decimal Delivery = 200m;
    public const decimal UnitCost = Production + Materials + Delivery;
    public const decimal TaxRate = 0.06m;
    public const decimal MonthlyService = 5000m;
    public const decimal LowAmount = 1200m;

    public static bool IsReturn(Sale sale) =>
        sale.FinishedPrice < 0 || sale.ForPay < 0 ||
        sale.SaleId?.StartsWith("R", StringComparison.OrdinalIgnoreCase) == true;

    public static decimal Tax(decimal forPay) =>
        Math.Round(Math.Max(0, forPay) * TaxRate, 2, MidpointRounding.AwayFromZero);

    public static decimal? Profit(decimal forPay, bool isReturn) =>
        isReturn || forPay <= 0 ? null : forPay - Tax(forPay) - UnitCost;

    public static PeriodTotals Summarize(IEnumerable<Sale> sales)
    {
        decimal forPay = 0, paidSales = 0;
        int sold = 0, returned = 0;
        foreach (var sale in sales)
        {
            forPay += sale.ForPay;
            if (IsReturn(sale))
            {
                if (sale.ForPay != 0) returned++;
            }
            else if (sale.ForPay > 0)
            {
                sold++;
                paidSales += sale.ForPay;
            }
        }

        return new PeriodTotals(forPay, paidSales, sold, returned);
    }

    public sealed record PeriodTotals(decimal ForPay, decimal PaidSales, int Sold, int Returned)
    {
        public decimal? AverageCheck => Sold == 0 ? null : PaidSales / Sold;
        public int NetUnits => Math.Max(0, Sold - Returned);
        public decimal Tax => SaleAmounts.Tax(ForPay);
        public decimal Profit => ForPay - Tax - NetUnits * UnitCost;
    }
}
