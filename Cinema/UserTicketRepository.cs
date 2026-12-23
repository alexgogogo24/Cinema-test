using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class UserTicketRepository
    {
        public static Task<List<UserTicketDto>> GetByUserAsync(int userId)
            => ApiClient.GetAsync<List<UserTicketDto>>($"api/tickets/by-user/{userId}");
    }
}