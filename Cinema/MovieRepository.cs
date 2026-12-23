using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class MovieRepository
    {
        public static Task<List<MovieCatalogItem>> GetCatalogMoviesAsync()
            => ApiClient.GetAsync<List<MovieCatalogItem>>("api/movies/catalog");

        public static Task<MovieDetailsDto> GetMovieDetailsAsync(int movieId)
            => ApiClient.GetAsync<MovieDetailsDto>($"api/movies/{movieId}");
    }
}