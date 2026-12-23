using System;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace Cinema
{
    public static class DbConnectionFactory
    {
        private static readonly string _connString;

        static DbConnectionFactory()
        {
            var jsonPath = FindAppSettingsPath();
            if (jsonPath == null)
                throw new Exception(
                    "appsettings.json не найден ни в папке запуска, ни вверх по папкам проекта.\n" +
                    $"Папка запуска: {AppContext.BaseDirectory}");

            var config = new ConfigurationBuilder()
                .SetBasePath(Path.GetDirectoryName(jsonPath))
                .AddJsonFile(Path.GetFileName(jsonPath), optional: false, reloadOnChange: false)
                .Build();

            _connString = config.GetConnectionString("CinemaDb");
            if (string.IsNullOrEmpty(_connString))
                throw new Exception($"Строка подключения 'CinemaDb' не найдена в {jsonPath}");

            AppSettingsPath = jsonPath;
        }

        public static string ConnectionString => _connString;
        public static string AppSettingsPath { get; private set; }

        private static string FindAppSettingsPath()
        {
            foreach (var startDir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(startDir);
                for (int i = 0; i < 7 && dir != null; i++)
                {
                    var candidate = Path.Combine(dir.FullName, "appsettings.json");
                    if (File.Exists(candidate)) return candidate;
                    dir = dir.Parent;
                }
            }
            return null;
        }
    }
}