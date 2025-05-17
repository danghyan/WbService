using Microsoft.AspNetCore.Mvc;
using WbService.Application.Interfaces;
using WbService.Application.Models;

namespace FwbService.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ShipmentCheckController : Controller
    {
        private readonly IBoxItemService _service;

        public ShipmentCheckController(IBoxItemService boxService)
        {
            _service = boxService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("Get")]
        public async Task<IActionResult> Get([FromQuery] int shipmentId)
        {
            var boxes = await _service.GetBoxesAsync(shipmentId);
            return Ok(boxes);
        }

        [HttpPost("Add")]
        public async Task<IActionResult> Add([FromQuery] int shipmentId, [FromQuery] int boxId, [FromBody] ItemDto dto)
        {
            // Используем один и тот же код как barCode и dataMatrix
            var code = dto.DataMatrix?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest(new { error = "DataMatrix не задан" });

            var error = await _service.AddItemAsync(shipmentId, boxId, code);
            if (error != null)
                return BadRequest(new { error });

            return Ok();
        }

        [HttpPost("CreateBox")]
        public async Task<IActionResult> CreateBox([FromQuery] int shipmentId, [FromQuery] string name)
        {
            var error = await _service.CreateBoxAsync(shipmentId, name);
            if (error != null)
                return BadRequest(new { error });

            return Ok();
        }

        [HttpDelete("DeleteBox")]
        public async Task<IActionResult> DeleteBox([FromQuery] int shipmentId, [FromQuery] int boxId)
        {
            await _service.DeleteBoxAsync(shipmentId, boxId);
            return Ok();
        }

        [HttpDelete("DeleteCode")]
        public async Task<IActionResult> DeleteCode([FromQuery] int shipmentId, [FromQuery] int boxId, [FromQuery] string code)
        {
            await _service.DeleteItemAsync(shipmentId, boxId, code);
            return Ok();
        }
    }
}
