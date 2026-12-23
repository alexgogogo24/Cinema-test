using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Cinema;

namespace CinemaApp.UI
{
    public class UserTicketsForm : Form
    {
        public UserTicketsForm()
        {
            this.Text = "Папина кассета — Билеты и отзывы";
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

            var ticketsBtn = CreatePillButton("Мои билеты", new Point(230, 80), new Size(550, 62), 10F);
            ticketsBtn.Click += (s, e) => OpenChildForm(typeof(TicketsListForm));
            this.Controls.Add(ticketsBtn);

            var reviewsBtn = CreatePillButton("Мои отзывы", new Point(230, 155), new Size(550, 62), 10F);
            reviewsBtn.Click += (s, e) => OpenChildForm(typeof(ReviewsForm));
            this.Controls.Add(reviewsBtn);

            var profileBtn = CreatePillButton("Профиль", new Point(230, 230), new Size(550, 62), 10F);
            profileBtn.Click += (s, e) => OpenChildForm(typeof(UserForm));
            this.Controls.Add(profileBtn);

            var backBtn = CreatePillButton("Назад", new Point(12, 495), new Size(90, 45), 12F);
            backBtn.Click += (s, e) => NavigateBack();
            this.Controls.Add(backBtn);
        }

        private void OpenChildForm(Type formType)
        {
            if (UserSession.UserId <= 0)
            {
                MessageBox.Show(this, "Требуется вход в аккаунт.", "Доступ",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Form child = CreateFormWithUserId(formType, UserSession.UserId);

                child.FormClosed += (s, e) =>
                {
                    if (!this.IsDisposed)
                    {
                        this.Show();
                        this.BringToFront();
                    }
                };

                child.Show();
                this.Hide();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    $"Не удалось открыть форму {formType.Name}:\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Form CreateFormWithUserId(Type formType, int userId)
        {
            var ctors = formType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);

            var intCtor = ctors.FirstOrDefault(c =>
            {
                var ps = c.GetParameters();
                return ps.Length == 1 && ps[0].ParameterType == typeof(int);
            });

            if (intCtor != null)
                return (Form)intCtor.Invoke(new object[] { userId });

            var emptyCtor = ctors.FirstOrDefault(c => c.GetParameters().Length == 0);
            Form form = emptyCtor != null
                ? (Form)emptyCtor.Invoke(null)
                : (Form)Activator.CreateInstance(formType);

            var prop = formType.GetProperty("UserId", BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite && prop.PropertyType == typeof(int))
                prop.SetValue(form, userId);

            return form;
        }

        private void NavigateBack()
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

            if (Application.OpenForms.Count > 0 && ReferenceEquals(Application.OpenForms[0], this))
                this.Hide();
            else
                this.Close();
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