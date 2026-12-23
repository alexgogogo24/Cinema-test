using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class FilmEditRepository
    {
        public static Task<List<FilmEditItem>> GetFilmsAsync(string search = null)
        {
            var url = "api/movies/films";
            if (!string.IsNullOrWhiteSpace(search))
                url += "?search=" + System.Uri.EscapeDataString(search);
            return ApiClient.GetAsync<List<FilmEditItem>>(url);
        }

        public static Task DeleteFilmAsync(int movieId)
            => ApiClient.DeleteAsync($"api/movies/{movieId}");
    }
}