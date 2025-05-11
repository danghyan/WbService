//using Microsoft.AspNetCore.Http;
//using Microsoft.AspNetCore.Mvc;

//namespace FwbService.Controllers
//{
//    public class MarkController : Controller
//    {
//        // GET: MarkController
//        public ActionResult Index()
//        {
//            return View();
//        }

//        // GET: MarkController/Details/5
//        public ActionResult Details(int id)
//        {
//            return View();
//        }

//        // GET: MarkController/Create
//        public ActionResult Create()
//        {
//            return View();
//        }

//        // POST: MarkController/Create
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public ActionResult Create(IFormCollection collection)
//        {
//            try
//            {
//                return RedirectToAction(nameof(Index));
//            }
//            catch
//            {
//                return View();
//            }
//        }

//        // GET: MarkController/Edit/5
//        public ActionResult Edit(int id)
//        {
//            return View();
//        }

//        // POST: MarkController/Edit/5
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public ActionResult Edit(int id, IFormCollection collection)
//        {
//            try
//            {
//                return RedirectToAction(nameof(Index));
//            }
//            catch
//            {
//                return View();
//            }
//        }

//        // GET: MarkController/Delete/5
//        public ActionResult Delete(int id)
//        {
//            return View();
//        }

//        // POST: MarkController/Delete/5
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public ActionResult Delete(int id, IFormCollection collection)
//        {
//            try
//            {
//                return RedirectToAction(nameof(Index));
//            }
//            catch
//            {
//                return View();
//            }
//        }

//        [HttpPost]
//        public async Task<IActionResult> UploadPdf(IFormFile file)
//        {
//            // Убедимся, что файл существует
//            if (file == null || file.Length == 0)
//                return BadRequest("Файл не был загружен");

//            // Копируем весь файл в MemoryStream для обработки
//            using (var memoryStream = new MemoryStream())
//            {
//                await file.CopyToAsync(memoryStream);
//                memoryStream.Position = 0;

//                try
//                {
//                    // Используем нашу функцию для обработки PDF
//                    //List<string> extractedCodes = DmReader.ExtractDataMatrixCodes(memoryStream);

//                    // Возвращаем результат
//                    return Ok(new
//                    {
//                        FileSize = file.Length,
//                        FoundCodes = extractedCodes,
//                        CodesCount = extractedCodes.Count
//                    });
//                }
//                catch (Exception ex)
//                {
//                    return StatusCode(500, $"Ошибка при обработке файла: {ex.Message}");
//                }
//            }
//        }
//    }
//}
