using PdfiumViewer;
using ZXing;
using System.Drawing;
using System.Drawing.Imaging;
using ZXing.Common;
using System.IO;
using Aspose.BarCode;
using Aspose.BarCode.BarCodeRecognition;
using SkiaSharp;
using ZXing.SkiaSharp;
using Dynamsoft.Barcode;

namespace DataMatrix;

public static class DmReader
{
    public static List<string> ExtractDataMatrixCodes(Stream pdfStream)
    {
        var codes = new List<string>();
        
        // Создаем копию потока в памяти, чтобы оригинальный поток не закрылся
        MemoryStream pdfMemoryStream = new MemoryStream();
        pdfStream.CopyTo(pdfMemoryStream);
        pdfMemoryStream.Position = 0;
        
        // Теперь используем копию потока для всех операций
        using (var doc = PdfDocument.Load(pdfMemoryStream))
        {
            for (int i = 0; i < doc.PageCount; i++)
            {
                using var pageBitmap = (Bitmap)doc.Render(i, 4960, 7016, 600, 600, PdfRenderFlags.ForPrinting);

                // Сохраняем для отладки, можно убрать
                pageBitmap.Save($"page_{i}.png", ImageFormat.Png);

                using var ms = new MemoryStream();
                pageBitmap.Save(ms, ImageFormat.Png);
                ms.Position = 0;

                DecodeDataMatrix(ms.ToArray());

            }
        }
        
        // Закрываем и очищаем нашу копию потока
        pdfMemoryStream.Dispose();
        
        return codes.Distinct().ToList();
    }
    
    public static string? DecodeDataMatrix(byte[] imageBytes)
    {
        using var skBitmap = SKBitmap.Decode(imageBytes);
        var reader = new BarcodeReader
        {
            AutoRotate = true,
            TryInverted = true,
            Options = new DecodingOptions
            {
                TryHarder = true,
                TryInverted = true // помогает при светлых кодах
            }
        };

        using var original = SKBitmap.Decode(imageBytes);
        
        // Увеличим ×3
        int scale = 3;
        using var scaled = new SKBitmap(original.Width * scale, original.Height * scale);
        using var canvas = new SKCanvas(scaled);
        canvas.Scale(scale);
        canvas.DrawBitmap(original, 0, 0);
        canvas.Flush();
        
        var result = reader.Decode(scaled);
        return result?.Text;
        
        
        BarcodeReader.InitLicense("ВСТАВЬ_СЮДА_СВОЙ_ЛИЦЕНЗИОННЫЙ_КЛЮЧ");
    }
}