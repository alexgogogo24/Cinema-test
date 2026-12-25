using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace Cinema
{
    public static class ApiClient
    {
        private static readonly HttpClient _http;
        private static readonly string _baseUrl;

        static ApiClient()
        {
            _baseUrl = ReadBaseUrl();

            _http = new HttpClient
            {
                BaseAddress = new Uri(_baseUrl),
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        public static string BaseUrl => _baseUrl;

        private static string ReadBaseUrl()
        {
            var jsonPath = FindAppSettingsPath();
            if (jsonPath == null)
                return "http://10.0.0.121:5000/";

            try
            {
                var config = new ConfigurationBuilder()
                    .SetBasePath(Path.GetDirectoryName(jsonPath))
                    .AddJsonFile(Path.GetFileName(jsonPath), optional: true)
                    .Build();

                var url = config["Api:BaseUrl"];
                if (string.IsNullOrWhiteSpace(url))
                    return "http://10.0.0.121:5000/";

                if (!url.EndsWith("/")) url += "/";
                return url;
            }
            catch
            {
                return "http://10.0.0.121:5000/";
            }
        }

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

        // Чтение ответа как обычной строки (text/plain), а не JSON
        public static async Task<string> GetStringAsync(string url)
        {
            using var resp = await _http.GetAsync(url);
            await EnsureSuccess(resp);
            return await resp.Content.ReadAsStringAsync();
        }

        public static async Task<T> GetAsync<T>(string url)
        {
            using var resp = await _http.GetAsync(url);
            await EnsureSuccess(resp);
            return await resp.Content.ReadFromJsonAsync<T>();
        }

        public static async Task<TResp> PostAsync<TResp>(string url, object body)
        {
            using var resp = await _http.PostAsJsonAsync(url, body);
            await EnsureSuccess(resp);
            return await resp.Content.ReadFromJsonAsync<TResp>();
        }

        public static async Task PostAsync(string url, object body)
        {
            using var resp = await _http.PostAsJsonAsync(url, body);
            await EnsureSuccess(resp);
        }

        public static async Task PutAsync(string url, object body)
        {
            using var resp = await _http.PutAsJsonAsync(url, body);
            await EnsureSuccess(resp);
        }

        public static async Task DeleteAsync(string url)
        {
            using var resp = await _http.DeleteAsync(url);
            await EnsureSuccess(resp);
        }

        private static async Task EnsureSuccess(HttpResponseMessage resp)
        {
            if (resp.IsSuccessStatusCode) return;

            string body = "";
            try { body = await resp.Content.ReadAsStringAsync(); } catch { }

            throw new Exception(
                $"Ошибка API ({(int)resp.StatusCode} {resp.ReasonPhrase}).\n{body}");
        }
    }
}