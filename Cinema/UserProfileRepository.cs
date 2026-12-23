using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class UserProfileRepository
    {
        public static Task<UserProfileDto> GetAsync(int userId)
            => ApiClient.GetAsync<UserProfileDto>($"api/users/{userId}");
    }
}