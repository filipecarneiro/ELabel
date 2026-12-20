using SkiaSharp;
using System.Text.RegularExpressions;

namespace ELabel.Extensions
{
    public class OptimizedImage
    {
        public OptimizedImage(string contentType, byte[] content, int width, int height, string? pixelDensity)
        {
            ContentType = contentType;
            Content = content;
            Width = width;
            Height = height;
            PixelDensity = pixelDensity;
        }

        public string ContentType { get; }

        public byte[] Content { get; }

        public int Width { get; }

        public int Height { get; }

        public string? PixelDensity { get; }

        public int BiggerSideLenght
        {
            get
            {
                return Width >= Height ? Width : Height;
            }
        }
    }

    public static class ImageHelper
    {
        /*
         * https://developer.mozilla.org/en-US/docs/Web/HTTP/Basics_of_HTTP/Data_URLs
         */

        public static string ConvertToDataUrl(string mediaType, byte[] data)
        {
            string base64String = Convert.ToBase64String(data);

            return $"data:{mediaType};base64,{base64String}";
        }

        public static byte[]? ConvertFromDataUrl(string dataUrl)
        {
            var r = new Regex(@"^data:([^;]+)*;base64,([a-zA-Z0-9+\/+=]+)*$", RegexOptions.IgnoreCase);
            var match = r.Match(dataUrl);

            if (!match.Success || match.Groups.Count != 3)
            {
                return null;
            }

            //string contentType = match.Groups[1].Value;
            byte[] content = Convert.FromBase64String(match.Groups[2].Value);

            return content;
        }

        public static OptimizedImage? Optimize(byte[] content, int maxWidth = int.MaxValue, int maxHeight = int.MaxValue, string? pixelDensity = null, int quality = 75)
        {
            int width, height;
            bool resize = false;

            SKBitmap bitmap = SKBitmap.Decode(content);

            if (bitmap.IsEmpty)
            {
                bitmap.Dispose();
                return null;
            }

            width = bitmap.Width; height = bitmap.Height;

            if (width > maxWidth)
            {
                double ratio = height / (double)width;
                width = maxWidth;
                height = (int)(width * ratio);
                resize = true;
            }
            if (height > maxHeight)
            {
                double ratio = width / (double)height;
                height = maxHeight;
                width = (int)(height * ratio);
                resize = true;
            }

            if (resize)
            {
                // Mitchell cubic is what SkiaSharp maps the removed SKFilterQuality.High to.
                bitmap = bitmap.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKCubicResampler.Mitchell));
            }

            SKData data = bitmap.Encode(SKEncodedImageFormat.Webp, quality);
            bitmap.Dispose();

            OptimizedImage image = new OptimizedImage("image/webp", data.ToArray(), width, height, pixelDensity);
            data.Dispose();

            return image;
        }

        public static OptimizedImage?[] OptimizedSet(byte[] content, List<(int SideLenght, string PixelDensity)> sizes, int quality)
        {
            List<OptimizedImage?> images = new List<OptimizedImage?>();

            foreach (var size in sizes)
            {
                OptimizedImage? optimizedImage = Optimize(content, size.SideLenght, size.SideLenght, size.PixelDensity, quality);

                if (optimizedImage == null || optimizedImage.BiggerSideLenght != size.SideLenght)
                    continue;

                images.Add(optimizedImage);
            }

            return images.ToArray();
        }

        /// <summary>
        /// Reads the size from the image header; returns null when the bytes are not an image SkiaSharp can decode.
        /// </summary>
        public static int? GetBiggerSideLenght(byte[] content)
        {
            // SKBitmap.Decode throws on unknown formats since SkiaSharp 4; SKCodec.Create returns null instead.
            using SKData data = SKData.CreateCopy(content);
            using SKCodec? codec = SKCodec.Create(data);

            if (codec == null || codec.Info.Width <= 0 || codec.Info.Height <= 0)
            {
                return null;
            }

            return Math.Max(codec.Info.Width, codec.Info.Height);
        }
    }
}
