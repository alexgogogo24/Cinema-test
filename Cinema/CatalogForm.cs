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

        private List<MovieCatalogItem> _allMovies = new List<MovieCatalogItem>();
        private readonly List<FilterCheckBox> _genreCheckBoxes = new List<FilterCheckBox>();
        private readonly List<(FilterCheckBox Box, int MinYear, int MaxYear)> _yearCheckBoxes =
            new List<(FilterCheckBox, int, int)>();

        private RoundedTextBox _searchBox;
        private System.Windows.Forms.Timer _searchTimer;
        private AvatarButton _profileBtn;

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

            _searchTimer = new System.Windows.Forms.Timer { Interval = 250 };
            _searchTimer.Tick += (s, e) =>
            {
                _searchTimer.Stop();
                ApplyFilters();
            };

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 20F),
                ForeColor = Color.FromArgb(155, 0, 255),
                AutoSize = true,
                Location = new Point(55, 16)
            };
            this.Controls.Add(titleLabel);

            _searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск по названию",
                Location = new Point(385, 14),
                Size = new Size(700, 38)
            };
            AttachSearchEvents(_searchBox);
            this.Controls.Add(_searchBox);

            // Кнопка профиля / аккаунта
            _profileBtn = new AvatarButton { Location = new Point(1185, 10) };
            _profileBtn.Click += ProfileBtn_Click;

            // Если зашёл гость — кнопка аккаунта не работает (отключена)
            if (UserSession.IsGuest || UserSession.UserId <= 0)
                _profileBtn.Enabled = false;

            this.Controls.Add(_profileBtn);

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
                var cb = new FilterCheckBox
                {
                    Text = genre,
                    Location = new Point(filterX, filterY),
                    Size = new Size(175, 20)
                };
                cb.CheckedChanged += (s, e) => ApplyFilters();
                _genreCheckBoxes.Add(cb);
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
            foreach (var yearRange in years)
            {
                var cb = new FilterCheckBox
                {
                    Text = yearRange,
                    Location = new Point(filterX, filterY),
                    Size = new Size(175, 20)
                };

                if (TryParseYearRange(yearRange, out int minYear, out int maxYear))
                {
                    cb.CheckedChanged += (s, e) => ApplyFilters();
                    _yearCheckBoxes.Add((cb, minYear, maxYear));
                }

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

            var ticketsBtn = new PillButton
            {
                Text = "Просмотр билетов",
                Location = new Point(1095, 680),
                Size = new Size(170, 48),
                Font = new Font("Segoe UI", 10F)
            };
            this.Controls.Add(ticketsBtn);
        }

        // ================== КНОПКА АККАУНТА ==================
        private async void ProfileBtn_Click(object sender, EventArgs e)
        {
            // Гость: кнопка не работает
            if (UserSession.IsGuest || UserSession.UserId <= 0)
                return;

            _profileBtn.Enabled = false;
            try
            {
                // Сверяемся с БД: dbo.Users + dbo.Roles
                var role = await RoleService.GetUserRoleFromDbAsync(UserSession.UserId);

                switch (role)
                {
                    // Администратор -> AdminMenuForm
                    case UserRoleType.Admin:
                        var adminForm = new AdminMenuForm();
                        adminForm.Show();
                        this.Hide();
                        break;

                    // Кассир и Клиент -> UserTicketsForm
                    case UserRoleType.Cashier:
                    case UserRoleType.Client:
                        var userTicketsForm = new UserTicketsForm();
                        userTicketsForm.Show();
                        this.Hide();
                        break;

                    case UserRoleType.Guest:
                    default:
                        MessageBox.Show(this, "Не удалось определить роль пользователя в базе данных.",
                            "Доступ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        break;
                }
            }
            finally
            {
                if (!this.IsDisposed)
                    _profileBtn.Enabled = true;
            }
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
                        await FullDatabaseImporter.ImportAllAsync(Path.GetDirectoryName(excelPath));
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
                        AvgRating = null,
                        ReleaseYear = m.Year
                    })
                    .ToList();
            }

            _allMovies = movies;
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (_allMovies == null) return;

            IEnumerable<MovieCatalogItem> query = _allMovies;

            var selectedGenres = _genreCheckBoxes
                .Where(cb => cb.Checked)
                .Select(cb => cb.Text?.Trim())
                .Where(g => !string.IsNullOrWhiteSpace(g))
                .ToList();

            if (selectedGenres.Count > 0)
                query = query.Where(movie => MatchesAnyGenre(movie.Genres, selectedGenres));

            var selectedYearRanges = _yearCheckBoxes
                .Where(x => x.Box.Checked)
                .ToList();

            if (selectedYearRanges.Count > 0)
            {
                query = query.Where(movie =>
                    movie.ReleaseYear.HasValue &&
                    selectedYearRanges.Any(range =>
                        movie.ReleaseYear.Value >= range.MinYear &&
                        movie.ReleaseYear.Value <= range.MaxYear));
            }

            var searchText = GetInputText(_searchBox)?.Trim();
            if (!string.IsNullOrWhiteSpace(searchText) &&
                !string.Equals(searchText, "Поиск по названию", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(movie =>
                    !string.IsNullOrWhiteSpace(movie.Title) &&
                    movie.Title.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            var result = query
                .OrderByDescending(m => m.ReleaseYear ?? int.MinValue)
                .ThenBy(m => m.Title, StringComparer.OrdinalIgnoreCase)
                .ToList();

            PopulateGrid(result);
        }

        private static bool TryParseYearRange(string text, out int minYear, out int maxYear)
        {
            minYear = 0;
            maxYear = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;

            var parts = text.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length != 2) return false;

            if (!int.TryParse(parts[0], out int a) || !int.TryParse(parts[1], out int b))
                return false;

            minYear = Math.Min(a, b);
            maxYear = Math.Max(a, b);
            return true;
        }

        private static bool MatchesAnyGenre(string movieGenres, List<string> selectedGenres)
        {
            if (string.IsNullOrWhiteSpace(movieGenres)) return false;

            var parts = movieGenres
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)
                .ToList();

            return parts.Any(part =>
                selectedGenres.Any(sel =>
                    string.Equals(part, sel, StringComparison.OrdinalIgnoreCase)));
        }

        private void PopulateGrid(List<MovieCatalogItem> movies)
        {
            gridPanel.SuspendLayout();
            ClearGridPanel();

            if (movies.Count == 0)
            {
                var emptyLabel = new Label
                {
                    Text = "Фильмы по заданным параметрам не найдены.",
                    ForeColor = Color.FromArgb(180, 180, 180),
                    Font = new Font("Segoe UI", 12F),
                    AutoSize = true,
                    Location = new Point(20, 20),
                    BackColor = Color.FromArgb(42, 42, 42)
                };
                gridPanel.Controls.Add(emptyLabel);
                gridPanel.Size = new Size(viewportPanel.Width, viewportPanel.Height);
                maxScroll = 0;
                scrollY = 0;
                gridPanel.Top = 0;
                gridPanel.ResumeLayout(true);
                return;
            }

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

                int originalIndex = _allMovies.IndexOf(movie) + 1;
                if (originalIndex <= 0) originalIndex = i + 1;

                var localImg = PosterService.TryLoadLocalPoster(movie.Id, originalIndex);
                if (localImg != null)
                    pic.Image = localImg;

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

        private void ClearGridPanel()
        {
            var oldControls = gridPanel.Controls.Cast<Control>().ToList();
            gridPanel.Controls.Clear();

            foreach (var c in oldControls)
            {
                foreach (var pb in FindPictureBoxes(c))
                    pb.Image?.Dispose();
                c.Dispose();
            }
        }

        private static IEnumerable<PictureBox> FindPictureBoxes(Control control)
        {
            if (control is PictureBox pb)
                yield return pb;

            foreach (Control child in control.Controls)
                foreach (var found in FindPictureBoxes(child))
                    yield return found;
        }

        private async Task LoadRemotePosterAsync(PictureBox pic, MovieCatalogItem movie)
        {
            var urlImg = await PosterService.LoadFromUrlAsync(movie.PosterUrl);
            if (pic.IsDisposed || urlImg == null) return;
            pic.Image = urlImg;
        }

        private void AttachSearchEvents(RoundedTextBox box)
        {
            if (box == null) return;

            var inner = FindTextBox(box);
            if (inner != null)
            {
                inner.TextChanged += (s, e) => RestartSearchTimer();
                inner.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        _searchTimer.Stop();
                        ApplyFilters();
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        inner.Text = string.Empty;
                        _searchTimer.Stop();
                        ApplyFilters();
                    }
                };
            }
            else
            {
                box.TextChanged += (s, e) => RestartSearchTimer();
                box.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        _searchTimer.Stop();
                        ApplyFilters();
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        box.Text = string.Empty;
                        _searchTimer.Stop();
                        ApplyFilters();
                    }
                };
            }
        }

        private void RestartSearchTimer()
        {
            _searchTimer.Stop();
            _searchTimer.Start();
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