using System;
using System.Windows.Forms;
using CinemaApp.UI;

namespace Cinema
{
    internal static class Program
    {
        /// <summary>
        /// Точка входа в приложение.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Автоматическое заполнение справочников Roles и BonusLevels перед стартом
            try
            {
                DbInitializer.EnsureSeededAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось инициализировать справочники БД:\n" + ex.Message,
                    "Ошибка БД",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            Application.Run(new LoginForm());
        }
    }
}