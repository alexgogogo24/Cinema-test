using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cinema;
using Cinema.Shared;

namespace CinemaApp.UI
{
    public class UserForm : Form
    {
        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color PanelColor = Color.FromArgb(42, 42, 42);

        private readonly int _userId;

        private Label _loginValue;
        private Label _fullNameValue;
        private Label _emailValue;
        private Label _phoneValue;
        private Label _roleValue;
        private Label _bonusCardValue;
        private Label _bonusLevelValue;
        private Label _regDateValue;

        public int UserId
        {
            get => _userId;
            set { }
        }

        public UserForm() : this(0) { }

        public UserForm(int userId)
        {
            _userId = userId > 0 ? userId : UserSession.UserId;

            this.Text = "Папина кассета — Профиль";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(900, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeUI();
        }

        private void InitializeUI()
        {
            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(80, 10)
            };
            this.Controls.Add(titleLabel);

            var mainPanel = new RoundedPanel
            {
                Location = new Point(125, 50),
                Size = new Size(655, 430),
                BackColor = PanelColor,
                CornerRadius = 18
            };
            this.Controls.Add(mainPanel);

            int y = 25;
            int step = 46;

            AddRow(mainPanel, "Логин:", ref y, step, out _loginValue);
            AddRow(mainPanel, "ФИО:", ref y, step, out _fullNameValue);
            AddRow(mainPanel, "Email:", ref y, step, out _emailValue);
            AddRow(mainPanel, "Телефон:", ref y, step, out _phoneValue);
            AddRow(mainPanel, "Роль:", ref y, step, out _roleValue);
            AddRow(mainPanel, "Бонусная карта:", ref y, step, out _bonusCardValue);
            AddRow(mainPanel, "Уровень карты:", ref y, step, out _bonusLevelValue);
            AddRow(mainPanel, "Дата регистрации:", ref y, step, out _regDateValue);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(12, 495),
                Size = new Size(90, 45),
                Font = new Font("Segoe UI", 11F)
            };
            backBtn.Click += (s, e) => NavigateBack();
            this.Controls.Add(backBtn);
        }

        private void AddRow(Control parent, string caption, ref int y, int step, out Label valueLabel)
        {
            var captionLabel = new Label
            {
                Text = caption,
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(200, 200, 200),
                BackColor = PanelColor,
                AutoSize = false,
                Size = new Size(180, 30),
                Location = new Point(25, y),
                TextAlign = ContentAlignment.MiddleLeft
            };
            parent.Controls.Add(captionLabel);

            valueLabel = new Label
            {
                Text = "—",
                Font = new Font("Segoe UI", 11F),
                ForeColor = PurpleAccent,
                BackColor = PanelColor,
                AutoSize = false,
                Size = new Size(410, 30),
                Location = new Point(215, y),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            parent.Controls.Add(valueLabel);

            y += step;
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadProfileAsync();
        }

        private async Task LoadProfileAsync()
        {
            if (_userId <= 0)
            {
                MessageBox.Show(this, "Требуется вход в аккаунт.", "Профиль",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var profile = await UserProfileRepository.GetAsync(_userId);
                if (profile == null)
                {
                    MessageBox.Show(this, "Профиль пользователя не найден.", "Профиль",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _loginValue.Text = profile.Login ?? "—";
                _fullNameValue.Text = profile.FullName ?? "—";
                _emailValue.Text = profile.Email ?? "—";
                _phoneValue.Text = string.IsNullOrWhiteSpace(profile.Phone) ? "—" : profile.Phone;
                _roleValue.Text = string.IsNullOrWhiteSpace(profile.RoleName) ? "—" : profile.RoleName;
                _bonusCardValue.Text = string.IsNullOrWhiteSpace(profile.BonusCard) ? "—" : profile.BonusCard;
                _bonusLevelValue.Text = string.IsNullOrWhiteSpace(profile.BonusLevelName) ? "—" : profile.BonusLevelName;
                _regDateValue.Text = profile.RegistrationDate.HasValue
                    ? profile.RegistrationDate.Value.ToString("dd.MM.yyyy")
                    : "—";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Ошибка загрузки профиля с сервера API:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void NavigateBack()
        {
            var parent = Application.OpenForms.OfType<UserTicketsForm>().FirstOrDefault(f => !f.IsDisposed);

            if (parent != null)
            {
                parent.Show();
                parent.BringToFront();
                parent.Activate();
            }
            else
            {
                parent = new UserTicketsForm();
                parent.Show();
            }

            if (Application.OpenForms.Count > 0 && ReferenceEquals(Application.OpenForms[0], this))
                this.Hide();
            else
                this.Close();
        }

        private class RoundedPanel : Panel
        {
            public int CornerRadius { get; set; } = 18;

            public RoundedPanel()
            {
                this.SetStyle(
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.ResizeRedraw |
                    ControlStyles.OptimizedDoubleBuffer,
                    true);
            }

            protected override void OnResize(EventArgs eventargs)
            {
                base.OnResize(eventargs);
                if (this.Width > 0 && this.Height > 0)
                {
                    using var path = CreateRoundedPath(this.ClientRectangle, CornerRadius);
                    this.Region = new Region(path);
                }
            }
        }

        private class PillButton : Button
        {
            private bool isHovered;
            private bool isPressed;

            public PillButton()
            {
                this.SetStyle(
                    ControlStyles.SupportsTransparentBackColor |
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.AllPaintingInWmPaint,
                    true);
                this.SetStyle(ControlStyles.Selectable, false);

                this.FlatStyle = FlatStyle.Flat;
                this.FlatAppearance.BorderSize = 0;
                this.BackColor = Color.Transparent;
                this.ForeColor = Color.FromArgb(155, 0, 255);
                this.Font = new Font("Segoe UI", 11F);
                this.Cursor = Cursors.Hand;
                this.TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); isHovered = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); isHovered = false; isPressed = false; Invalidate(); }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                base.OnMouseDown(mevent);
                if (mevent.Button == MouseButtons.Left) { isPressed = true; Invalidate(); }
            }

            protected override void OnMouseUp(MouseEventArgs mevent) { base.OnMouseUp(mevent); isPressed = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

                Color bgColor = isPressed
                    ? Color.FromArgb(62, 62, 62)
                    : isHovered
                        ? Color.FromArgb(56, 56, 56)
                        : Color.FromArgb(48, 48, 48);

                using var path = CreateRoundedPath(this.ClientRectangle, this.Height / 2);
                using var brush = new SolidBrush(bgColor);
                pevent.Graphics.FillPath(brush, path);

                TextRenderer.DrawText(
                    pevent.Graphics,
                    this.Text,
                    this.Font,
                    this.ClientRectangle,
                    this.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            if (rect.Width <= 0 || rect.Height <= 0)
                return path;

            int r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2);
            int d = r * 2;

            if (d <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}