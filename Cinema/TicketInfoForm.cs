using Cinema.Shared;
using Microsoft.Extensions.Configuration;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CinemaApp.UI
{
    public class TicketInfoForm : Form
    {
        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color PanelColor = Color.FromArgb(42, 42, 42);

        // Ссылки на value-лейблы (правый столбец)
        private Label _fioValue;
        private Label _nickValue;
        private Label _movieValue;
        private Label _sessionValue;
        private Label _priceValue;
        private Label _classValue;

        // Админские данные (передаются из TicketsEditForm)
        public TicketEditItem AdminTicket { get; set; }

        public TicketInfoForm()
        {
            this.Text = "Папина кассета — Информация о билете";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1120, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeUI();
        }

        // Конструктор для просмотра из редактора билетов (админ)
        public TicketInfoForm(TicketEditItem ticket) : this()
        {
            AdminTicket = ticket;
            this.Text = $"Папина кассета — Билет #{ticket.Id}";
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
                Location = new Point(140, 25)
            };
            this.Controls.Add(titleLabel);

            var infoPanel = new RoundedPanel
            {
                Location = new Point(140, 130),
                Size = new Size(845, 275),
                BackColor = PanelColor,
                CornerRadius = 20
            };
            this.Controls.Add(infoPanel);

            int captionX = 45;
            int valueX = 280;
            int y = 22;
            int stepY = 41;

            _fioValue = AddInfoRow(infoPanel, "ФИО:", captionX, valueX, ref y, stepY);
            _nickValue = AddInfoRow(infoPanel, "Ник:", captionX, valueX, ref y, stepY);
            _movieValue = AddInfoRow(infoPanel, "Название фильма:", captionX, valueX, ref y, stepY);
            _sessionValue = AddInfoRow(infoPanel, "Время сеанса:", captionX, valueX, ref y, stepY);
            _priceValue = AddInfoRow(infoPanel, "Стоимость билета:", captionX, valueX, ref y, stepY);
            _classValue = AddInfoRow(infoPanel, "Класс билета:", captionX, valueX, ref y, stepY);

            var backButton = new PillButton
            {
                Text = "Назад",
                Location = new Point(25, 545),
                Size = new Size(115, 58),
                Font = new Font("Segoe UI", 14F)
            };
            backButton.Click += (s, e) => this.Close();
            this.Controls.Add(backButton);
        }

        // Создаёт пару «заголовок : значение» и возвращает лейбл значения
        private static Label AddInfoRow(Panel panel, string caption, int captionX, int valueX, ref int y, int step)
        {
            var captionLabel = new Label
            {
                Text = caption,
                Font = new Font("Segoe UI", 12.5F),
                ForeColor = Color.FromArgb(155, 0, 255),
                BackColor = panel.BackColor,
                AutoSize = true,
                Location = new Point(captionX, y)
            };
            panel.Controls.Add(captionLabel);

            var valueLabel = new Label
            {
                Text = "—",
                Font = new Font("Segoe UI", 12.5F),
                ForeColor = Color.White,
                BackColor = panel.BackColor,
                AutoSize = true,
                Location = new Point(valueX, y)
            };
            panel.Controls.Add(valueLabel);

            y += step;
            return valueLabel;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (AdminTicket != null)
            {
                ShowAdminTicketInfo(AdminTicket);
                return;
            }

            // Если когда-нибудь появится загрузка по TicketId — здесь
            // await LoadTicketAsync(TicketId);
        }

        // Заполняет value-лейблы данными из TicketEditItem
        private void ShowAdminTicketInfo(TicketEditItem t)
        {
            _fioValue.Text = string.IsNullOrWhiteSpace(t.FullName) ? "—" : t.FullName;
            _nickValue.Text = string.IsNullOrWhiteSpace(t.Login) ? "—" : t.Login;
            _movieValue.Text = $"Заказ #{t.OrderId}";
            _sessionValue.Text = $"Ряд {t.RowNumber}, Место {t.SeatNumber}";
            _priceValue.Text = $"{t.Price:0.00} ₽";
            _classValue.Text = string.IsNullOrWhiteSpace(t.SeatType) ? "Стандарт" : t.SeatType;
        }

        // ================== КАСТОМНЫЕ КОНТРОЛЫ ==================

        private class RoundedPanel : Panel
        {
            public int CornerRadius { get; set; } = 20;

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
                this.Font = new Font("Segoe UI", 14F);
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

            protected override void OnMouseUp(MouseEventArgs mevent)
            {
                base.OnMouseUp(mevent);
                isPressed = false;
                Invalidate();
            }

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