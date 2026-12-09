using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Nexus
{
    // Charge les jaquettes :
    // - sans bloquer le fichier (on peut le remplacer ensuite)
    // - en taille réduite (moins de mémoire, affichage plus rapide)
    // - avec un cache (la liste se rafraîchit souvent : recherche, temps de jeu...)
    public class CoverImageConverter : IValueConverter
    {
        private static readonly Dictionary<string, (DateTime time, BitmapImage image)> cache =
            new Dictionary<string, (DateTime, BitmapImage)>(StringComparer.OrdinalIgnoreCase);

        public static ImageSource? Load(string? path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return null;

            try
            {
                DateTime time = File.GetLastWriteTimeUtc(path);

                if (cache.TryGetValue(path, out var cached) && cached.time == time)
                    return cached.image;

                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                image.DecodePixelWidth = 400;
                image.UriSource = new Uri(path);
                image.EndInit();
                image.Freeze();

                cache[path] = (time, image);
                return image;
            }
            catch
            {
                return null;
            }
        }

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return Load(value as string);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
