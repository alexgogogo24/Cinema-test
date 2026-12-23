using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class EmployeeRepository
    {
        public static Task<List<EmployeeItem>> GetEmployeesAsync(string search = null)
        {
            var url = "api/employees";
            if (!string.IsNullOrWhiteSpace(search))
                url += "?search=" + System.Uri.EscapeDataString(search);
            return ApiClient.GetAsync<List<EmployeeItem>>(url);
        }

        public static Task UpdateRoleAsync(int userId, string status)
            => ApiClient.PutAsync($"api/employees/{userId}/role", new { Status = status });
    }
}