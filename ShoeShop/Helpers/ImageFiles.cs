using System;
using System.IO;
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
