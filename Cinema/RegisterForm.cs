using BCrypt.Net;
using Cinema.Cinema;
using CinemaApp.UI;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
            var genres = GetInputText(genresBox).Trim();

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
                var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
                var regDate = DateTime.Today;

                // 1. СНАЧАЛА сохраняем в SQL Server
                await InsertUserToDatabase(login, email, passwordHash, fullName, phone, regDate);

                // 2. ПОТОМ обновляем Excel (если файл занят — предупредим, но в БД уже есть)
                bool excelSaved = false;
                try
                {
                    var excelPath = FindUsersExcelPath();
                    if (excelPath != null)
                    {
                        await Task.Run(() =>
                        {
                            using var workbook = new XLWorkbook(excelPath);
                            var worksheet = workbook.Worksheet(1);
                            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

                            // Проверка дубликата в Excel
                            for (int r = 2; r <= lastRow; r++)
                            {
                                var existingLogin = worksheet.Cell(r, 1).GetString().Trim();
                                if (string.Equals(existingLogin, login, StringComparison.OrdinalIgnoreCase))
                                    throw new InvalidOperationException($"Логин '{login}' уже занят в Excel.");
                            }

                            int maxCardNumber = 1000;
                            for (int r = 2; r <= lastRow; r++)
                            {
                                var card = worksheet.Cell(r, 8).GetString();
                                var idx = card.IndexOf("CARD-", StringComparison.OrdinalIgnoreCase);
                                if (idx >= 0)
                                {
                                    var numPart = new string(card.Substring(idx + 5).TakeWhile(char.IsDigit).ToArray());
                                    if (int.TryParse(numPart, out int num) && num > maxCardNumber)
                                        maxCardNumber = num;
                                }
                            }
                            var cardLevel = $"CARD-{maxCardNumber + 1} (Базовый)";

                            int newRow = lastRow + 1;
                            worksheet.Cell(newRow, 1).Value = login;
                            worksheet.Cell(newRow, 2).Value = email;
                            worksheet.Cell(newRow, 3).Value = passwordHash;
                            worksheet.Cell(newRow, 4).Value = fullName;
                            worksheet.Cell(newRow, 5).Value = phone;
                            worksheet.Cell(newRow, 6).Value = "авторизованный клиент";
                            worksheet.Cell(newRow, 7).Value = regDate;
                            worksheet.Cell(newRow, 7).Style.DateFormat.Format = "yyyy-MM-dd";
                            worksheet.Cell(newRow, 8).Value = cardLevel;
                            worksheet.Cell(newRow, 9).Value = string.IsNullOrWhiteSpace(genres) ? "" : genres;

                            workbook.Save();
                            excelSaved = true;
                        });
                    }
                }
                catch (IOException ex)
                {
                    MessageBox.Show(this,
                        "Пользователь успешно добавлен в БД, но файл Excel занят (закройте его).\n\n" +
                        $"Техническая информация: {ex.Message}",
                        "Excel занят", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this,
                        "Пользователь добавлен в БД, но не удалось записать в Excel:\n" + ex.Message,
                        "Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                MessageBox.Show(this,
                    excelSaved
                        ? "Регистрация успешна! Данные сохранены в БД и Excel. Теперь войдите в аккаунт."
                        : "Регистрация успешна! Данные сохранены в БД. Теперь войдите в аккаунт.",
                    "Регистрация", MessageBoxButtons.OK, MessageBoxIcon.Information);

                var existingLoginForm = Application.OpenForms.OfType<LoginForm>().FirstOrDefault();
                if (existingLoginForm != null)
                    existingLoginForm.Show();
                else
                    new LoginForm().Show();

                this.Close();
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, "Регистрация",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this,
                    "Ошибка SQL Server при сохранении пользователя:\n\n" +
                    $"{ex.Message}\n\n" +
                    $"Ошибка №{ex.Number}, строка/процедура: {ex.Procedure}",
                    "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                var inner = ex.InnerException != null ? $"\n\nВнутренняя ошибка: {ex.InnerException.Message}" : "";
                MessageBox.Show(this, $"Ошибка при регистрации:\n{ex.Message}{inner}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                registerBtn.Enabled = true;
            }
        }

        private static async Task InsertUserToDatabase(string login, string email, string passwordHash,
            string fullName, string phone, DateTime regDate)
        {
            // Гарантируем, что справочники Roles и BonusLevels заполнены
            await DbInitializer.EnsureSeededAsync();

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            // Проверка дубликата в БД
            var exists = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM dbo.Users WHERE login = @Login",
                new { Login = login });

            if (exists > 0)
                throw new InvalidOperationException($"Пользователь с логином '{login}' уже существует в базе данных.");

            // Ищем роль "клиент", если нет — берём первую попавшуюся или 1
            int roleId = await connection.ExecuteScalarAsync<int?>(@"
                SELECT TOP 1 id FROM dbo.Roles 
                WHERE LOWER(name) IN (N'клиент', N'client', N'пользователь', N'user')")
                ?? await connection.ExecuteScalarAsync<int?>("SELECT TOP 1 id FROM dbo.Roles ORDER BY id")
                ?? 1;

            // Ищем уровень "Базовый", если нет — берём первый попавшийся id из BonusLevels
            int bonusLevelId = await connection.ExecuteScalarAsync<int?>(@"
                SELECT TOP 1 id FROM dbo.BonusLevels 
                WHERE LOWER(name) LIKE N'%базов%'")
                ?? await connection.ExecuteScalarAsync<int?>("SELECT TOP 1 id FROM dbo.BonusLevels ORDER BY id")
                ?? 1;

            await connection.ExecuteAsync(@"
                INSERT INTO dbo.Users (login, email, password_hash, full_name, phone, role_id, registration_date, bonus_level_id)
                VALUES (@Login, @Email, @PasswordHash, @FullName, @Phone, @RoleId, @RegDate, @BonusLevelId)",
                new
                {
                    Login = login,
                    Email = email,
                    PasswordHash = passwordHash,
                    FullName = fullName,
                    Phone = phone,
                    RoleId = roleId,
                    RegDate = regDate,
                    BonusLevelId = bonusLevelId
                });
        }

        private string FindUsersExcelPath()
        {
            const string fileName = "Cinema_Users_import.xlsx";

            foreach (var startDir in new[] { Application.StartupPath, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(startDir);
                for (int i = 0; i < 7 && dir != null; i++)
                {
                    var direct = Path.Combine(dir.FullName, fileName);
                    if (File.Exists(direct)) return direct;

                    var inData = Path.Combine(dir.FullName, "Data", fileName);
                    if (File.Exists(inData)) return inData;

                    dir = dir.Parent;
                }
            }
            return null;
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