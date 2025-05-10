using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WbService.Application.Models;

namespace WbService.Application.Interfaces
{
    public interface IBoxItemService
    {
        Task<List<BoxDto>> GetBoxesAsync(int shipmentId);
        Task<string?> CreateBoxAsync(int shipmentId, string boxName);
        Task<string?> AddItemAsync(int shipmentId, int boxId, string barCode, string dataMatrix);
        Task DeleteBoxAsync(int shipmentId, int boxId);
        Task DeleteItemAsync(int shipmentId, int boxId, string dataMatrix);
    }
}
