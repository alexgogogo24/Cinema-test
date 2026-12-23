using Cinema;
using Cinema.Shared;
using Cinema.Shared.Cinema.Shared;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CinemaApp.UI
{
    public class SessionsManageForm : Form
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color PanelColor = Color.FromArgb(42, 42, 42);

        private readonly int _movieId;
        private string _movieTitle = "";

        private Panel viewportPanel;
        private Panel rowsPanel;
        private int scrollY = 0;
        private int maxScroll = 0;

        private List<SessionEditItem> _sessions = new List<SessionEditItem>();
        private List<HallEditItem> _halls = new List<HallEditItem>();

        public int MovieId
        {
            get => _movieId;
            set { }
        }

        public SessionsManageForm() : this(0) { }

        public SessionsManageForm(int movieId)
        {
            _movieId = movieId;

            this.Text = "Папина кассета — Управление сеансами";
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
            backBtn.Click += (s, e) => NavigateBack();
            this.Controls.Add(backBtn);

            var addBtn = new PillButton
            {
                Text = "Добавить сеанс",
                Location = new Point(870, 515),
                Size = new Size(158, 48),
                Font = new Font("Segoe UI", 10.5F)
            };
            addBtn.Click += async (s, e) => await ShowAddDialogAsync();
            this.Controls.Add(addBtn);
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
                var sessionsTask = SessionRepository.GetForEditByMovieAsync(_movieId);
                var hallsTask = HallEditRepository.GetHallsAsync();

                await Task.WhenAll(sessionsTask, hallsTask);

                _sessions = sessionsTask.Result ?? new List<SessionEditItem>();
                _halls = hallsTask.Result ?? new List<HallEditItem>();

                if (_sessions.Count > 0)
                    _movieTitle = _sessions[0].MovieTitle;

                PopulateRows();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Ошибка загрузки сеансов через API:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);

                _sessions = new List<SessionEditItem>();
                _halls = new List<HallEditItem>();
                PopulateRows();
            }
        }

        private void PopulateRows()
        {
            rowsPanel.SuspendLayout();
            ClearRowsPanel();

            var title = new Label
            {
                Text = string.IsNullOrWhiteSpace(_movieTitle) ? "Фильм" : $"Фильм: {_movieTitle}",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = PurpleAccent,
                BackColor = PanelColor,
                AutoSize = false,
                Size = new Size(680, 30),
                Location = new Point(10, 8),
                TextAlign = ContentAlignment.MiddleLeft
            };
            rowsPanel.Controls.Add(title);

            if (_sessions.Count == 0)
            {
                var empty = new Label
                {
                    Text = "Сеансов пока нет. Нажмите «Добавить сеанс».",
                    Font = new Font("Segoe UI", 10.5F),
                    ForeColor = Color.FromArgb(180, 180, 180),
                    BackColor = PanelColor,
                    AutoSize = true,
                    Location = new Point(10, 50)
                };
                rowsPanel.Controls.Add(empty);
                rowsPanel.Height = viewportPanel.Height;
                maxScroll = 0;
                scrollY = 0;
                rowsPanel.Top = 0;
                rowsPanel.ResumeLayout(true);
                return;
            }

            var toolTip = new ToolTip();
            int rowY = 45;
            int rowStep = 40;

            foreach (var session in _sessions)
            {
                int sessionId = session.Id;

                var sessionLabel = new Label
                {
                    Text = session.DisplayTitle,
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = Color.White,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(370, 30),
                    Location = new Point(10, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(sessionLabel);
                toolTip.SetToolTip(sessionLabel, session.DisplayTitle);

                var editBtn = new RowActionButton
                {
                    Text = "Редактировать",
                    Size = new Size(135, 30),
                    Location = new Point(390, rowY),
                    Font = new Font("Segoe UI", 9.5F)
                };
                editBtn.Click += async (s, e) => await ShowEditDialogAsync(session);
                rowsPanel.Controls.Add(editBtn);

                var deleteBtn = new RowActionButton
                {
                    Text = "Удалить",
                    Size = new Size(95, 30),
                    Location = new Point(535, rowY),
                    Font = new Font("Segoe UI", 9.5F)
                };
                deleteBtn.Click += async (s, e) =>
                {
                    var res = MessageBox.Show(this,
                        $"Удалить сеанс:\n{session.DisplayTitle}?\n\nВместе с ним будут удалены связанные заказы и билеты.",
                        "Подтверждение удаления",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                    if (res != DialogResult.Yes) return;

                    try
                    {
                        await SessionRepository.DeleteAsync(sessionId);
                        await LoadDataAsync();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Ошибка удаления сеанса:\n" + ex.Message,
                            "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                rowsPanel.Controls.Add(deleteBtn);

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

        private async Task ShowAddDialogAsync()
        {
            if (_halls.Count == 0)
            {
                MessageBox.Show(this, "Нет доступных залов. Сначала добавьте зал в разделе «Редактировать залы».",
                    "Сеансы", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var defaultDate = DateTime.Today.AddDays(1);
            var defaultTime = new TimeSpan(18, 30, 0);

            using var dialog = new SessionDialogForm("Добавить сеанс", _halls, null, defaultDate, defaultTime);

            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var req = new SessionSaveRequest
                {
                    MovieId = _movieId,
                    HallId = dialog.HallId,
                    SessionDate = dialog.SessionDate,
                    StartTime = dialog.StartTime,
                    BasePrice = dialog.BasePrice,
                    VipPrice = dialog.VipPrice
                };

                await SessionRepository.CreateAsync(req);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка добавления сеанса:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task ShowEditDialogAsync(SessionEditItem session)
        {
            if (_halls.Count == 0)
            {
                MessageBox.Show(this, "Нет доступных залов.", "Сеансы",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SessionDialogForm(
                "Редактировать сеанс", _halls, session, session.SessionDate, session.StartTime);

            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var req = new SessionSaveRequest
                {
                    MovieId = session.MovieId,
                    HallId = dialog.HallId,
                    SessionDate = dialog.SessionDate,
                    StartTime = dialog.StartTime,
                    BasePrice = dialog.BasePrice,
                    VipPrice = dialog.VipPrice
                };

                await SessionRepository.UpdateAsync(session.Id, req);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка сохранения сеанса:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearRowsPanel()
        {
            var old = rowsPanel.Controls.Cast<Control>().ToList();
            rowsPanel.Controls.Clear();
            foreach (var c in old) c.Dispose();
        }

        private void NavigateBack()
        {
            var parent = Application.OpenForms.OfType<FilmsEditForm>().FirstOrDefault(f => !f.IsDisposed);

            if (parent != null)
            {
                parent.Show();
                parent.BringToFront();
                parent.Activate();
            }
            else
            {
                parent = new FilmsEditForm();
                parent.Show();
            }

            if (Application.OpenForms.Count > 0 && ReferenceEquals(Application.OpenForms[0], this))
                this.Hide();
            else
                this.Close();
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

        // ================== ДИАЛОГ ДОБАВЛЕНИЯ / РЕДАКТИРОВАНИЯ СЕАНСА ==================

        private class SessionDialogForm : Form
        {
            private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
            private readonly Color BgColor = Color.FromArgb(28, 28, 28);

            private readonly ComboBox _hallCombo;
            private readonly DateTimePicker _datePicker;
            private readonly DateTimePicker _timePicker;
            private readonly NumericUpDown _basePriceNum;
            private readonly NumericUpDown _vipPriceNum;

            public int HallId => (_hallCombo.SelectedItem as HallComboItem)?.Hall.Id ?? 0;
            public DateTime SessionDate => _datePicker.Value.Date;
            public TimeSpan StartTime => _timePicker.Value.TimeOfDay;
            public decimal BasePrice => _basePriceNum.Value;
            public decimal VipPrice => _vipPriceNum.Value;

            public SessionDialogForm(string title, List<HallEditItem> halls, SessionEditItem existing,
                DateTime defaultDate, TimeSpan defaultTime)
            {
                this.Text = title;
                this.ClientSize = new Size(400, 330);
                this.StartPosition = FormStartPosition.CenterParent;
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.MaximizeBox = false;
                this.MinimizeBox = false;
                this.BackColor = BgColor;

                int y = 18;

                AddLabel("Зал:", 20, y);
                _hallCombo = new ComboBox
                {
                    Location = new Point(170, y),
                    Size = new Size(200, 26),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent,
                    FlatStyle = FlatStyle.Flat
                };
                foreach (var h in halls) _hallCombo.Items.Add(new HallComboItem(h));

                if (existing != null)
                {
                    var match = _hallCombo.Items.Cast<HallComboItem>()
                        .FirstOrDefault(i => i.Hall.Id == existing.HallId);
                    if (match != null) _hallCombo.SelectedItem = match;
                }
                if (_hallCombo.SelectedIndex < 0 && _hallCombo.Items.Count > 0)
                    _hallCombo.SelectedIndex = 0;

                this.Controls.Add(_hallCombo);
                y += 42;

                AddLabel("Дата:", 20, y);
                _datePicker = new DateTimePicker
                {
                    Location = new Point(170, y),
                    Size = new Size(200, 26),
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "dd.MM.yyyy",
                    Value = defaultDate
                };
                this.Controls.Add(_datePicker);
                y += 42;

                AddLabel("Время:", 20, y);
                _timePicker = new DateTimePicker
                {
                    Location = new Point(170, y),
                    Size = new Size(200, 26),
                    Format = DateTimePickerFormat.Time,
                    ShowUpDown = true,
                    Value = DateTime.Today.Add(defaultTime)
                };
                this.Controls.Add(_timePicker);
                y += 42;

                AddLabel("Базовая цена:", 20, y);
                _basePriceNum = new NumericUpDown
                {
                    Location = new Point(170, y),
                    Size = new Size(200, 26),
                    Minimum = 0,
                    Maximum = 100000,
                    DecimalPlaces = 2,
                    Increment = 10,
                    Value = Math.Clamp(existing?.BasePrice ?? 500m, 0, 100000),
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                this.Controls.Add(_basePriceNum);
                y += 42;

                AddLabel("VIP цена:", 20, y);
                _vipPriceNum = new NumericUpDown
                {
                    Location = new Point(170, y),
                    Size = new Size(200, 26),
                    Minimum = 0,
                    Maximum = 100000,
                    DecimalPlaces = 2,
                    Increment = 10,
                    Value = Math.Clamp(existing?.VipPrice ?? 900m, 0, 100000),
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                this.Controls.Add(_vipPriceNum);
                y += 54;

                var okBtn = new Button
                {
                    Text = "Сохранить",
                    Location = new Point(170, y),
                    Size = new Size(95, 32),
                    DialogResult = DialogResult.OK,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                var cancelBtn = new Button
                {
                    Text = "Отмена",
                    Location = new Point(275, y),
                    Size = new Size(95, 32),
                    DialogResult = DialogResult.Cancel,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                this.Controls.Add(okBtn);
                this.Controls.Add(cancelBtn);
                this.AcceptButton = okBtn;
                this.CancelButton = cancelBtn;

                this.FormClosing += (s, e) =>
                {
                    if (this.DialogResult == DialogResult.OK && HallId == 0)
                    {
                        MessageBox.Show(this, "Выберите зал.", "Внимание",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        e.Cancel = true;
                    }
                };
            }

            private void AddLabel(string text, int x, int y)
            {
                this.Controls.Add(new Label
                {
                    Text = text,
                    Location = new Point(x, y + 3),
                    AutoSize = true,
                    ForeColor = Color.White,
                    BackColor = BgColor,
                    Font = new Font("Segoe UI", 10F)
                });
            }

            private class HallComboItem
            {
                public HallEditItem Hall { get; }
                public HallComboItem(HallEditItem hall) => Hall = hall;
                public override string ToString()
                    => $"{Hall.Name} ({Hall.HallTypeName}) — {Hall.Capacity} мест";
            }
        }

        // ================== КАСТОМНЫЕ КОНТРОЛЫ ==================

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
                this.Font = new Font("Segoe UI", 9.5F);
                this.Cursor = Cursors.Hand;
                this.TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); isHovered = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); isHovered = false; isPressed = false; Invalidate(); }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                base.OnMouseDown(mevent);
                if (mevent.Button == MouseButtons.Left) { isPressed = true; Invalidate(); }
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

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); isHovered = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); isHovered = false; isPressed = false; Invalidate(); }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                base.OnMouseDown(mevent);
                if (mevent.Button == MouseButtons.Left) { isPressed = true; Invalidate(); }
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