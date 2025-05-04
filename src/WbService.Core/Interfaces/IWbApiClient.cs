using Fwb.Core.Entities;

namespace Fwb.Core.Interfaces;

public interface IWbApiClient
{
    Task<List<WbProduct>> GetAllProductsAsync(int offset = 0, int limit = 100);
}