using ClosedXML.Excel;
using Fwb.Core.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WbService.Application.Interfaces;
using WbService.Application.Models;
using WbService.Infrastructure.Data;

namespace FwbService.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ShipmentCheckController : Controller
    {
        private readonly IBoxItemService _service;
        private readonly IShipmentService _shipmentService;
        private readonly AppDbContext _db;

        public ShipmentCheckController(IBoxItemService boxService, AppDbContext db, IShipmentService shipmentService)
        {
            _service = boxService;
            _db = db;
            _shipmentService = shipmentService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("Get")]
        public async Task<IActionResult> Get([FromQuery] int shipmentId)
        {
            var boxes = await _service.GetBoxesAsync(shipmentId);
            var shipment = await _shipmentService.GetShipment(shipmentId);

            return Ok(new { boxes = boxes, IsDone = shipment.IsDone });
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

        [HttpGet("download-cis-excel")]
        public async Task<IActionResult> DownloadFullCisExcel([FromQuery] int shipmentId)
        {
            // Загружаем все нужные данные через навигационные свойства
            var shipment = await _db.Shipments
                .Where(s => s.Id == shipmentId)
                .Include(s => s.Boxes)
                    .ThenInclude(b => b.Items)
                        .ThenInclude(i => i.ProductSize)
                            .ThenInclude(ps => ps.Product)
                .Include(s => s.Boxes)
                    .ThenInclude(b => b.Items)
                        .ThenInclude(i => i.Dm)
                .FirstOrDefaultAsync();

            if (shipment == null)
                return BadRequest("Отгрузка не найдена.");

            var items = shipment.Boxes
                .SelectMany(b => b.Items)
                .Where(i => i.Dm != null && !string.IsNullOrEmpty(i.Dm.PublicDataMatrix))
                .ToList();

            if (!items.Any())
                return BadRequest("Нет данных для выбранной отгрузки.");

            // Генерация Excel
            using var workbook = new ClosedXML.Excel.XLWorkbook();
            var ws = workbook.Worksheets.Add("Ввод в оборот");

            // Заголовки
            ws.Cell(1, 1).Value = "Код маркировки";
            ws.Cell(1, 2).Value = "Вид разрешительного документа";
            ws.Cell(1, 3).Value = "Код ТН ВЭД";
            ws.Cell(1, 4).Value = "Номер разрешительного документа";
            ws.Cell(1, 4).Value = "Дата разрешительного документа";
            ws.Cell(1, 5).Value = "Дата производства";

            int row = 2;
            foreach (var item in items)
            {
                var ps = item.ProductSize;
                var p = ps?.Product;

                string dataMatrix = item.Dm?.PublicDataMatrix ?? "";
                string gtin = ps?.Gtin ?? "";
                string date = item.Date.ToString("yyyy-MM-dd");

                ws.Cell(row, 1).Value = dataMatrix;
                ws.Cell(row, 3).Value = "6208290000";
                ws.Cell(row, 2).Value = "CONFORMITY_DECLARATION";
                ws.Cell(row, 4).Value = "ЕАЭС N RU Д-RU.РА03.В.90674/25";
                ws.Cell(row, 5).Value = "28.04.2025";
                ws.Cell(row, 6).Value = date;

                if(shipment.IsDone == false)
                    item.Dm.IsPrinted = true;

                row++;
            }

            // Проставляем Shipment.IsDone = true
            shipment.IsDone = true;

            // Сохраняем изменения
            await _db.SaveChangesAsync();

            // Генерация файла
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Seek(0, SeekOrigin.Begin);

            var fileName = $"Поставка_{shipmentId}_{items.First().Date:dd.MM.yyyy}.xlsx";
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);

        }

    }
}
