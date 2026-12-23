using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class MovieEditService
    {
        public static Task<List<MovieSelectionItem>> GetMoviesForSelectionAsync()
            => ApiClient.GetAsync<List<MovieSelectionItem>>("api/movies/for-selection");

        public static Task<MovieEditModel> GetMovieForEditAsync(int movieId)
            => ApiClient.GetAsync<MovieEditModel>($"api/movies/edit/{movieId}");

        public static Task SaveMovieAsync(MovieEditModel model)
            => ApiClient.PutAsync("api/movies/edit", model);
    }
}