using Fwb.Core.Entities;

namespace Fwb.Core.Interfaces;

public interface IWbApiClient
{
    Task<List<Product>> GetAllProductsAsync(int offset = 0, int limit = 100);

    Task<List<Sale>> GetSalesAsync();

    Task<List<Order>> GetOrdersAsync();
}