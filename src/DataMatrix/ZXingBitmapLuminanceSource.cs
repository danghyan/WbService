using System.Drawing;
using ZXing;
using ZXing.Common;

public class ZXingBitmapLuminanceSource : BaseLuminanceSource
{
    public ZXingBitmapLuminanceSource(Bitmap bitmap)
        : base(bitmap.Width, bitmap.Height)
    {
        var width = bitmap.Width;
        var height = bitmap.Height;

        var pixels = new byte[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var color = bitmap.GetPixel(x, y);
                var luminance = (byte)((color.R + color.G + color.B) / 3);
                pixels[y * width + x] = luminance;
            }
        }

        SetLuminanceData(pixels);
    }

    private ZXingBitmapLuminanceSource(int width, int height, byte[] luminances)
        : base(width, height)
    {
        SetLuminanceData(luminances);
    }

    private void SetLuminanceData(byte[] data)
    {
        // Присваивает данные напрямую во внутренний буфер
        for (int i = 0; i < data.Length; i++)
            base.Matrix[i] = data[i];
    }

    protected override LuminanceSource CreateLuminanceSource(byte[] newLuminances, int width, int height)
    {
        return new ZXingBitmapLuminanceSource(width, height, newLuminances);
    }
}