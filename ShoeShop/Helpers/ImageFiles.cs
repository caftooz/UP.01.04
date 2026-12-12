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
            var path = ResolvePhoto(name);
            if (path != null)
            {
                try
                {
                    return LoadFile(path);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            }

            var placeholder = Path.Combine(ImageDirectory, "picture.png");
            if (File.Exists(placeholder))
            {
                try
                {
                    return LoadFile(placeholder);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            }

            return null;
        }

        private static string ResolvePhoto(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var file = Path.GetFileName(name.Trim());
            var path = Path.Combine(ImageDirectory, file);
            if (File.Exists(path))
                return path;

            // В исходном Excel часть фотографий указана как JPG, хотя файлы имеют формат PNG.
            var stem = Path.GetFileNameWithoutExtension(file);
            if (int.TryParse(stem, out _))
            {
                foreach (var extension in new[] { ".png", ".jpg", ".jpeg" })
                {
                    path = Path.Combine(ImageDirectory, stem + extension);
                    if (File.Exists(path))
                        return path;
                }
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
