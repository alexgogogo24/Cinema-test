using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CinemaApp.UI
{
    public class RegisterForm : Form
    {
        public RegisterForm()
        {
            InitializeUI();
        }

        private void InitializeUI()
        {
            this.Text = "Папина кассета — Регистрация";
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
            titleLabel.Location = new Point((this.ClientSize.Width - titleLabel.PreferredWidth) / 2, 70);

            int centerX = (this.ClientSize.Width - 320) / 2;
            int currentY = 195;
            int spacing = 49;

            var fields = new[]
            {
                new RoundedTextBox { PlaceholderText = "Логин", Height = 38 },
                new RoundedTextBox { PlaceholderText = "Пароль", UseSystemPasswordChar = true, Height = 38 },
                new RoundedTextBox { PlaceholderText = "Повторите пароль", UseSystemPasswordChar = true, Height = 38 },
                new RoundedTextBox { PlaceholderText = "ФИО", Height = 38 },
                new RoundedTextBox { PlaceholderText = "Email", Height = 38 },
                new RoundedTextBox { PlaceholderText = "Телефон", Height = 38 }
            };

            foreach (var field in fields)
            {
                field.Location = new Point(centerX, currentY);
                this.Controls.Add(field);
                currentY += spacing;
            }

            currentY += 25;

            var registerBtn = new PillButton
            {
                Text = "Зарегистрироваться",
                Location = new Point(centerX, currentY)
            };

            this.Controls.Add(registerBtn);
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