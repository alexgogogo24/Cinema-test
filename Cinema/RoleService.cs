using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class RoleService
    {
        public static async Task<UserRoleType> GetUserRoleFromDbAsync(int userId)
        {
            if (userId <= 0)
                return UserRoleType.Guest;

            try
            {
                var roleStr = await ApiClient.GetStringAsync($"api/users/role/{userId}");
                var cleaned = roleStr?.Trim().Trim('"').Trim('\uFEFF', '\r', '\n', '\t', ' ');

                if (Enum.TryParse<UserRoleType>(cleaned, true, out var role))
                    return role;

                Debug.WriteLine($"[RoleService] Не удалось распарсить роль '{roleStr}'");
                return UserRoleType.Guest;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[RoleService] Ошибка запроса роли: {ex.Message}");
                return UserRoleType.Guest;
            }
        }
    }
}