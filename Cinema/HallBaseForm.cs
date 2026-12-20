using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CinemaApp.UI
{
    public abstract class HallBaseForm : Form
    {
        protected readonly Color PurpleColor = Color.FromArgb(155, 0, 255);
        protected readonly Color VipBlueColor = Color.FromArgb(0, 153, 255);
        protected readonly Color ScreenColor = Color.FromArgb(55, 55, 55);
        protected readonly Color BgColor = Color.FromArgb(28, 28, 28);

        protected abstract int RowsCount { get; }
        protected abstract int SeatsPerRow { get; }
        protected abstract int[] VipRows { get; }

        protected HallBaseForm(string title)
        {
            this.Text = title;
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1280, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeHallUI();
        }

        private void InitializeHallUI()
        {
            int screenWidth = 640;
            int screenHeight = 60;
            var screenPanel = new Panel
            {
                Size = new Size(screenWidth, screenHeight),
                Location = new Point((this.ClientSize.Width - screenWidth) / 2, 20),
                BackColor = ScreenColor
            };
            this.Controls.Add(screenPanel);

            var backButton = new HallPillButton
            {
                Text = "Назад",
                Size = new Size(110, 48),
                Location = new Point(24, 100),
                Font = new Font("Segoe UI", 13F)
            };
            this.Controls.Add(backButton);

            int diameter = 34;
            int gapX = 16;
            int gapY = 20;

            int gridWidth = SeatsPerRow * diameter + (SeatsPerRow - 1) * gapX;
            int gridHeight = RowsCount * diameter + (RowsCount - 1) * gapY;

            int startX = (this.ClientSize.Width - gridWidth) / 2;
            int areaTop = 170;
            int areaHeight = this.ClientSize.Height - areaTop - 20;
            int startY = areaTop + Math.Max(0, (areaHeight - gridHeight) / 2);

            for (int r = 1; r <= RowsCount; r++)
            {
                bool isVip = Array.IndexOf(VipRows, r) >= 0;

                for (int c = 1; c <= SeatsPerRow; c++)
                {
                    var seat = new SeatCircleButton
                    {
                        Size = new Size(diameter, diameter),
                        Location = new Point(
                            startX + (c - 1) * (diameter + gapX),
                            startY + (r - 1) * (diameter + gapY)),
                        FillColor = isVip ? VipBlueColor : PurpleColor,
                        Name = $"Seat_r{r}_c{c}"
                    };
                    this.Controls.Add(seat);
                }
            }
        }
    }

    public class SeatCircleButton : Button
    {
        public Color FillColor { get; set; } = Color.FromArgb(155, 0, 255);

        public SeatCircleButton()
        {
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.Cursor = Cursors.Hand;
            this.TabStop = false;
            this.Text = "";

            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw,
                true);
            this.SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(Color.FromArgb(28, 28, 28));

            using var brush = new SolidBrush(FillColor);
            pevent.Graphics.FillEllipse(brush, 0, 0, this.Width - 1, this.Height - 1);
        }
    }

    public class HallPillButton : Button
    {
        public HallPillButton()
        {
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.ForeColor = Color.FromArgb(155, 0, 255);
            this.Font = new Font("Segoe UI", 12F);
            this.Cursor = Cursors.Hand;
            this.TabStop = false;

            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint,
                true);
            this.SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(Color.FromArgb(28, 28, 28));

            using var path = GetRoundedPath(this.ClientRectangle, this.Height / 2);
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