using System.Drawing;
using System.Drawing.Imaging;
using PdfiumViewer;

namespace DataMatrix;

using System.Diagnostics;
using System.IO;

public static class GhostscriptCrossPlatform
{
    public static Bitmap ConvertPdfPageToBitmap(Stream pdfStream, int pageNumber = 0, int dpi = 600)
    {
        if (pdfStream == null)
            throw new ArgumentNullException(nameof(pdfStream));

        // Create PDF document from stream
        using (var pdfDocument = PdfiumViewer.PdfDocument.Load(pdfStream))
        {
            // Check if page number is valid
            if (pageNumber < 0 || pageNumber >= pdfDocument.PageCount)
                throw new ArgumentOutOfRangeException(nameof(pageNumber),
                    $"Page number must be between 0 and {pdfDocument.PageCount - 1}");

            // Get page size
            var pageSize = pdfDocument.PageSizes[pageNumber];

            // Calculate size based on DPI
            var scale = dpi / 72.0f; // PDF uses 72 DPI as default
            var width = (int) (pageSize.Width * scale);
            var height = (int) (pageSize.Height * scale);

            // Render the page to a bitmap
            using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                // Set resolution for the bitmap
                bitmap.SetResolution(dpi, dpi);

                // Render the page to the bitmap
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    // Set rendering quality
                    graphics.Clear(Color.White);
                    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

                    // Render the PDF page
                    var pdfBitmap = pdfDocument.Render(pageNumber, width, height, dpi, dpi, PdfRenderFlags.Annotations);
                    graphics.DrawImage(pdfBitmap, 0, 0);

                    // Clean up
                    pdfBitmap.Dispose();
                }

                // Create a copy of the bitmap to return
                return new Bitmap(bitmap);
            }
        }
    }
}
