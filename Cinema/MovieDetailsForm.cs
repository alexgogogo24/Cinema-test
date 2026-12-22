using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class MovieDetailsForm : Form
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private Panel viewportPanel;
        private Panel contentPanel;
        private int scrollY = 0;
        private int maxScroll = 0;

        public MovieDetailsForm()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            InitializeUI();
        }

        private void InitializeUI()
        {
            this.Text = "Папина кассета — Информация о фильме";
            this.ClientSize = new Size(1328, 784);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            viewportPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(28, 28, 28),
                AutoScroll = false
            };
            this.Controls.Add(viewportPanel);

            contentPanel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(1328, 1400),
                BackColor = Color.FromArgb(28, 28, 28)
            };
            viewportPanel.Controls.Add(contentPanel);

            var headerLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 16F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(68, 18)
            };
            contentPanel.Controls.Add(headerLabel);

            var posterBox = new PosterBox
            {
                Location = new Point(68, 66),
                Size = new Size(335, 400)
            };
            contentPanel.Controls.Add(posterBox);

            var genreLabel = new Label
            {
                Text = "Жанр",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(70, 492)
            };
            contentPanel.Controls.Add(genreLabel);

            var durationLabel = new Label
            {
                Text = "Длительность",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(70, 526)
            };
            contentPanel.Controls.Add(durationLabel);

            var titleLabel = new Label
            {
                Text = "Название",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(505, 66)
            };
            contentPanel.Controls.Add(titleLabel);

            var yearLabel = new Label
            {
                Text = "Год",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(505, 98)
            };
            contentPanel.Controls.Add(yearLabel);

            string longDescription = string.Join(" ", new[]
            {
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание",
                "Описание Описание Описание Описание Описание Описание"
            });

            var descriptionLabel = new Label
            {
                Text = longDescription,
                Font = new Font("Segoe UI", 15.5F),
                ForeColor = PurpleAccent,
                AutoSize = false,
                Size = new Size(790, 310),
                Location = new Point(505, 145)
            };
            contentPanel.Controls.Add(descriptionLabel);

            var ticketsLeftLabel = new Label
            {
                Text = "Осталось билетов",
                Font = new Font("Segoe UI", 9F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(1120, 526)
            };
            contentPanel.Controls.Add(ticketsLeftLabel);

            int startX = 68;
            int startY = 566;
            int btnWidth = 76;
            int btnHeight = 52;
            int gapX = 8;

            for (int i = 0; i < 14; i++)
            {
                var showtimeBtn = new ShowtimeButton
                {
                    TimeText = "10:40",
                    PriceText = "500₽",
                    Size = new Size(btnWidth, btnHeight),
                    Location = new Point(startX + i * (btnWidth + gapX), startY)
                };
                contentPanel.Controls.Add(showtimeBtn);
            }

            var backButton = new DarkPillButton
            {
                Text = "Назад",
                Location = new Point(68, 680),
                Size = new Size(145, 56)
            };
            contentPanel.Controls.Add(backButton);

            var reviewsHeader = new Label
            {
                Text = "Отзывы",
                Font = new Font("Segoe UI", 18F),
                ForeColor = PurpleAccent,
                AutoSize = true,
                Location = new Point(68, 790)
            };
            contentPanel.Controls.Add(reviewsHeader);

            for (int i = 0; i < 4; i++)
            {
                var reviewPanel = new RoundedPanel
                {
                    Size = new Size(1180, 110),
                    Location = new Point(68, 840 + i * 130),
                    BackColor = Color.FromArgb(42, 42, 42),
                    CornerRadius = 15
                };

                var reviewText = new Label
                {
                    Text = $"Отзыв #{i + 1}: Сюда данные из таблицы",
                    Font = new Font("Segoe UI", 12F),
                    ForeColor = Color.FromArgb(210, 210, 210),
                    AutoSize = true,
                    BackColor = Color.Transparent,
                    Location = new Point(25, 25)
                };

                reviewPanel.Controls.Add(reviewText);
                contentPanel.Controls.Add(reviewPanel);
            }

            maxScroll = Math.Max(0, contentPanel.Height - viewportPanel.Height);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEWHEEL)
            {
                int delta = (short)((long)m.WParam >> 16);
                if (maxScroll > 0)
                {
                    scrollY -= Math.Sign(delta) * 65;
                    scrollY = Math.Clamp(scrollY, 0, maxScroll);
                    contentPanel.Top = -scrollY;
                }
                return;
            }
            base.WndProc(ref m);
        }
    }

    public class PosterBox : Control
    {
        public PosterBox()
        {
            this.BackColor = Color.FromArgb(145, 0, 255);
            this.BackgroundImageLayout = ImageLayout.Stretch;
        }
    }

    public class ShowtimeButton : Button
    {
        public string TimeText { get; set; } = "10:40";
        public string PriceText { get; set; } = "500₽";

        public ShowtimeButton()
        {
            this.Size = new Size(76, 52);
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.BackColor = Color.Transparent;
            this.ForeColor = Color.FromArgb(155, 0, 255);
            this.Font = new Font("Segoe UI", 12F);
            this.Cursor = Cursors.Hand;
            this.TabStop = false;

            this.SetStyle(
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint,
                true);
            this.SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

            using var path = RoundedTextBox.GetRoundedRectPath(this.ClientRectangle, 8);
            using var bgBrush = new SolidBrush(Color.FromArgb(38, 38, 38));
            pevent.Graphics.FillPath(bgBrush, path);

            Rectangle topRect = new Rectangle(0, 4, this.Width, this.Height / 2);
            TextRenderer.DrawText(
                pevent.Graphics,
                TimeText,
                this.Font,
                topRect,
                this.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            Rectangle bottomRect = new Rectangle(0, this.Height / 2 - 2, this.Width, this.Height / 2);
            TextRenderer.DrawText(
                pevent.Graphics,
                PriceText,
                this.Font,
                bottomRect,
                this.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    public class DarkPillButton : Button
    {
        public DarkPillButton()
        {
            this.Size = new Size(145, 56);
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.BackColor = Color.Transparent;
            this.ForeColor = Color.FromArgb(155, 0, 255);
            this.Font = new Font("Segoe UI", 15F);
            this.Cursor = Cursors.Hand;
            this.TabStop = false;

            this.SetStyle(
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint,
                true);
            this.SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

            using var path = RoundedTextBox.GetRoundedRectPath(this.ClientRectangle, this.Height / 2);
            using var brush = new SolidBrush(Color.FromArgb(44, 44, 44));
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
}