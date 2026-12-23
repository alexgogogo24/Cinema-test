using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using Dapper;
using Cinema;

namespace CinemaApp.UI
{
    public class AdminMenuForm : Form
    {
        public AdminMenuForm()
        {
            this.Text = "Папина кассета — Панель администратора";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1000, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            LoadBackground("Frame 26.png");

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 17F),
                ForeColor = Color.FromArgb(155, 0, 255),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(160, 15)
            };
            this.Controls.Add(titleLabel);

            // 1. Редакция сотрудников -> EmployeesStatusForm
            var staffBtn = CreatePillButton(
                "Редакция сотрудников",
                new Point(215, 80),
                new Size(500, 48),
                9.5F);
            staffBtn.Click += (s, e) =>
            {
                var form = Application.OpenForms.OfType<EmployeesStatusForm>().FirstOrDefault(f => !f.IsDisposed);
                if (form == null) form = new EmployeesStatusForm();

                form.Show();
                form.BringToFront();
                form.Activate();
                this.Hide();
            };
            this.Controls.Add(staffBtn);

            // 2. Фильмы / сеансы -> FilmsEditForm
            var filmsBtn = CreatePillButton(
                "Фильмы / сеансы",
                new Point(215, 140),
                new Size(240, 48),
                9.5F);
            filmsBtn.Click += (s, e) =>
            {
                var form = Application.OpenForms.OfType<FilmsEditForm>().FirstOrDefault(f => !f.IsDisposed);
                if (form == null) form = new FilmsEditForm();

                form.Show();
                form.BringToFront();
                form.Activate();
                this.Hide();
            };
            this.Controls.Add(filmsBtn);

            // 3. Управление билетами -> TicketsEditForm
            var manageTicketsBtn = CreatePillButton(
                "Управление билетами",
                new Point(475, 140),
                new Size(240, 48),
                9.5F);
            manageTicketsBtn.Click += (s, e) =>
            {
                var form = Application.OpenForms.OfType<TicketsEditForm>().FirstOrDefault(f => !f.IsDisposed);
                if (form == null) form = new TicketsEditForm();

                form.Show();
                form.BringToFront();
                form.Activate();
                this.Hide();
            };
            this.Controls.Add(manageTicketsBtn);

            // 4. Редактировать залы -> HallsEditForm
            var hallsBtn = CreatePillButton(
                "Редактировать залы",
                new Point(335, 200),
                new Size(240, 48),
                9.5F);
            hallsBtn.Click += (s, e) =>
            {
                var form = Application.OpenForms.OfType<HallsEditForm>().FirstOrDefault(f => !f.IsDisposed);
                if (form == null) form = new HallsEditForm();

                form.Show();
                form.BringToFront();
                form.Activate();
                this.Hide();
            };
            this.Controls.Add(hallsBtn);

            // 5. Назад -> CatalogForm
            var backBtn = CreatePillButton(
                "Назад",
                new Point(12, 495),
                new Size(90, 45),
                12F);
            backBtn.Click += (s, e) =>
            {
                var catalog = Application.OpenForms.OfType<CatalogForm>().FirstOrDefault(f => !f.IsDisposed);
                if (catalog != null)
                {
                    catalog.Show();
                    catalog.BringToFront();
                    catalog.Activate();
                }
                else
                {
                    catalog = new CatalogForm();
                    catalog.Show();
                }

                // Если эта форма является главной/единственной — скрываем, иначе закрываем
                if (Application.OpenForms.Count > 0 && ReferenceEquals(Application.OpenForms[0], this))
                    this.Hide();
                else
                    this.Close();
            };
            this.Controls.Add(backBtn);
        }

        private void LoadBackground(string fileName)
        {
            string directPath = Path.Combine(Application.StartupPath, fileName);
            if (TryLoadImage(directPath)) return;

            string resPath = Path.Combine(Application.StartupPath, "Resources", fileName);
            if (TryLoadImage(resPath)) return;

            DirectoryInfo dir = new DirectoryInfo(Application.StartupPath);
            for (int i = 0; i < 5 && dir != null; i++)
            {
                string candidate = Path.Combine(dir.FullName, fileName);
                if (TryLoadImage(candidate)) return;

                string candidateRes = Path.Combine(dir.FullName, "Resources", fileName);
                if (TryLoadImage(candidateRes)) return;

                dir = dir.Parent;
            }

            string cwdPath = Path.Combine(Directory.GetCurrentDirectory(), fileName);
            TryLoadImage(cwdPath);
        }

        private bool TryLoadImage(string path)
        {
            if (!File.Exists(path)) return false;

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using var ms = new MemoryStream(bytes);
                this.BackgroundImage = Image.FromStream(ms);
                this.BackgroundImageLayout = ImageLayout.Stretch;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private PillButton CreatePillButton(string text, Point location, Size size, float fontSize)
        {
            var btn = new PillButton
            {
                Text = text,
                Location = location,
                Size = size,
                Font = new Font("Segoe UI", fontSize)
            };

            ApplyRoundedRegion(btn);
            btn.Resize += (s, e) => ApplyRoundedRegion(btn);
            return btn;
        }

        private static void ApplyRoundedRegion(Control ctrl)
        {
            if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
            using var path = GetRoundedPath(ctrl.ClientRectangle, ctrl.Height / 2);
            ctrl.Region = new Region(path);
        }

        private static GraphicsPath GetRoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}