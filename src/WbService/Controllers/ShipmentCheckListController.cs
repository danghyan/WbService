using Fwb.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WbService.Application.Interfaces;
using WbService.Application.Services;

namespace FwbService.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class ShipmentCheckListController : Controller
    {
        private readonly IShipmentService _shipmentService;

        public IActionResult Index()
        {
            return View();
        }

        public ShipmentCheckListController(IShipmentService shipmentService)
        {
            _shipmentService = shipmentService;
        }

        [HttpGet("Get")]
        public async Task<ActionResult<List<ShipmentDto>>> Get()
        {
            var shipments = await _shipmentService.GetAllAsync();
            return Ok(shipments);
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create()
        {
            await _shipmentService.CreateAsync();
            return Ok();
        }

        [HttpPut("Rename")]
        public async Task<IActionResult> Rename([FromQuery] int id, [FromQuery] string name)
        {
            await _shipmentService.RenameAsync(id, name);
            return Ok();
        }

        [HttpDelete("Delete")]
        public async Task<IActionResult> Delete([FromQuery] int id)
        {
            await _shipmentService.DeleteAsync(id);
            return Ok();
        }
    }
}
