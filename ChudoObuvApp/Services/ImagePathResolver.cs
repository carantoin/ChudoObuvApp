using System.IO;

namespace ChudoObuvApp.Services
{
    public static class ImagePathResolver
    {
        public static string ResolveProductImagePath(string? imageFileName)
        {
            string assetsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets");
            string fallbackPath = Path.Combine(assetsDirectory, "picture.png");

            if (string.IsNullOrWhiteSpace(imageFileName))
            {
                return fallbackPath;
            }

            string cleanFileName = Path.GetFileName(imageFileName.Trim());
            string productImagePath = Path.Combine(assetsDirectory, "Images", cleanFileName);

            // Подставляем picture.png, если фото модели не найдено на диске
            if (File.Exists(productImagePath))
            {
                return productImagePath;
            }

            return fallbackPath;
        }

        public static string ResolveLogoPath()
        {
            return Path.Combine(AppContext.BaseDirectory, "Assets", "Logo.png");
        }

        public static string ResolveFallbackImagePath()
        {
            return Path.Combine(AppContext.BaseDirectory, "Assets", "picture.png");
        }
    }
}
