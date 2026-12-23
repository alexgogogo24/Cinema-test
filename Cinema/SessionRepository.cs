using Cinema.Shared;
using Cinema.Shared.Cinema.Shared;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Cinema
{
    public static class SessionRepository
    {
        // для BuyTicketForm
        public static Task<List<SessionForBuyDto>> GetByMovieAsync(int movieId)
            => ApiClient.GetAsync<List<SessionForBuyDto>>($"api/sessions/by-movie/{movieId}");

        // для SessionsManageForm (админка)
        public static Task<List<SessionEditItem>> GetForEditByMovieAsync(int movieId)
            => ApiClient.GetAsync<List<SessionEditItem>>($"api/sessions/manage/by-movie/{movieId}");

        public static Task<List<OccupiedSeatDto>> GetOccupiedSeatsAsync(int sessionId)
            => ApiClient.GetAsync<List<OccupiedSeatDto>>($"api/sessions/{sessionId}/occupied-seats");

        public static Task<List<PaymentMethodDto>> GetPaymentMethodsAsync()
            => ApiClient.GetAsync<List<PaymentMethodDto>>("api/dictionaries/payment-methods");

        public static Task<SessionEditItem> GetByIdAsync(int id)
            => ApiClient.GetAsync<SessionEditItem>($"api/sessions/by-id/{id}");

        public static Task<SessionEditItem> CreateAsync(SessionSaveRequest req)
            => ApiClient.PostAsync<SessionEditItem>("api/sessions", req);

        public static Task UpdateAsync(int id, SessionSaveRequest req)
            => ApiClient.PutAsync($"api/sessions/{id}", req);

        public static Task DeleteAsync(int id)
            => ApiClient.DeleteAsync($"api/sessions/{id}");
    }
}