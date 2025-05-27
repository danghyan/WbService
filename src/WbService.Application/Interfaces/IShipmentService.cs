using Fwb.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WbService.Application.Interfaces
{
    public interface IShipmentService
    {
        Task<List<ShipmentDto>> GetAllAsync();
        Task<ShipmentDto> GetShipment(int shipmentId);
        Task CreateAsync();
        Task RenameAsync(int id, string name);
        Task DeleteAsync(int id);
    }
}
