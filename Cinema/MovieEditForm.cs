using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cinema;
using Cinema.Shared;

namespace CinemaApp.UI
{
    public class MovieEditForm : Form
    {
        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color InputBg = Color.FromArgb(48, 48, 48);

        private readonly int _initialMovieId;

        private ComboBox _movieSelector;
        private Panel posterBox;
        private RoundedInputBox genreInput;
        private RoundedInputBox durationInput;
        private RoundedInputBox titleInput;
        private RoundedInputBox yearInput;
        private MultilineRoundedInputBox descriptionInput;
        private PillButton backButton;
        private PillButton acceptButton;

        private MovieEditModel _currentMovie;
        private bool _suppressSelectionChanged;

        public MovieEditForm() : this(0)
        {
        }

        public MovieEditForm(int movieId)
        {
            _initialMovieId = movieId;

            this.Text = "Папина кассета — Редакция фильма";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1170, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeUI();
        }

        public int MovieId
        {
            get => _initialMovieId;
            set { /* значение задаётся через конструктор */ }
        }

        private void InitializeUI()
        {
            var headerLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(60, 20)
            };
            this.Controls.Add(headerLabel);

            var selectLabel = new Label
            {
                Text = "Фильм:",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.White,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(230, 23)
            };
            this.Controls.Add(selectLabel);

            _movieSelector = new ComboBox
            {
                Location = new Point(305, 20),
                Size = new Size(360, 32),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = InputBg,
                ForeColor = PurpleAccent,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F)
            };
            _movieSelector.SelectedIndexChanged += MovieSelector_SelectedIndexChanged;
            this.Controls.Add(_movieSelector);

            posterBox = new Panel
            {
                Location = new Point(60, 60),
                Size = new Size(290, 350),
                BackColor = Color.FromArgb(145, 0, 255),
                BackgroundImageLayout = ImageLayout.Stretch
            };
            this.Controls.Add(posterBox);

