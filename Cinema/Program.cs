using System;
using System.Windows.Forms;
using CinemaApp.UI;

namespace Cinema
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            try
            {
                // 1. Справочники (роли, уровни карт)
                DbInitializer.EnsureSeededAsync().GetAwaiter().GetResult();

                // 2. Импорт пользователей из Cinema_Users_import.xlsx
                var usersExcel = UserExcelImporter.FindExcelFile();
                if (!string.IsNullOrWhiteSpace(usersExcel))
                {
                    var (inserted, skipped) = UserExcelImporter.ImportAsync(usersExcel)
                        .GetAwaiter().GetResult();

                    System.Diagnostics.Debug.WriteLine(
                        $"[Users] Импорт из Excel: добавлено {inserted}, пропущено {skipped}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine(
                        "[Users] Файл Cinema_Users_import.xlsx не найден — используются данные из БД.");
                }

                // 3. Импорт фильмов, жанров, залов и сеансов из Cinema_Movies_Sessions_import.xlsx
                var sessionsExcel = SessionExcelImporter.FindExcelFile();
                if (!string.IsNullOrWhiteSpace(sessionsExcel))
                {
                    var (sessionsInserted, sessionsSkipped) =
                        SessionExcelImporter.ImportAsync(sessionsExcel)
                            .GetAwaiter().GetResult();

                    System.Diagnostics.Debug.WriteLine(
                        $"[Sessions] Импорт из Excel: добавлено {sessionsInserted}, пропущено {sessionsSkipped}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine(
                        "[Sessions] Файл Cinema_Movies_Sessions_import.xlsx не найден — используются данные из БД.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка инициализации/импорта БД:\n" + ex.Message,
                    "Ошибка БД",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            // 4. Запуск приложения
            Application.Run(new LoginForm());
        }
    }
}