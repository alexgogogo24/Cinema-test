using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cinema;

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

            var profileBtn = new AvatarButton { Location = new Point(1185, 10) };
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

            int filterX = 12, filterY = 86, stepY = 21;
            foreach (var genre in genres)
            {
                this.Controls.Add(new FilterCheckBox
                {
                    Text = genre,
                    Location = new Point(filterX, filterY),
                    Size = new Size(175, 20)
                });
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
                this.Controls.Add(new FilterCheckBox
                {
                    Text = year,
                    Location = new Point(filterX, filterY),
                    Size = new Size(175, 20)
                });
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

            var ticketsBtn = new PillButton
            {
                Text = "Просмотр билетов",
                Location = new Point(1095, 680),
                Size = new Size(170, 48),
                Font = new Font("Segoe UI", 10F)
            };
            this.Controls.Add(ticketsBtn);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadMoviesAsync();
        }

        private async Task LoadMoviesAsync()
        {
            List<MovieCatalogItem> movies = null;

            try
            {
                movies = await MovieRepository.GetCatalogMoviesAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[Catalog] Ошибка БД: " + ex.Message);
            }

            if (movies == null || movies.Count == 0)
            {
                try
                {
                    await DbInitializer.EnsureSeededAsync();
                    var excelPath = FindFileUpwards("Cinema_Movies_Sessions_import.xlsx");
                    if (excelPath != null)
                    {
                        await ExcelImporter.ImportMoviesAndSessions(excelPath);
                        movies = await MovieRepository.GetCatalogMoviesAsync();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("[Catalog] Автоимпорт: " + ex.Message);
                }
            }

            if (movies == null || movies.Count == 0)
            {
                movies = MovieCatalogData.GetMovies()
                    .Select(m => new MovieCatalogItem
                    {
                        Id = m.Id,
                        Title = m.Title,
                        PosterUrl = m.PosterFileName,
                        Genres = m.Genre,
                        DurationMin = 0,
                        AgeRating = "",
                        AvgRating = null
                    })
                    .ToList();
            }

            PopulateGrid(movies);
        }

        private void PopulateGrid(List<MovieCatalogItem> movies)
        {
            gridPanel.SuspendLayout();
            gridPanel.Controls.Clear();

            int posterWidth = 145;
            int posterHeight = 205;
            int labelHeight = 32;
            int cardHeight = posterHeight + labelHeight;
            int gapX = 20;
            int gapY = 20;
            int startX = 15;
            int startY = 5;
            int cols = 5;

            for (int i = 0; i < movies.Count; i++)
            {
                var movie = movies[i];
                int r = i / cols;
                int c = i % cols;

                var card = new Panel
                {
                    Size = new Size(posterWidth, cardHeight),
                    Location = new Point(startX + c * (posterWidth + gapX), startY + r * (cardHeight + gapY)),
                    BackColor = Color.FromArgb(42, 42, 42),
                    Tag = movie
                };

                var pic = new PictureBox
                {
                    Size = new Size(posterWidth, posterHeight),
                    Location = new Point(0, 0),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    BackColor = Color.FromArgb(35, 35, 35),
                    Cursor = Cursors.Hand,
                    Tag = movie
                };

                var titleLbl = new Label
                {
                    Size = new Size(posterWidth, labelHeight),
                    Location = new Point(0, posterHeight + 2),
                    Text = movie.Title ?? "",
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(42, 42, 42),
                    Font = new Font("Segoe UI", 9F),
                    TextAlign = ContentAlignment.TopCenter,
                    AutoEllipsis = true,
                    AutoSize = false,
                    Cursor = Cursors.Hand,
                    Tag = movie
                };

                EventHandler openDetails = (s, ev) =>
                {
                    var details = new MovieDetailsForm(movie.Id, pic.Image);
                    details.Show();
                    this.Hide();
                };

                pic.Click += openDetails;
                titleLbl.Click += openDetails;
                card.Click += openDetails;

                // 1) Мгновенно ставим локальный poster1..5.png (или poster{id}.png)
                var localImg = PosterService.TryLoadLocalPoster(movie.Id, i + 1);
                if (localImg != null)
                    pic.Image = localImg;

                // 2) Асинхронно пробуем ссылку из БД (poster_url)
                _ = LoadRemotePosterAsync(pic, movie);

                card.Controls.Add(pic);
                card.Controls.Add(titleLbl);
                gridPanel.Controls.Add(card);
            }

            int rows = Math.Max(1, (int)Math.Ceiling(movies.Count / (double)cols));
            int contentHeight = startY + rows * cardHeight + (rows - 1) * gapY + startY;
            gridPanel.Size = new Size(viewportPanel.Width, Math.Max(viewportPanel.Height, contentHeight));
            maxScroll = Math.Max(0, gridPanel.Height - viewportPanel.Height);
            gridPanel.Top = 0;
            scrollY = 0;

            gridPanel.ResumeLayout(true);
            gridPanel.BringToFront();
            gridPanel.Invalidate();
        }

        private async Task LoadRemotePosterAsync(PictureBox pic, MovieCatalogItem movie)
        {
            var urlImg = await PosterService.LoadFromUrlAsync(movie.PosterUrl);
            if (pic.IsDisposed || urlImg == null) return;
            pic.Image = urlImg;
        }

        private static string FindFileUpwards(string fileName)
        {
            foreach (var start in new[] { Application.StartupPath, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(start);
                for (int i = 0; i < 8 && dir != null; i++)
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