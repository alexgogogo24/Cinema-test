using CinemaApp.UI;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Cinema
{
    public class LoginForm : Form
    {
        private RoundedTextBox loginBox;
        private RoundedTextBox passwordBox;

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

            loginBox = new RoundedTextBox { PlaceholderText = "Логин", Location = new Point(centerX, currentY) };
            currentY += 55;

            passwordBox = new RoundedTextBox { PlaceholderText = "Пароль", UseSystemPasswordChar = true, Location = new Point(centerX, currentY) };
            currentY += 75;

            var loginBtn = new PillButton { Text = "Войти", Location = new Point(centerX, currentY) };
            loginBtn.Click += LoginBtn_Click;
            currentY += 55;

            var registerBtn = new PillButton { Text = "Регистрация", Location = new Point(centerX, currentY) };
            registerBtn.Click += RegisterBtn_Click;
            currentY += 55;

            var guestBtn = new PillButton { Text = "Войти как гость", Location = new Point(centerX, currentY) };
            guestBtn.Click += GuestBtn_Click;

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

        private async void LoginBtn_Click(object sender, EventArgs e)
        {
            var login = GetInputText(loginBox).Trim();
            var password = GetInputText(passwordBox);

            var (ok, error, user) = await AuthService.LoginAsync(login, password);

            if (!ok)
            {
                MessageBox.Show(this, error, "Вход", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UserSession.UserId = user.Id;
            UserSession.Login = user.Login;
            UserSession.FullName = user.FullName;
            UserSession.RoleId = user.RoleId;
            UserSession.BonusLevelId = user.BonusLevelId;
            UserSession.IsGuest = false;

            var catalog = new CatalogForm();
            catalog.Show();
            this.Hide();
        }

        private void RegisterBtn_Click(object sender, EventArgs e)
        {
            var registerForm = new RegisterForm();
            registerForm.Show();
            this.Hide();
        }

        private void GuestBtn_Click(object sender, EventArgs e)
        {
            UserSession.SetGuest();

            var catalog = new CatalogForm();
            catalog.Show();
            this.Hide();
        }
        private static string GetInputText(Control control)
        {
            if (control == null) return string.Empty;

            // Если сам контрол является текстовым полем (TextBox / RichTextBox / MaskedTextBox)
            if (control is TextBoxBase tb)
                return tb.Text ?? string.Empty;

            // Если это обёртка — ищем внутри неё настоящий TextBox
            var innerTextBox = FindTextBox(control);
            if (innerTextBox != null)
                return innerTextBox.Text ?? string.Empty;

            // На всякий случай — стандартное свойство
            return control.Text ?? string.Empty;
        }

        private static TextBoxBase FindTextBox(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is TextBoxBase tb)
                    return tb;

                var found = FindTextBox(child);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}