            genreInput = new RoundedInputBox
            {
                PlaceholderText = "Жанр (через ;)",
                Location = new Point(60, 432),
                Size = new Size(290, 42),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(genreInput);

            durationInput = new RoundedInputBox
            {
                PlaceholderText = "Длительность",
                Location = new Point(60, 486),
                Size = new Size(290, 42),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(durationInput);

            titleInput = new RoundedInputBox
            {
                PlaceholderText = "Название",
                Location = new Point(440, 60),
                Size = new Size(650, 42),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(titleInput);

            yearInput = new RoundedInputBox
            {
                PlaceholderText = "Год",
                Location = new Point(440, 112),
                Size = new Size(200, 42),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(yearInput);

            descriptionInput = new MultilineRoundedInputBox
            {
                PlaceholderText = "Описание",
                Location = new Point(440, 166),
                Size = new Size(650, 354),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(descriptionInput);

            backButton = new PillButton
            {
                Text = "Назад",
                Location = new Point(18, 560),
                Size = new Size(130, 56),
                Font = new Font("Segoe UI", 14F)
            };
            backButton.Click += BackButton_Click;
            this.Controls.Add(backButton);

            acceptButton = new PillButton
            {
                Text = "Принять",
                Location = new Point(1022, 560),
                Size = new Size(130, 56),
                Font = new Font("Segoe UI", 14F)
            };
            acceptButton.Click += AcceptButton_Click;
            this.Controls.Add(acceptButton);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadMoviesListAsync(_initialMovieId);
        }

        private async Task LoadMoviesListAsync(int selectMovieId = 0)
        {
            try
            {
                var movies = await MovieEditService.GetMoviesForSelectionAsync();

                _suppressSelectionChanged = true;
                _movieSelector.Items.Clear();

                MovieSelectionItem toSelect = null;

                foreach (var m in movies)
                {
                    _movieSelector.Items.Add(m);
                    if (m.Id == selectMovieId)
                        toSelect = m;
                }

                if (_movieSelector.Items.Count == 0)
                {
                    MessageBox.Show(this, "В базе данных нет фильмов для редактирования.",
                        "Редакция фильма", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    _suppressSelectionChanged = false;
                    return;
                }

                _movieSelector.SelectedItem = toSelect ?? _movieSelector.Items[0];
                _suppressSelectionChanged = false;

                if (_movieSelector.SelectedItem is MovieSelectionItem selected)
                    await LoadMovieDetailsAsync(selected.Id);
            }
            catch (Exception ex)
            {
                _suppressSelectionChanged = false;
                MessageBox.Show(this, "Ошибка загрузки списка фильмов:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void MovieSelector_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressSelectionChanged) return;

            if (_movieSelector.SelectedItem is MovieSelectionItem selected)
                await LoadMovieDetailsAsync(selected.Id);
        }

        private async Task LoadMovieDetailsAsync(int movieId)
        {
            try
            {
                var movie = await MovieEditService.GetMovieForEditAsync(movieId);
                if (movie == null)
                {
                    MessageBox.Show(this, "Фильм не найден в базе данных.",
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _currentMovie = movie;

                titleInput.Text = movie.Title ?? string.Empty;
                genreInput.Text = movie.Genres ?? string.Empty;
                durationInput.Text = movie.DurationMin > 0 ? movie.DurationMin.ToString() : string.Empty;
                yearInput.Text = movie.ReleaseYear.HasValue ? movie.ReleaseYear.Value.ToString() : string.Empty;
                descriptionInput.Text = movie.Description ?? string.Empty;

                posterBox.BackgroundImage?.Dispose();
                posterBox.BackgroundImage = null;

                var local = PosterService.TryLoadLocalPoster(movie.Id);
                if (local != null)
                {
                    posterBox.BackgroundImage = local;
                }
                else if (!string.IsNullOrWhiteSpace(movie.PosterUrl))
                {
                    _ = LoadPosterFromUrlAsync(movie.Id, movie.PosterUrl);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка загрузки данных фильма:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadPosterFromUrlAsync(int movieId, string posterUrl)
        {
            var img = await PosterService.LoadFromUrlAsync(posterUrl);
            if (this.IsDisposed || posterBox.IsDisposed || img == null) return;
            posterBox.BackgroundImage = img;
        }

        private async void AcceptButton_Click(object sender, EventArgs e)
        {
            if (_currentMovie == null)
            {
                MessageBox.Show(this, "Сначала выберите фильм для редактирования.",
                    "Редакция фильма", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var newTitle = titleInput.Text?.Trim();
            if (string.IsNullOrWhiteSpace(newTitle))
            {
                MessageBox.Show(this, "Введите название фильма.",
                    "Редакция фильма", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(durationInput.Text?.Trim(), out int duration) || duration <= 0)
            {
                MessageBox.Show(this, "Введите корректную длительность (целое число минут).",
                    "Редакция фильма", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int? releaseYear = null;
            var yearText = yearInput.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(yearText))
            {
                if (!int.TryParse(yearText, out int parsedYear) || parsedYear < 1880 || parsedYear > 2100)
                {
                    MessageBox.Show(this, "Введите корректный год (например, 2024).",
                        "Редакция фильма", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                releaseYear = parsedYear;
            }

            acceptButton.Enabled = false;
            try
            {
                _currentMovie.Title = newTitle;
                _currentMovie.Genres = genreInput.Text?.Trim();
                _currentMovie.DurationMin = duration;
                _currentMovie.ReleaseYear = releaseYear;
                _currentMovie.Description = descriptionInput.Text?.Trim();

                await MovieEditService.SaveMovieAsync(_currentMovie);

                MessageBox.Show(this, "Изменения успешно сохранены в БД и Excel.",
                    "Редакция фильма", MessageBoxButtons.OK, MessageBoxIcon.Information);

                await LoadMoviesListAsync(_currentMovie.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка сохранения фильма:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                acceptButton.Enabled = true;
            }
        }

        // ================== ИСПРАВЛЕННАЯ КНОПКА НАЗАД ==================
        private void BackButton_Click(object sender, EventArgs e)
        {
            // Проверяем, является ли текущая форма единственной открытой (запущена как главная)
            bool isMainForm = Application.OpenForms.Count <= 1;

            // 1. Ищем уже существующую FilmsEditForm (даже если она скрыта)
            var filmsForm = Application.OpenForms
                .OfType<FilmsEditForm>()
                .FirstOrDefault(f => !f.IsDisposed);

            if (filmsForm != null)
            {
                filmsForm.Show();
                filmsForm.BringToFront();
                filmsForm.Activate();
            }
            else
            {
                // 2. Если FilmsEditForm нет — ищем AdminMenuForm
                var adminForm = Application.OpenForms
                    .OfType<AdminMenuForm>()
                    .FirstOrDefault(f => !f.IsDisposed);

                if (adminForm != null)
                {
                    adminForm.Show();
                    adminForm.BringToFront();
                    adminForm.Activate();
                }
                else
                {
                    // 3. Если ничего нет — создаём FilmsEditForm
                    filmsForm = new FilmsEditForm();
                    filmsForm.Show();
                }
            }

            // 4. Закрываем или скрываем текущую форму
            if (isMainForm)
                this.Hide(); // чтобы не завершить процесс, если форма запущена как главная
            else
                this.Close();
        }

        // ================== КАСТОМНЫЕ ПОЛЯ ВВОДА ==================

        private class RoundedInputBox : UserControl
        {
            private readonly TextBox innerTextBox;
            private readonly Label placeholderLabel;

            public event EventHandler TextChanged;

            public string PlaceholderText
            {
                get => placeholderLabel.Text;
                set => placeholderLabel.Text = value;
            }

            public override string Text
            {
                get => innerTextBox?.Text ?? string.Empty;
                set
                {
                    if (innerTextBox != null)
                        innerTextBox.Text = value ?? string.Empty;
                }
            }

            public RoundedInputBox()
            {
                this.BackColor = Color.FromArgb(48, 48, 48);
                this.Size = new Size(290, 42);

                innerTextBox = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = Color.FromArgb(155, 0, 255),
                    Font = new Font("Segoe UI", 12F),
                    Anchor = AnchorStyles.Left | AnchorStyles.Right
                };

                placeholderLabel = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 12F),
                    ForeColor = Color.FromArgb(155, 0, 255),
                    BackColor = Color.FromArgb(48, 48, 48),
                    AutoSize = true,
                    Cursor = Cursors.IBeam
                };

                innerTextBox.TextChanged += (s, e) =>
                {
                    placeholderLabel.Visible = string.IsNullOrEmpty(innerTextBox.Text);
                    TextChanged?.Invoke(this, EventArgs.Empty);
                };
                placeholderLabel.Click += (s, e) => innerTextBox.Focus();

                this.Controls.Add(innerTextBox);
                this.Controls.Add(placeholderLabel);
                placeholderLabel.BringToFront();

                this.Resize += (s, e) => UpdateLayout();
                this.Load += (s, e) => UpdateLayout();
                this.Click += (s, e) => innerTextBox.Focus();
            }

            private void UpdateLayout()
            {
                innerTextBox.Width = this.Width - 28;
                innerTextBox.Location = new Point(14, (this.Height - innerTextBox.Height) / 2);
                placeholderLabel.Location = new Point(14, (this.Height - placeholderLabel.Height) / 2);

                using var path = CreateRoundedPath(this.ClientRectangle, 10);
                this.Region = new Region(path);
            }
        }

        private class MultilineRoundedInputBox : UserControl
        {
            private readonly TextBox innerTextBox;
            private readonly Label placeholderLabel;

            public event EventHandler TextChanged;

            public string PlaceholderText
            {
                get => placeholderLabel.Text;
                set => placeholderLabel.Text = value;
            }

            public override string Text
            {
                get => innerTextBox?.Text ?? string.Empty;
                set
                {
                    if (innerTextBox != null)
                        innerTextBox.Text = value ?? string.Empty;
                }
            }

            public MultilineRoundedInputBox()
            {
                this.BackColor = Color.FromArgb(48, 48, 48);
                this.Size = new Size(650, 354);
                this.Padding = new Padding(14);

                innerTextBox = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = Color.FromArgb(155, 0, 255),
                    Font = new Font("Segoe UI", 12F),
                    Multiline = true,
                    ScrollBars = ScrollBars.Vertical,
                    WordWrap = true,
                    Dock = DockStyle.Fill
                };

                placeholderLabel = new Label
                {
                    Text = "Описание",
                    Font = new Font("Segoe UI", 12F),
                    ForeColor = Color.FromArgb(155, 0, 255),
                    BackColor = Color.FromArgb(48, 48, 48),
                    AutoSize = true,
                    Location = new Point(14, 14),
                    Cursor = Cursors.IBeam
                };

                innerTextBox.TextChanged += (s, e) =>
                {
                    placeholderLabel.Visible = string.IsNullOrEmpty(innerTextBox.Text);
                    TextChanged?.Invoke(this, EventArgs.Empty);
                };
                placeholderLabel.Click += (s, e) => innerTextBox.Focus();

                this.Controls.Add(innerTextBox);
                this.Controls.Add(placeholderLabel);
                placeholderLabel.BringToFront();

                this.Resize += (s, e) => UpdateLayout();
                this.Load += (s, e) => UpdateLayout();
            }

            private void UpdateLayout()
            {
                if (this.Width > 0 && this.Height > 0)
                {
                    using var path = CreateRoundedPath(this.ClientRectangle, 10);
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