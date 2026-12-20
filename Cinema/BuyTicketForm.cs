using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CinemaApp.UI
{
    public class BuyTicketForm : Form
    {
        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);

        public BuyTicketForm()
        {
            this.Text = "Папина кассета — Покупка билета";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(390, 330);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeUI();
        }

        private void InitializeUI()
        {
            var headerLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(55, 15)
            };
            this.Controls.Add(headerLabel);

            var movieTitleLabel = new Label
            {
                Text = "Название",
                Font = new Font("Segoe UI", 13.5F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(55, 60)
            };
            this.Controls.Add(movieTitleLabel);

            var showtimeBadge = new TimePriceBadge
            {
                TimeText = "10:40",
                PriceText = "500₽",
                Location = new Point(55, 98),
                Size = new Size(66, 62)
            };
            this.Controls.Add(showtimeBadge);

            int buyWidth = 235;
            int buyHeight = 65;
            var buyButton = new PillButton
            {
                Text = "Купить",
                Size = new Size(buyWidth, buyHeight),
                Location = new Point((this.ClientSize.Width - buyWidth) / 2, 175),
                Font = new Font("Segoe UI", 13F)
            };
            this.Controls.Add(buyButton);

            int backWidth = 112;
            int backHeight = 58;
            var backButton = new PillButton
            {
                Text = "Назад",
                Size = new Size(backWidth, backHeight),
                Location = new Point((this.ClientSize.Width - backWidth) / 2, 250),
                Font = new Font("Segoe UI", 13F)
            };
            this.Controls.Add(backButton);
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

        private class PillButton : Button
        {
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
                this.Font = new Font("Segoe UI", 13F);
                this.Cursor = Cursors.Hand;
                this.TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

                using var path = CreateRoundedPath(this.ClientRectangle, this.Height / 2);
                using var brush = new SolidBrush(Color.FromArgb(48, 48, 48));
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

        private class TimePriceBadge : Control
        {
            public string TimeText { get; set; } = "10:40";
            public string PriceText { get; set; } = "500₽";

            public TimePriceBadge()
            {
                this.SetStyle(
                    ControlStyles.SupportsTransparentBackColor |
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.ResizeRedraw,
                    true);

                this.BackColor = Color.Transparent;
                this.Font = new Font("Segoe UI", 11.5F);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

                using var path = CreateRoundedPath(this.ClientRectangle, 8);
                using var bgBrush = new SolidBrush(Color.FromArgb(42, 42, 42));
                e.Graphics.FillPath(bgBrush, path);

                Color textColor = Color.FromArgb(155, 0, 255);

                Rectangle topRect = new Rectangle(0, 5, this.Width, this.Height / 2);
                TextRenderer.DrawText(
                    e.Graphics,
                    TimeText,
                    this.Font,
                    topRect,
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                Rectangle bottomRect = new Rectangle(0, this.Height / 2 - 2, this.Width, this.Height / 2);
                TextRenderer.DrawText(
                    e.Graphics,
                    PriceText,
                    this.Font,
                    bottomRect,
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }
}