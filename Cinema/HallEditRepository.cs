using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class HallEditRepository
    {
        public static Task<List<HallEditItem>> GetHallsAsync(string search = null)
        {
            var url = "api/halls";
            if (!string.IsNullOrWhiteSpace(search))
                url += "?search=" + System.Uri.EscapeDataString(search);
            return ApiClient.GetAsync<List<HallEditItem>>(url);
        }

        public static Task<List<HallTypeItem>> GetHallTypesAsync()
            => ApiClient.GetAsync<List<HallTypeItem>>("api/halls/types");

        public static Task<int> AddHallAsync(string name, int hallTypeId, int capacity,
            int rowsCount, int seatsPerRow, int vipRows)
        {
            return AddHallInternalAsync(new
            {
                Name = name,
                HallTypeId = hallTypeId,
                Capacity = capacity,
                RowsCount = rowsCount,
                SeatsPerRow = seatsPerRow,
                VipRows = vipRows
            });
        }

        private static async Task<int> AddHallInternalAsync(object body)
        {
            await ApiClient.PostAsync("api/halls", body);
            return 1; // ID не используется формами; при необходимости API может возвращать id
        }

        public static Task UpdateHallAsync(int hallId, string name, int hallTypeId, int capacity,
            int rowsCount, int seatsPerRow, int vipRows)
        {
            return ApiClient.PutAsync($"api/halls/{hallId}", new
            {
                Name = name,
                HallTypeId = hallTypeId,
                Capacity = capacity,
                RowsCount = rowsCount,
                SeatsPerRow = seatsPerRow,
                VipRows = vipRows
            });
        }

        public static Task DeleteHallAsync(int hallId)
            => ApiClient.DeleteAsync($"api/halls/{hallId}");
    }
}