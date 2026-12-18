using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BleachVsNarutoMini.Entities
{
    public static class ImageCache
    {
        private static readonly Dictionary<string, BitmapSource> _cache = new();
        private static BitmapSource? _fallbackPixel;

        private static BitmapSource GetFallbackPixel()
        {
            if (_fallbackPixel == null)
            {
                _fallbackPixel = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Pbgra32, null, new byte[] { 0, 0, 0, 0 }, 4);
                _fallbackPixel.Freeze();
            }
            return _fallbackPixel;
        }

        public static BitmapSource Get(string file)
        {
            if (!_cache.TryGetValue(file, out var img))
            {
                string path = file.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
                    ? file
                    : $"Assets/Images/{file}";

                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri($"pack://application:,,,/{path}");
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    img = bmp;
                }
                catch
                {
                    img = GetFallbackPixel();
                }

                _cache[file] = img;
            }
            return img;
        }
    }
}
