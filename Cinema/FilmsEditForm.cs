using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cinema;
using Cinema.Shared;

namespace CinemaApp.UI
{
    public class FilmsEditForm : Form
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color PanelColor = Color.FromArgb(42, 42, 42);

        private Panel viewportPanel;
        private Panel rowsPanel;
        private RoundedTextBox _searchBox;
        private System.Windows.Forms.Timer _searchTimer;
        private int scrollY = 0;
        private int maxScroll = 0;

        public FilmsEditForm()
        {
            this.Text = "Папина кассета — Редактирование фильмов";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1040, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeUI();
        }

        private void InitializeUI()
        {
            _searchTimer = new System.Windows.Forms.Timer { Interval = 250 };
            _searchTimer.Tick += async (s, e) =>
            {
                _searchTimer.Stop();
                await LoadFilmsAsync();
            };

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(150, 12)
            };
            this.Controls.Add(titleLabel);

            _searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск",
                Location = new Point(315, 10),
                Size = new Size(615, 30)
            };
            _searchBox.TextChanged += (s, e) =>
            {
                _searchTimer.Stop();
                _searchTimer.Start();
            };
            this.Controls.Add(_searchBox);

            var mainPanel = new RoundedPanel
            {
                Location = new Point(150, 58),
                Size = new Size(735, 512),
                BackColor = PanelColor,
                CornerRadius = 18
            };
            this.Controls.Add(mainPanel);

            viewportPanel = new Panel
            {
                Location = new Point(12, 12),
                Size = new Size(711, 488),
                BackColor = PanelColor,
                AutoScroll = false
            };
            mainPanel.Controls.Add(viewportPanel);

            rowsPanel = new Panel
            {
                Location = new Point(0, 0),
                Width = 711,
                BackColor = PanelColor
            };
            viewportPanel.Controls.Add(rowsPanel);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(12, 515),
                Size = new Size(115, 48),
                Font = new Font("Segoe UI", 13F)
            };
            backBtn.Click += (s, e) =>
            {
                // Ищем уже существующую форму админ-меню (даже если она скрыта)
                var admin = Application.OpenForms
                    .OfType<AdminMenuForm>()
                    .FirstOrDefault(f => !f.IsDisposed);

                if (admin != null)
                {
                    admin.Show();
                    admin.BringToFront();
                    admin.Activate();
                }
                else
                {
                    admin = new AdminMenuForm();
                    admin.Show();
                }

                // Скрываем текущую форму, чтобы приложение не завершалось, 
                // если эта форма оказалась главной/единственной открытой
                if (Application.OpenForms.Count > 0 && ReferenceEquals(Application.OpenForms[0], this))
                    this.Hide();
                else
                    this.Close();
            };
            this.Controls.Add(backBtn);

            var addFilmBtn = new PillButton
            {
                Text = "Добавить фильм",
                Location = new Point(890, 515),
                Size = new Size(138, 48),
                Font = new Font("Segoe UI", 10.5F)
            };
            addFilmBtn.Click += (s, e) =>
            {
                OpenChildForm(typeof(MovieAddForm), 0);
            };
            this.Controls.Add(addFilmBtn);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadFilmsAsync();
        }

        private async Task LoadFilmsAsync()
        {
            try
            {
                var search = _searchBox?.TextValue?.Trim();
                var films = await FilmEditRepository.GetFilmsAsync(search);
                PopulateRows(films);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка загрузки фильмов из БД:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateRows(List<FilmEditItem> films)
        {
            rowsPanel.SuspendLayout();
            ClearRowsPanel();

            if (films.Count == 0)
            {
                var emptyLabel = new Label
                {
                    Text = "Фильмы не найдены.",
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = Color.FromArgb(180, 180, 180),
                    BackColor = PanelColor,
                    AutoSize = true,
                    Location = new Point(25, 18)
                };
                rowsPanel.Controls.Add(emptyLabel);
                rowsPanel.Height = viewportPanel.Height;
                maxScroll = 0;
                scrollY = 0;
                rowsPanel.Top = 0;
                rowsPanel.ResumeLayout(true);
                return;
            }

            var toolTip = new ToolTip();
            int rowY = 18;
            int rowStep = 36;

            foreach (var film in films)
            {
                var filmLabel = new Label
                {
                    Text = film.Title,
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(190, 28),
                    Location = new Point(25, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(filmLabel);

                string tip = film.Title;
                if (film.ReleaseYear.HasValue) tip += $" ({film.ReleaseYear})";
                if (!string.IsNullOrWhiteSpace(film.Genres)) tip += $" — {film.Genres}";
                toolTip.SetToolTip(filmLabel, tip);

                int filmId = film.Id;

                var deleteBtn = new RowActionButton
                {
                    Text = "удалить",
                    Size = new Size(95, 28),
                    Location = new Point(220, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                deleteBtn.Click += async (s, e) =>
                {
                    var res = MessageBox.Show(this,
                        $"Удалить фильм «{film.Title}» и все его сеансы/билеты?",
                        "Подтверждение удаления",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                    if (res != DialogResult.Yes) return;

                    try
                    {
                        await FilmEditRepository.DeleteFilmAsync(filmId);
                        await LoadFilmsAsync();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Ошибка удаления фильма:\n" + ex.Message,
                            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                rowsPanel.Controls.Add(deleteBtn);

                var editBtn = new RowActionButton
                {
                    Text = "Редактировать",
                    Size = new Size(145, 28),
                    Location = new Point(325, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                editBtn.Click += (s, e) =>
                {
                    OpenChildForm(typeof(MovieEditForm), filmId);
                };
                rowsPanel.Controls.Add(editBtn);

                var sessionsBtn = new RowActionButton
                {
                    Text = "Сеансы",
                    Size = new Size(105, 28),
                    Location = new Point(480, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                sessionsBtn.Click += (s, e) =>
                {
                    OpenChildForm(typeof(SessionsManageForm), filmId);
                };
                rowsPanel.Controls.Add(sessionsBtn);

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

        /// <summary>
        /// Открывает дочернюю форму (MovieEditForm / SessionsManageForm / MovieAddForm)
        /// с передачей movieId, если конструктор принимает int, либо без параметров.
        /// После закрытия формы возвращает пользователя в FilmsEditForm и обновляет список.
        /// </summary>
        private void OpenChildForm(Type formType, int movieId)
        {
            try
            {
                Form child = CreateFormWithMovieId(formType, movieId);

                child.FormClosed += async (s, e) =>
                {
                    if (!this.IsDisposed)
                    {
                        this.Show();
                        this.BringToFront();
                        await LoadFilmsAsync();
                    }
                };

                child.Show();
                this.Hide();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Не удалось открыть форму {formType.Name}:\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Form CreateFormWithMovieId(Type formType, int movieId)
        {
            var ctors = formType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);

            // 1. Конструктор с одним параметром int
            var intCtor = ctors.FirstOrDefault(c =>
            {
                var ps = c.GetParameters();
                return ps.Length == 1 && ps[0].ParameterType == typeof(int);
            });

            if (intCtor != null)
                return (Form)intCtor.Invoke(new object[] { movieId });

            // 2. Конструктор без параметров
            var emptyCtor = ctors.FirstOrDefault(c => c.GetParameters().Length == 0);
            Form form;
            if (emptyCtor != null)
            {
                form = (Form)emptyCtor.Invoke(null);
            }
            else
            {
                form = (Form)Activator.CreateInstance(formType);
            }

            // Если задан параметр через свойство MovieId — попробуем установить
            var prop = formType.GetProperty("MovieId", BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite && prop.PropertyType == typeof(int))
                prop.SetValue(form, movieId);

            return form;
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

            public event EventHandler TextChanged;
            public string TextValue => innerTextBox?.Text ?? string.Empty;

            public string PlaceholderText
            {
                get => placeholder;
                set { placeholder = value; Invalidate(); }
            }

            public RoundedTextBox()
            {
                this.SetStyle(ControlStyles.SupportsTransparentBackColor, true);
                this.BackColor = Color.FromArgb(45, 45, 45);
                this.Size = new Size(320, 30);

                innerTextBox = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    BackColor = Color.FromArgb(45, 45, 45),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 10.5F),
                    Anchor = AnchorStyles.Left | AnchorStyles.Right
                };

                innerTextBox.TextChanged += (s, e) =>
                {
                    Invalidate();
                    TextChanged?.Invoke(this, EventArgs.Empty);
                };

                innerTextBox.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        TextChanged?.Invoke(this, EventArgs.Empty);
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        innerTextBox.Text = string.Empty;
                    }
                };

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

        private class RowActionButton : Button
        {
            private bool isHovered;
            private bool isPressed;

            public RowActionButton()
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
                this.BackColor = Color.FromArgb(42, 42, 42);
                this.ForeColor = Color.FromArgb(155, 0, 255);
                this.Font = new Font("Segoe UI", 10F);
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
                pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(42, 42, 42));

                Color bgColor = isPressed
                    ? Color.FromArgb(64, 64, 64)
                    : isHovered
                        ? Color.FromArgb(58, 58, 58)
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
                this.Font = new Font("Segoe UI", 12F);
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