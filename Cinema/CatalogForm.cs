using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class CatalogForm : Form
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        private Panel viewportPanel;
        private Panel gridPanel;
        private int scrollY = 0;
        private int maxScroll = 0;

        public CatalogForm()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            InitializeUI();
        }

        private void InitializeUI()
        {
            this.Text = "Папина кассета — Каталог";
            this.ClientSize = new Size(1280, 760);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 20F),
                ForeColor = Color.FromArgb(155, 0, 255),
                AutoSize = true,
                Location = new Point(55, 16)
            };
            this.Controls.Add(titleLabel);

            var searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск",
                Location = new Point(385, 14),
                Size = new Size(700, 38)
            };
            this.Controls.Add(searchBox);

            var profileBtn = new AvatarButton
            {
                Location = new Point(1185, 10)
            };
            this.Controls.Add(profileBtn);

            var genresHeader = new Label
            {
                Text = "Жанры",
                Font = new Font("Segoe UI", 15F),
                ForeColor = Color.FromArgb(155, 0, 255),
                AutoSize = true,
                Location = new Point(12, 55)
            };
            this.Controls.Add(genresHeader);

            string[] genres =
            {
                "Боевик", "Комедия", "Драма", "Ужасы", "Фантастика",
                "Фэнтези", "Триллер", "Детектив", "Мелодрама", "Приключения",
                "Мультфильм", "Криминал", "Военный", "Исторический", "Документальный",
                "Семейный", "Спорт", "Музыка", "Биография"
            };

            int filterX = 12;
            int filterY = 86;
            int stepY = 21;

            foreach (var genre in genres)
            {
                var cb = new FilterCheckBox
                {
                    Text = genre,
                    Location = new Point(filterX, filterY),
                    Size = new Size(175, 20)
                };
                this.Controls.Add(cb);
                filterY += stepY;
            }

            filterY += 8;

            var yearsHeader = new Label
            {
                Text = "Год",
                Font = new Font("Segoe UI", 14F),
                ForeColor = Color.FromArgb(155, 0, 255),
                AutoSize = true,
                Location = new Point(12, filterY)
            };
            this.Controls.Add(yearsHeader);
            filterY += 28;

            string[] years = { "2026 - 2020", "2019 - 2010", "2009 - 2000", "1999 - 1990", "1989 - 1980" };
            foreach (var year in years)
            {
                var cb = new FilterCheckBox
                {
                    Text = year,
                    Location = new Point(filterX, filterY),
                    Size = new Size(175, 20)
                };
                this.Controls.Add(cb);
                filterY += stepY;
            }

            var movieContainer = new RoundedPanel
            {
                Location = new Point(195, 68),
                Size = new Size(890, 665),
                BackColor = Color.FromArgb(42, 42, 42),
                CornerRadius = 25
            };
            this.Controls.Add(movieContainer);

            viewportPanel = new Panel
            {
                Location = new Point(25, 20),
                Size = new Size(840, 625),
                BackColor = Color.FromArgb(42, 42, 42),
                AutoScroll = false
            };
            movieContainer.Controls.Add(viewportPanel);

            gridPanel = new Panel
            {
                Location = new Point(0, 0),
                BackColor = Color.FromArgb(42, 42, 42)
            };
            viewportPanel.Controls.Add(gridPanel);

            int posterWidth = 145;
            int posterHeight = 205;
            int gapX = 20;
            int gapY = 30;
            int startX = 15;
            int startY = 5;
            int cols = 5;
            int rows = 5;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    var posterBtn = new PosterButton
                    {
                        Size = new Size(posterWidth, posterHeight),
                        Location = new Point(startX + c * (posterWidth + gapX), startY + r * (posterHeight + gapY))
                    };
                    gridPanel.Controls.Add(posterBtn);
                }
            }

            int contentHeight = startY + rows * posterHeight + (rows - 1) * gapY + startY;
            gridPanel.Size = new Size(viewportPanel.Width, contentHeight);
            maxScroll = Math.Max(0, gridPanel.Height - viewportPanel.Height);

            var ticketsBtn = new PillButton
            {
                Text = "Просмотр билетов",
                Location = new Point(1095, 680),
                Size = new Size(170, 48),
                Font = new Font("Segoe UI", 10F)
            };
            this.Controls.Add(ticketsBtn);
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
                    gridPanel.Top = -scrollY;
                }
                return;
            }
            base.WndProc(ref m);
        }
    }
}