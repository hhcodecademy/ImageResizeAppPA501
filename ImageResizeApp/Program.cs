using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace ImageResizeApp
{
    internal class Program
    {
     
        static void Main(string[] args)
        {
            Console.WriteLine("Hello, World!");
            string imagePath = "C:\\images\\from";
            //start stop watch
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            ReadImageParalel(imagePath);
            stopwatch.Stop();
            Console.WriteLine($"Time taken: {stopwatch.ElapsedMilliseconds} ms");
        }

        static void ReadImageSenkron(string path)
        {
            int smallWidth = 640, smallHeight = 480;
            int mediumWidth = 1280, mediumHeight = 720;
            int largeWidth = 1920, largeHeight = 1080;

            // Implementation for reading an image from the specified path
            Console.WriteLine($"Reading image from: {path}");

            // If a directory is provided, resize all images inside it.
            if (Directory.Exists(path))
            {
                var extensions = new[] { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff" };
                var files = Directory.EnumerateFiles(path, "*.*", SearchOption.TopDirectoryOnly);
                foreach (var file in files)
                {
                    if (Array.IndexOf(extensions, Path.GetExtension(file).ToLowerInvariant()) >= 0)
                    {


                        ResizeImage(file, smallWidth, smallHeight, ImageFolder.Small);
                        ResizeImage(file, mediumWidth, mediumHeight, ImageFolder.Medium);
                        ResizeImage(file, largeWidth, largeHeight, ImageFolder.Large);
                    }
                }
            }
            else
            {
                // Treat path as a single file
                ResizeImage(path, 800, 600, ImageFolder.Large);
            }
        }

        static void ReadImageParalel(string path)
        {
            int smallWidth = 640, smallHeight = 480;
            int mediumWidth = 1280, mediumHeight = 720;
            int largeWidth = 1920, largeHeight = 1080;

            Console.WriteLine($"Reading images from: {path}");


            var extensions = new[] { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff" };

            var files = Directory
                .EnumerateFiles(path, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();

            Parallel.ForEach(files, file =>
            {
                ResizeImage(file, smallWidth, smallHeight, ImageFolder.Small);
                ResizeImage(file, mediumWidth, mediumHeight, ImageFolder.Medium);
                ResizeImage(file, largeWidth, largeHeight, ImageFolder.Large);
            });
        }


        public static void ResizeImage(string imagePath, int width, int height, ImageFolder imageSize)
        {
            Console.WriteLine($"Resizing image at {imagePath} to {width}x{height}");

            if (!File.Exists(imagePath))
            {
                Console.WriteLine($"File not found: {imagePath}");
                return;
            }

            // System.Drawing.Common (GDI+) is supported on Windows. Fail fast on other platforms.
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Console.WriteLine("System.Drawing-based resizing is only supported on Windows in this implementation. Use a cross-platform library (e.g., SixLabors.ImageSharp) for other OSes.");
                return;
            }

            try
            {
                using var srcImage = Image.FromFile(imagePath);

                // Calculate target size while preserving aspect ratio
                double ratio = Math.Min((double)width / srcImage.Width, (double)height / srcImage.Height);
                int targetWidth = Math.Max(1, (int)Math.Round(srcImage.Width * ratio));
                int targetHeight = Math.Max(1, (int)Math.Round(srcImage.Height * ratio));

                using var destBitmap = new Bitmap(targetWidth, targetHeight);
                destBitmap.SetResolution(srcImage.HorizontalResolution, srcImage.VerticalResolution);

                using (var g = Graphics.FromImage(destBitmap))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    var destRect = new Rectangle(0, 0, targetWidth, targetHeight);
                    g.DrawImage(srcImage, destRect, 0, 0, srcImage.Width, srcImage.Height, GraphicsUnit.Pixel);
                }

                // Determine output path and image format
                string ext = Path.GetExtension(imagePath).ToLowerInvariant();
                ImageFormat format = ext switch
                {
                    ".jpg" or ".jpeg" => ImageFormat.Jpeg,
                    ".png" => ImageFormat.Png,
                    ".gif" => ImageFormat.Gif,
                    ".bmp" => ImageFormat.Bmp,
                    ".tiff" or ".tif" => ImageFormat.Tiff,
                    _ => ImageFormat.Png
                };

                string dir = "C:\\images\\to";
                string fullDir = Path.Combine(dir, imageSize.ToString());
                string name = Path.GetFileNameWithoutExtension(imagePath);
                string outExt = ext == string.Empty ? ".png" : ext;
                string outputPath = Path.Combine(fullDir, $"{name}{outExt}");

                // Save with encoder (set quality for JPEG)
                if (format.Equals(ImageFormat.Jpeg))
                {
                    var jpgCodec = GetEncoder(ImageFormat.Jpeg);
                    var encoderParams = new EncoderParameters(1);
                    encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, 90L);
                    destBitmap.Save(outputPath, jpgCodec, encoderParams);
                }
                else
                {
                    destBitmap.Save(outputPath, format);
                }

                Console.WriteLine($"Resized image saved to: {outputPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error resizing image '{imagePath}': {ex.Message}");
            }
        }

        private static ImageCodecInfo? GetEncoder(ImageFormat format)
        {
            var codecs = ImageCodecInfo.GetImageEncoders();
            foreach (var codec in codecs)
            {
                if (codec.FormatID == format.Guid)
                    return codec;
            }
            return null;
        }
    }
    public enum ImageFolder
    {
        Small,
        Medium,
        Large
    }
}
