using System;
using System.Threading.Tasks;
using Cinema.Shared;

namespace Cinema
{
    public static class AuthService
    {
        public static async Task<(bool Ok, string Error, UserDto User)> LoginAsync(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                return (false, "Введите логин и пароль.", null);

            try
            {
                var user = await ApiClient.PostAsync<UserDto>("api/auth/login",
                    new { login, password });

                return (true, null, user);
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                if (msg.Contains("401") || msg.Contains("Unauthorized"))
                    return (false, "Неверный логин или пароль.", null);
                if (msg.Contains("400"))
                    return (false, "Введите логин и пароль.", null);
                return (false, "Ошибка подключения к API: " + msg, null);
            }
        }
    }
}