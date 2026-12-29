namespace SmartKeychain.Mobile.Services;

using SmartKeychain.Core.Services;
using SmartKeychain.Mobile.Models;

#if ANDROID
using Android.Graphics;
using Android.Media;
#endif

// Mengubah file foto dari galeri / kamera menjadi bitmap OLED 128x64 (1-bit MSB-first, 1024 byte).
public static class OledImageConverter
{
    public const int Width = ProtocolFormatter.ImageWidth;
    public const int Height = ProtocolFormatter.ImageHeight;

    public static async Task<byte[]> LoadSourceBytesAsync(FileResult file)
    {
        ArgumentNullException.ThrowIfNull(file);
        await using System.IO.Stream stream = await file.OpenReadAsync().ConfigureAwait(false);
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms).ConfigureAwait(false);
        return ms.ToArray();
    }

    public static byte[] ConvertToOledBitmap(
        byte[] sourceBytes,
        OledDitherMode ditherMode,
        int threshold = 128,
        bool invert = false,
        bool cropToFill = true)
    {
        ArgumentNullException.ThrowIfNull(sourceBytes);
        byte[] gray = DecodeToGrayscale128x64(sourceBytes, cropToFill);
        return EncodeGrayscaleTo1Bit(gray, ditherMode, threshold, invert);
    }

    public static byte[] EncodeGrayscaleTo1Bit(
        byte[] gray128x64,
        OledDitherMode ditherMode,
        int threshold = 128,
        bool invert = false)
    {
        if (gray128x64.Length != Width * Height)
        {
            throw new ArgumentException($"Array grayscale harus {Width * Height} byte.", nameof(gray128x64));
        }

        double[] work = new double[Width * Height];
        for (int i = 0; i < gray128x64.Length; i++)
        {
            work[i] = gray128x64[i];
        }

        byte[] output = new byte[ProtocolFormatter.ImageByteLength];
        int clampedThreshold = Math.Clamp(threshold, 20, 235);

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int idx = y * Width + x;
                double oldPixel = work[idx];
                bool isLit = oldPixel >= clampedThreshold;

                if (ditherMode == OledDitherMode.FloydSteinberg)
                {
                    double newPixel = isLit ? 255.0 : 0.0;
                    double err = oldPixel - newPixel;
                    if (x + 1 < Width) work[idx + 1] += err * (7.0 / 16.0);
                    if (y + 1 < Height)
                    {
                        if (x > 0) work[idx + Width - 1] += err * (3.0 / 16.0);
                        work[idx + Width] += err * (5.0 / 16.0);
                        if (x + 1 < Width) work[idx + Width + 1] += err * (1.0 / 16.0);
                    }
                }

                if (invert)
                {
                    isLit = !isLit;
                }

                if (isLit)
                {
                    int byteIndex = y * (Width / 8) + (x / 8);
                    output[byteIndex] |= (byte)(0x80 >> (x & 7));
                }
            }
        }

        return output;
    }

    private static byte[] DecodeToGrayscale128x64(byte[] sourceBytes, bool cropToFill)
    {
#if ANDROID
        var boundsOpts = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeByteArray(sourceBytes, 0, sourceBytes.Length, boundsOpts);

        int sampleSize = 1;
        while (boundsOpts.OutWidth / sampleSize > 512 || boundsOpts.OutHeight / sampleSize > 512)
        {
            sampleSize *= 2;
        }

        var decodeOpts = new BitmapFactory.Options { InSampleSize = sampleSize };
        using Bitmap? decoded = BitmapFactory.DecodeByteArray(sourceBytes, 0, sourceBytes.Length, decodeOpts);
        if (decoded is null)
        {
            throw new InvalidOperationException("Gagal membaca format gambar.");
        }

        int rotationDegrees = ReadExifRotationDegrees(sourceBytes);
        Bitmap? rotated = rotationDegrees != 0 ? RotateBitmap(decoded, rotationDegrees) : null;
        Bitmap oriented = rotated ?? decoded;

        try
        {
            using Bitmap target = Bitmap.CreateBitmap(Width, Height, Bitmap.Config.Argb8888!)!;
            using var canvas = new Canvas(target);
            canvas.DrawColor(Android.Graphics.Color.Black);

            float scaleX = (float)Width / oriented.Width;
            float scaleY = (float)Height / oriented.Height;
            float scale = cropToFill ? Math.Max(scaleX, scaleY) : Math.Min(scaleX, scaleY);

            float drawW = oriented.Width * scale;
            float drawH = oriented.Height * scale;
            float left = (Width - drawW) / 2f;
            float top = (Height - drawH) / 2f;

            using var paint = new Paint { FilterBitmap = true, AntiAlias = true };
            var destRect = new RectF(left, top, left + drawW, top + drawH);
            canvas.DrawBitmap(oriented, null, destRect, paint);

            int[] pixels = new int[Width * Height];
            target.GetPixels(pixels, 0, Width, 0, 0, Width, Height);

            byte[] gray = new byte[Width * Height];
            for (int i = 0; i < pixels.Length; i++)
            {
                int argb = pixels[i];
                int r = (argb >> 16) & 0xFF;
                int g = (argb >> 8) & 0xFF;
                int b = argb & 0xFF;
                gray[i] = (byte)Math.Clamp((int)(0.299 * r + 0.587 * g + 0.114 * b), 0, 255);
            }

            return gray;
        }
        finally
        {
            rotated?.Dispose();
        }
#else
        throw new PlatformNotSupportedException("Konversi gambar saat ini mendukung Android.");
#endif
    }

#if ANDROID
    private static int ReadExifRotationDegrees(byte[] sourceBytes)
    {
        try
        {
            using var ms = new MemoryStream(sourceBytes);
            using var exif = new ExifInterface(ms);
            int orientation = exif.GetAttributeInt(ExifInterface.TagOrientation, (int)Orientation.Normal);
            return orientation switch
            {
                (int)Orientation.Rotate90 => 90,
                (int)Orientation.Rotate180 => 180,
                (int)Orientation.Rotate270 => 270,
                _ => 0
            };
        }
        catch
        {
            return 0;
        }
    }

    private static Bitmap RotateBitmap(Bitmap source, int degrees)
    {
        using var matrix = new Matrix();
        matrix.PostRotate(degrees);
        return Bitmap.CreateBitmap(source, 0, 0, source.Width, source.Height, matrix, true)!;
    }
#endif
}
