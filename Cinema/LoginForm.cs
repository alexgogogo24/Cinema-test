using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CinemaApp.UI
{
    public class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeUI();
        }

        private void InitializeUI()
        {
            this.Text = "Папина кассета — Вход";
            this.ClientSize = new Size(1200, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            LoadBackgroundImage();

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 44F, FontStyle.Regular),
                ForeColor = Color.FromArgb(155, 0, 255),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            this.Controls.Add(titleLabel);
            titleLabel.Location = new Point((this.ClientSize.Width - titleLabel.PreferredWidth) / 2, 85);

            int centerX = (this.ClientSize.Width - 320) / 2;
            int currentY = 235;

            var loginBox = new RoundedTextBox { PlaceholderText = "Логин", Location = new Point(centerX, currentY) };
            currentY += 55;

            var passwordBox = new RoundedTextBox { PlaceholderText = "Пароль", UseSystemPasswordChar = true, Location = new Point(centerX, currentY) };
            currentY += 75;

            var loginBtn = new PillButton { Text = "Войти", Location = new Point(centerX, currentY) };
            currentY += 55;

            var registerBtn = new PillButton { Text = "Регистрация", Location = new Point(centerX, currentY) };
            currentY += 55;

            var guestBtn = new PillButton { Text = "Войти как гость", Location = new Point(centerX, currentY) };

            this.Controls.AddRange(new Control[] { loginBox, passwordBox, loginBtn, registerBtn, guestBtn });
        }

        private void LoadBackgroundImage()
        {
            string path = Path.Combine(Application.StartupPath, "Frame 25.png");
            if (!File.Exists(path))
                path = Path.Combine(Application.StartupPath, @"..\..\..\Frame 25.png");

            if (File.Exists(path))
            {
                this.BackgroundImage = Image.FromFile(path);
                this.BackgroundImageLayout = ImageLayout.Stretch;
            }
        }
    }
}