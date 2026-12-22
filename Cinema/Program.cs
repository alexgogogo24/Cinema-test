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

            Application.Run(new AdminMenuForm());
        }
    }
}