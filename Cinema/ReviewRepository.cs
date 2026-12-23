using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class ReviewRepository
    {
        public static Task<List<ReviewDto>> GetByUserAsync(int userId)
            => ApiClient.GetAsync<List<ReviewDto>>($"api/reviews/by-user/{userId}");

        public static Task<List<ReviewDto>> GetByMovieAsync(int movieId)
            => ApiClient.GetAsync<List<ReviewDto>>($"api/reviews/by-movie/{movieId}");

        public static Task AddAsync(CreateReviewRequest req)
            => ApiClient.PostAsync("api/reviews", req);
    }
}