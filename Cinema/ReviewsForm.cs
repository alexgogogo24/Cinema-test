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
    public class ReviewsForm : Form
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color PanelColor = Color.FromArgb(42, 42, 42);

        private readonly int _userId;

        private RoundedTextBox _searchBox;
        private System.Windows.Forms.Timer _searchTimer;
        private Panel viewportPanel;
        private Panel rowsPanel;
        private int scrollY = 0;
        private int maxScroll = 0;

        private List<MovieCatalogItem> _allMovies = new List<MovieCatalogItem>();
        private List<ReviewDto> _userReviews = new List<ReviewDto>();

        public int UserId
        {
            get => _userId;
            set { }
        }

        public ReviewsForm() : this(0) { }

        public ReviewsForm(int userId)
        {
            _userId = userId > 0 ? userId : UserSession.UserId;

            this.Text = "Папина кассета — Отзывы";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(900, 540);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeUI();
        }

        private void InitializeUI()
        {
            _searchTimer = new System.Windows.Forms.Timer { Interval = 250 };
            _searchTimer.Tick += (s, e) =>
            {
                _searchTimer.Stop();
                ApplyFilter();
            };

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                BackColor = Color.FromArgb(28, 28, 28),
                AutoSize = true,
                Location = new Point(90, 8)
            };
            this.Controls.Add(titleLabel);

            _searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск по фильму...",
                Location = new Point(245, 6),
                Size = new Size(535, 32)
            };
            AttachSearchEvents(_searchBox);
            this.Controls.Add(_searchBox);

            var mainPanel = new RoundedPanel
            {
                Location = new Point(125, 44),
                Size = new Size(655, 465),
                BackColor = PanelColor,
                CornerRadius = 18
            };
            this.Controls.Add(mainPanel);

            viewportPanel = new Panel
            {
                Location = new Point(15, 15),
                Size = new Size(625, 435),
                BackColor = PanelColor,
                AutoScroll = false
            };
            mainPanel.Controls.Add(viewportPanel);

            rowsPanel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(625, 100),
                BackColor = PanelColor
            };
            viewportPanel.Controls.Add(rowsPanel);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(10, 480),
                Size = new Size(85, 42),
                Font = new Font("Segoe UI", 11F)
            };
            backBtn.Click += (s, e) => NavigateBack();
            this.Controls.Add(backBtn);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                var moviesTask = MovieRepository.GetCatalogMoviesAsync();
                var reviewsTask = _userId > 0
                    ? ReviewRepository.GetByUserAsync(_userId)
                    : Task.FromResult(new List<ReviewDto>());

                await Task.WhenAll(moviesTask, reviewsTask);

                _allMovies = moviesTask.Result ?? new List<MovieCatalogItem>();
                _userReviews = reviewsTask.Result ?? new List<ReviewDto>();

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Ошибка загрузки данных для отзывов через API:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);

                _allMovies = new List<MovieCatalogItem>();
                _userReviews = new List<ReviewDto>();
                ApplyFilter();
            }
        }

        private void ApplyFilter()
        {
            var search = GetInputText(_searchBox)?.Trim();

            IEnumerable<MovieCatalogItem> query = _allMovies ?? new List<MovieCatalogItem>();

            if (!string.IsNullOrWhiteSpace(search) &&
                !string.Equals(search, "Поиск по фильму...", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(m =>
                    !string.IsNullOrWhiteSpace(m.Title) &&
                    m.Title.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            PopulateRows(query.ToList());
        }

        private void PopulateRows(List<MovieCatalogItem> movies)
        {
            rowsPanel.SuspendLayout();
            ClearRowsPanel();

            if (movies.Count == 0)
            {
                var emptyLabel = new Label
                {
                    Text = "Фильмы не найдены.",
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = Color.FromArgb(180, 180, 180),
                    BackColor = PanelColor,
                    AutoSize = true,
                    Location = new Point(20, 20)
                };
                rowsPanel.Controls.Add(emptyLabel);
                rowsPanel.Height = viewportPanel.Height;
                maxScroll = 0;
                scrollY = 0;
                rowsPanel.Top = 0;
                rowsPanel.ResumeLayout(true);
                return;
            }

            int rowY = 10;
            int rowStep = 46;

            foreach (var movie in movies)
            {
                var movieTitle = new Label
                {
                    Text = movie.Title,
                    Font = new Font("Segoe UI", 10.5F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(155, 34),
                    Location = new Point(5, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(movieTitle);

                var ratingCombo = new ComboBox
                {
                    Location = new Point(165, rowY + 4),
                    Size = new Size(50, 26),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent,
                    FlatStyle = FlatStyle.Flat
                };
                ratingCombo.Items.AddRange(new object[] { "1", "2", "3", "4", "5" });
                ratingCombo.SelectedIndex = 4;
                rowsPanel.Controls.Add(ratingCombo);

                var reviewInput = new ReviewInputBox
                {
                    Location = new Point(220, rowY),
                    Size = new Size(215, 34),
                    PlaceholderText = "Написать отзыв..."
                };
                rowsPanel.Controls.Add(reviewInput);

                var sendBtn = new PillButton
                {
                    Text = "Отправить",
                    Location = new Point(442, rowY),
                    Size = new Size(88, 34),
                    Font = new Font("Segoe UI", 8.5F)
                };
                int movieId = movie.Id;
                sendBtn.Click += async (s, e) =>
                {
                    var text = reviewInput.TextValue?.Trim();
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        MessageBox.Show(this, "Введите текст отзыва.", "Отзыв",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (_userId <= 0)
                    {
                        MessageBox.Show(this, "Требуется вход в аккаунт.", "Доступ",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    int rating = ratingCombo.SelectedIndex >= 0 ? ratingCombo.SelectedIndex + 1 : 5;

                    try
                    {
                        await ReviewRepository.AddAsync(new CreateReviewRequest
                        {
                            UserId = _userId,
                            MovieId = movieId,
                            OrderId = null,
                            Rating = rating,
                            ReviewText = text
                        });

                        reviewInput.Clear();
                        MessageBox.Show(this, "Отзыв отправлен.", "Отзыв",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);

                        _userReviews = await ReviewRepository.GetByUserAsync(_userId);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Ошибка отправки отзыва:\n" + ex.Message,
                            "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                rowsPanel.Controls.Add(sendBtn);

                var viewBtn = new PillButton
                {
                    Text = "Мои отзывы",
                    Location = new Point(536, rowY),
                    Size = new Size(80, 34),
                    Font = new Font("Segoe UI", 8.5F)
                };
                viewBtn.Click += (s, e) =>
                {
                    // Показываем ТОЛЬКО отзывы текущего пользователя по этому фильму
                    var myReviews = _userReviews
                        .Where(r => r.MovieId == movieId)
                        .OrderByDescending(r => r.ReviewDatetime)
                        .ToList();

                    if (myReviews.Count == 0)
                    {
                        MessageBox.Show(this,
                            $"Вы ещё не оставляли отзывов на фильм «{movie.Title}».",
                            "Мои отзывы", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    string text = string.Join("\n\n", myReviews.Select(r =>
                        $"{r.ReviewDatetime:dd.MM.yyyy HH:mm}, оценка {r.Rating}/5:\n{r.ReviewText}"));

                    MessageBox.Show(this, text, $"Мои отзывы — {movie.Title}",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                };
                rowsPanel.Controls.Add(viewBtn);

                rowY += rowStep;
            }

            rowsPanel.Height = rowY + 15;
            maxScroll = Math.Max(0, rowsPanel.Height - viewportPanel.Height);
            scrollY = 0;
            rowsPanel.Top = 0;

            rowsPanel.ResumeLayout(true);
            rowsPanel.BringToFront();
            rowsPanel.Invalidate();
        }

        private void ClearRowsPanel()
        {
            var old = rowsPanel.Controls.Cast<Control>().ToList();
            rowsPanel.Controls.Clear();
            foreach (var c in old) c.Dispose();
        }

        private void NavigateBack()
        {
            var parent = Application.OpenForms
                .OfType<UserTicketsForm>()
                .FirstOrDefault(f => !f.IsDisposed);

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

        private void AttachSearchEvents(RoundedTextBox box)
        {
            if (box == null) return;

            var inner = FindTextBox(box);
            if (inner != null)
            {
                inner.TextChanged += (s, e) =>
                {
                    _searchTimer.Stop();
                    _searchTimer.Start();
                };
                inner.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        _searchTimer.Stop();
                        ApplyFilter();
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        inner.Text = string.Empty;
                        _searchTimer.Stop();
                        ApplyFilter();
                    }
                };
            }
            else
            {
                box.TextChanged += (s, e) =>
                {
                    _searchTimer.Stop();
                    _searchTimer.Start();
                };
            }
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

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEWHEEL)
            {
                int delta = (short)((long)m.WParam >> 16);
                if (maxScroll > 0)
                {
                    scrollY -= Math.Sign(delta) * 50;
                    scrollY = Math.Clamp(scrollY, 0, maxScroll);
                    rowsPanel.Top = -scrollY;
                }
                return;
            }
            base.WndProc(ref m);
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

        private class RoundedTextBox : UserControl
        {
            private readonly TextBox innerTextBox;
            private string placeholder = "";

            public string PlaceholderText
            {
                get => placeholder;
                set { placeholder = value; Invalidate(); }
            }

            public RoundedTextBox()
            {
                this.BackColor = Color.FromArgb(45, 45, 45);
                this.Size = new Size(320, 32);

                innerTextBox = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    BackColor = Color.FromArgb(45, 45, 45),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 10.5F),
                    Anchor = AnchorStyles.Left | AnchorStyles.Right
                };

                innerTextBox.TextChanged += (s, e) => Invalidate();
                this.Controls.Add(innerTextBox);
                this.Resize += (s, e) => UpdateLayout();
                this.Load += (s, e) => UpdateLayout();
                this.Click += (s, e) => innerTextBox.Focus();
            }

            private void UpdateLayout()
            {
                innerTextBox.Width = this.Width - 24;
                innerTextBox.Location = new Point(12, (this.Height - innerTextBox.Height) / 2);

                using var path = CreateRoundedPath(this.ClientRectangle, 10);
                this.Region = new Region(path);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (string.IsNullOrEmpty(innerTextBox.Text) && !string.IsNullOrEmpty(placeholder))
                {
                    TextRenderer.DrawText(
                        e.Graphics,
                        placeholder,
                        innerTextBox.Font,
                        new Rectangle(12, 0, this.Width - 24, this.Height),
                        Color.FromArgb(155, 0, 255),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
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

    public class ReviewInputBox : UserControl
    {
        private TextBox innerTextBox;
        private string placeholder = "";

        public event EventHandler TextChanged;

        public string TextValue => innerTextBox?.Text ?? string.Empty;

        public string PlaceholderText
        {
            get => placeholder;
            set { placeholder = value; Invalidate(); }
        }

        public void Clear()
        {
            if (innerTextBox != null)
                innerTextBox.Text = string.Empty;
        }

        public ReviewInputBox()
        {
            this.BackColor = Color.FromArgb(100, 100, 100);
            this.Size = new Size(285, 34);

            innerTextBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(100, 100, 100),
                ForeColor = Color.FromArgb(155, 0, 255),
                Font = new Font("Segoe UI", 10F),
                Anchor = AnchorStyles.Left | AnchorStyles.Right
            };

            innerTextBox.TextChanged += (s, e) =>
            {
                Invalidate();
                TextChanged?.Invoke(this, EventArgs.Empty);
            };

            this.Controls.Add(innerTextBox);

            this.Resize += (s, e) => UpdateLayout();
            this.Load += (s, e) => UpdateLayout();
            this.Click += (s, e) => innerTextBox.Focus();
        }

        private void UpdateLayout()
        {
            innerTextBox.Width = this.Width - 20;
            innerTextBox.Location = new Point(10, (this.Height - innerTextBox.Height) / 2);

            using var path = CreateRoundedPath(this.ClientRectangle, 8);
            this.Region = new Region(path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (string.IsNullOrEmpty(innerTextBox.Text) && !string.IsNullOrEmpty(placeholder))
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    placeholder,
                    innerTextBox.Font,
                    new Rectangle(10, 0, this.Width - 20, this.Height),
                    Color.FromArgb(155, 0, 255),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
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