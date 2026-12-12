using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShoeShop.Helpers
{
    public static class ImageFiles
    {
        public static string ImageDirectory => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");

        public static BitmapImage LoadPhoto(string name)
        {
            foreach (var file in new[] { name, "picture.png" })
            {
                if (string.IsNullOrWhiteSpace(file)) continue;
                try
                {
                    var path = Path.Combine(ImageDirectory, Path.GetFileName(file));
                    if (!File.Exists(path)) continue;
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri(path);
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
            }
            return null;
        }

        public static string SavePhoto(string source)
        {
            Directory.CreateDirectory(ImageDirectory);
            var file = Guid.NewGuid().ToString("N") + ".png";
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(source);
            bitmap.EndInit();
            double scale = Math.Min(1, Math.Min(300.0 / bitmap.PixelWidth, 200.0 / bitmap.PixelHeight));
            BitmapSource resized = scale < 1 ? new TransformedBitmap(bitmap, new ScaleTransform(scale, scale)) : (BitmapSource)bitmap;
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(resized));
            using (var stream = File.Create(Path.Combine(ImageDirectory, file))) encoder.Save(stream);
            return file;
        }

        public static void DeletePhoto(string file)
        {
            if (string.IsNullOrWhiteSpace(file) || file.Equals("picture.png", StringComparison.OrdinalIgnoreCase)) return;
            var path = Path.Combine(ImageDirectory, Path.GetFileName(file));
            if (File.Exists(path)) File.Delete(path);
        }

        public static BitmapImage LoadFile(string path)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path);
            image.EndInit();
            image.Freeze();
            return image;
        }
    }
}
