using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class SessionsManageForm : Form
    {
        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color ButtonBg = Color.FromArgb(48, 48, 48);

        public SessionsManageForm()
        {
            this.Text = "Папина кассета — Управление сеансами";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(900, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;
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
                Font = new Font("Segoe UI", 14.5F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(42, 12)
            };
            this.Controls.Add(headerLabel);

            var titleLabel = new Label
            {
                Text = "Название",
                Font = new Font("Segoe UI", 14.5F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(215, 12)
            };
            this.Controls.Add(titleLabel);

            var posterBox = new Panel
            {
                Location = new Point(42, 42),
                Size = new Size(220, 270),
                BackColor = Color.FromArgb(145, 0, 255)
            };
            this.Controls.Add(posterBox);

            int startX = 310;
            int startY = 44;
            int btnWidth = 54;
            int btnHeight = 42;
            int gapX = 7;
            int gapY = 14;

            for (int row = 0; row < 2; row++)
            {
                for (int col = 0; col < 7; col++)
                {
                    var sessionBtn = new ShowtimeButton
                    {
                        TimeText = "10:40",
                        PriceText = "500₽",
                        Size = new Size(btnWidth, btnHeight),
                        Location = new Point(
                            startX + col * (btnWidth + gapX),
                            startY + row * (btnHeight + gapY)),
                        Font = new Font("Segoe UI", 10.5F)
                    };
                    this.Controls.Add(sessionBtn);
                }
            }

            int sideX = 750;
            int sideWidth = 112;
            int sideHeight = 42;
            int sideGap = 10;

            var addSessionBtn = new MenuPillButton
            {
                Text = "Добавить сеанс",
                Location = new Point(sideX, 42),
                Size = new Size(sideWidth, sideHeight),
                Font = new Font("Segoe UI", 9F)
            };
            this.Controls.Add(addSessionBtn);

            var deleteSessionBtn = new MenuPillButton
            {
                Text = "Удалить сеанс",
                Location = new Point(sideX, 42 + sideHeight + sideGap),
                Size = new Size(sideWidth, sideHeight),
                Font = new Font("Segoe UI", 9F)
            };
            this.Controls.Add(deleteSessionBtn);

            var editSessionBtn = new MenuPillButton
            {
                Text = "Редактировать\r\nсеанс",
                Location = new Point(sideX, 42 + (sideHeight + sideGap) * 2),
                Size = new Size(sideWidth, sideHeight + 8),
                Font = new Font("Segoe UI", 8.5F)
            };
            this.Controls.Add(editSessionBtn);

            var backBtn = new MenuPillButton
            {
                Text = "Назад",
                Location = new Point(18, 450),
                Size = new Size(105, 46),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(backBtn);
        }

        private class ShowtimeButton : Button
        {
            public string TimeText { get; set; } = "10:40";
            public string PriceText { get; set; } = "500₽";

            private bool isHovered;
            private bool isPressed;

            public ShowtimeButton()
            {
                this.SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.ResizeRedraw,
                    true);
                this.SetStyle(ControlStyles.Selectable, false);

                this.FlatStyle = FlatStyle.Flat;
                this.FlatAppearance.BorderSize = 0;
                this.BackColor = Color.FromArgb(28, 28, 28);
                this.ForeColor = Color.FromArgb(155, 0, 255);
                this.Font = new Font("Segoe UI", 10.5F);
                this.Cursor = Cursors.Hand;
                this.TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                isHovered = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                isHovered = false;
                isPressed = false;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                base.OnMouseDown(mevent);
                if (mevent.Button == MouseButtons.Left)
                {
                    isPressed = true;
                    Invalidate();
                }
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
                pevent.Graphics.Clear(Color.FromArgb(28, 28, 28));

                Color bg = isPressed
                    ? Color.FromArgb(68, 68, 68)
                    : isHovered
                        ? Color.FromArgb(58, 58, 58)
                        : Color.FromArgb(44, 44, 44);

                using var path = CreateRoundedPath(this.ClientRectangle, 6);
                using var brush = new SolidBrush(bg);
                pevent.Graphics.FillPath(brush, path);

                Color textColor = Color.FromArgb(155, 0, 255);

                Rectangle topRect = new Rectangle(0, 2, this.Width, this.Height / 2);
                TextRenderer.DrawText(
                    pevent.Graphics,
                    TimeText,
                    this.Font,
                    topRect,
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                Rectangle bottomRect = new Rectangle(0, this.Height / 2 - 2, this.Width, this.Height / 2);
                TextRenderer.DrawText(
                    pevent.Graphics,
                    PriceText,
                    this.Font,
                    bottomRect,
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private class MenuPillButton : Button
        {
            private bool isHovered;
            private bool isPressed;

            public MenuPillButton()
            {
                this.SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.ResizeRedraw,
                    true);
                this.SetStyle(ControlStyles.Selectable, false);

                this.FlatStyle = FlatStyle.Flat;
                this.FlatAppearance.BorderSize = 0;
                this.BackColor = Color.FromArgb(28, 28, 28);
                this.ForeColor = Color.FromArgb(155, 0, 255);
                this.Font = new Font("Segoe UI", 9F);
                this.Cursor = Cursors.Hand;
                this.TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                isHovered = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                isHovered = false;
                isPressed = false;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                base.OnMouseDown(mevent);
                if (mevent.Button == MouseButtons.Left)
                {
                    isPressed = true;
                    Invalidate();
                }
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
                pevent.Graphics.Clear(Color.FromArgb(28, 28, 28));

                Color bg = isPressed
                    ? Color.FromArgb(64, 64, 64)
                    : isHovered
                        ? Color.FromArgb(56, 56, 56)
                        : Color.FromArgb(48, 48, 48);

                using var path = CreateRoundedPath(this.ClientRectangle, this.Height / 2);
                using var brush = new SolidBrush(bg);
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