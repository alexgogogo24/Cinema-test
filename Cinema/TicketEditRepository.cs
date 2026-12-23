using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class TicketEditRepository
    {
        public static Task<List<TicketEditItem>> GetTicketsAsync(string search = null)
        {
            var url = "api/tickets";
            if (!string.IsNullOrWhiteSpace(search))
                url += "?search=" + System.Uri.EscapeDataString(search);
            return ApiClient.GetAsync<List<TicketEditItem>>(url);
        }

        public static Task AddTicketAsync(int orderId, int rowNumber, int seatNumber,
            string seatType, decimal price)
        {
            return ApiClient.PostAsync("api/tickets", new
            {
                OrderId = orderId,
                RowNumber = rowNumber,
                SeatNumber = seatNumber,
                SeatType = seatType ?? "Стандарт",
                Price = price
            });
        }

        public static Task UpdateTicketAsync(int ticketId, int rowNumber, int seatNumber,
            string seatType, decimal price)
        {
            return ApiClient.PutAsync($"api/tickets/{ticketId}", new
            {
                OrderId = 0,
                RowNumber = rowNumber,
                SeatNumber = seatNumber,
                SeatType = seatType,
                Price = price
            });
        }

        public static Task DeleteTicketAsync(int ticketId)
            => ApiClient.DeleteAsync($"api/tickets/{ticketId}");
    }
}