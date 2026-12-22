using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Cinema
{
    public static class PosterService
    {
        private static readonly HttpClient _http;

        static PosterService()
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) CinemaApp/1.0");
        }

        /// <summary>
        /// Мгновенно ищет локальный постер: сначала poster{movieId}.png, 
        /// затем poster{fallbackIndex}.png (1..5), с расширениями png/jpg/jpeg.
        /// </summary>
        public static Image TryLoadLocalPoster(int movieId, int fallbackIndex = -1)
        {
            var baseNames = new List<string>();
            if (movieId > 0) baseNames.Add($"poster{movieId}");
            if (fallbackIndex > 0) baseNames.Add($"poster{fallbackIndex}");

            var extensions = new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };

            var folders = new List<string>();
            var dir = new DirectoryInfo(Application.StartupPath);
            for (int i = 0; i < 7 && dir != null; i++)
            {
                folders.Add(dir.FullName);
                folders.Add(Path.Combine(dir.FullName, "Posters"));
                folders.Add(Path.Combine(dir.FullName, "Images"));
                dir = dir.Parent;
            }
            folders.Add(Directory.GetCurrentDirectory());

            foreach (var baseName in baseNames)
            {
                foreach (var folder in folders.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!Directory.Exists(folder)) continue;

                    foreach (var ext in extensions)
                    {
                        var direct = Path.Combine(folder, baseName + ext);
                        if (File.Exists(direct))
                        {
                            var img = LoadImageSafe(direct);
                            if (img != null) return img;
                        }

                        try
                        {
                            var found = Directory.EnumerateFiles(folder)
                                .FirstOrDefault(f => Path.GetFileName(f)
                                    .Equals(baseName + ext, StringComparison.OrdinalIgnoreCase));
                            if (found != null)
                            {
                                var img = LoadImageSafe(found);
                                if (img != null) return img;
                            }
                        }
                        catch { }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Пытается скачать постер по HTTP/HTTPS ссылке из БД с кэшированием на диск.
        /// </summary>
        public static async Task<Image> LoadFromUrlAsync(string posterUrl)
        {
            if (string.IsNullOrWhiteSpace(posterUrl))
                return null;

            if (!posterUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !posterUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return null;

            try
            {
                var cacheDir = Path.Combine(Application.StartupPath, "poster_cache");
                Directory.CreateDirectory(cacheDir);

                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(posterUrl)));
                var cachePath = Path.Combine(cacheDir, hash + ".img");

                if (!File.Exists(cachePath))
                {
                    var bytes = await _http.GetByteArrayAsync(posterUrl);
                    await File.WriteAllBytesAsync(cachePath, bytes);
                }

                return LoadImageSafe(cachePath);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PosterService] URL не загружен {posterUrl}: {ex.Message}");
                return null;
            }
        }

        private static Image LoadImageSafe(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);

                // 1. ImageSharp (WebP/AVIF/CMYK и др.), без using SixLabors.ImageSharp
                try
                {
                    using var img = SixLabors.ImageSharp.Image.Load(bytes);
                    using var ms = new MemoryStream();
                    img.Save(ms, new SixLabors.ImageSharp.Formats.Png.PngEncoder());
                    ms.Position = 0;
                    using var temp = new Bitmap(ms);
                    return new Bitmap(temp);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[PosterService] ImageSharp: {path}: {ex.Message}");
                }

                // 2. Стандартный GDI+
                try
                {
                    using var ms = new MemoryStream(bytes);
                    using var temp = System.Drawing.Image.FromStream(ms);
                    return new Bitmap(temp);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[PosterService] GDI+: {path}: {ex.Message}");
                    return null;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}