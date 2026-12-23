using Cinema.Shared;
using CinemaApp.UI;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Cinema
{
    public class RegisterForm : Form
    {
        private RoundedTextBox loginBox;
        private RoundedTextBox passwordBox;
        private RoundedTextBox confirmPasswordBox;
        private RoundedTextBox fullNameBox;
        private RoundedTextBox emailBox;
        private RoundedTextBox phoneBox;
        private RoundedTextBox genresBox;
        private PillButton registerBtn;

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
            titleLabel.Location = new Point((this.ClientSize.Width - titleLabel.PreferredWidth) / 2, 55);

            int centerX = (this.ClientSize.Width - 320) / 2;
            int currentY = 170;
            int spacing = 46;

            loginBox = new RoundedTextBox { PlaceholderText = "Логин", Height = 38 };
            passwordBox = new RoundedTextBox { PlaceholderText = "Пароль", UseSystemPasswordChar = true, Height = 38 };
            confirmPasswordBox = new RoundedTextBox { PlaceholderText = "Повторите пароль", UseSystemPasswordChar = true, Height = 38 };
            fullNameBox = new RoundedTextBox { PlaceholderText = "ФИО", Height = 38 };
            emailBox = new RoundedTextBox { PlaceholderText = "Email", Height = 38 };
            phoneBox = new RoundedTextBox { PlaceholderText = "Телефон", Height = 38 };
            genresBox = new RoundedTextBox { PlaceholderText = "Любимые жанры (через ;)", Height = 38 };

            var fields = new[]
            {
                loginBox, passwordBox, confirmPasswordBox,
                fullNameBox, emailBox, phoneBox, genresBox
            };

            foreach (var field in fields)
            {
                field.Location = new Point(centerX, currentY);
                this.Controls.Add(field);
                currentY += spacing;
            }

            currentY += 20;

            registerBtn = new PillButton
            {
                Text = "Зарегистрироваться",
                Location = new Point(centerX, currentY)
            };
            registerBtn.Click += RegisterBtn_Click;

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

        private async void RegisterBtn_Click(object sender, EventArgs e)
        {
            var login = GetInputText(loginBox).Trim();
            var password = GetInputText(passwordBox);
            var confirm = GetInputText(confirmPasswordBox);
            var fullName = GetInputText(fullNameBox).Trim();
            var email = GetInputText(emailBox).Trim();
            var phone = GetInputText(phoneBox).Trim();

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(phone))
            {
                MessageBox.Show(this, "Заполните все обязательные поля.", "Регистрация",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (password != confirm)
            {
                MessageBox.Show(this, "Пароли не совпадают.", "Регистрация",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (password.Length < 6)
            {
                MessageBox.Show(this, "Пароль должен содержать минимум 6 символов.", "Регистрация",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            registerBtn.Enabled = false;
            try
            {
                await ApiClient.PostAsync("api/users/register", new
                {
                    Login = login,
                    Password = password,
                    Email = email,
                    FullName = fullName,
                    Phone = phone
                });

                MessageBox.Show(this, "Регистрация успешна! Теперь войдите в аккаунт.", "Регистрация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                var existingLoginForm = Application.OpenForms.OfType<LoginForm>().FirstOrDefault();
                if (existingLoginForm != null)
                {
                    existingLoginForm.Show();
                    existingLoginForm.BringToFront();
                }
                else
                {
                    new LoginForm().Show();
                }

                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка регистрации:\n" + ex.Message, "Регистрация",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                registerBtn.Enabled = true;
            }
        }

        private static string GetInputText(Control control)
        {
            if (control == null) return string.Empty;
            if (control is TextBoxBase tb) return tb.Text ?? string.Empty;

            var inner = FindTextBox(control);
            if (inner != null) return inner.Text ?? string.Empty;
            return control.Text ?? string.Empty;
        }

        private static TextBoxBase FindTextBox(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is TextBoxBase tb) return tb;
                var found = FindTextBox(child);
                if (found != null) return found;
            }
            return null;
        }
    }
}