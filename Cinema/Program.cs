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
                FullDatabaseImporter.ImportAllAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка импорта данных в БД:\n" + ex.Message,
                    "Ошибка БД",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            Application.Run(new FilmsEditForm());
        }
    }
}