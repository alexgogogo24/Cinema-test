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
    public class TicketsListForm : Form
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color PanelColor = Color.FromArgb(42, 42, 42);

        private readonly int _userId;

        private RoundedTextBox _searchBox;
        private System.Windows.Forms.Timer _searchTimer;
        private Panel viewportPanel;
        private Panel rowsPanel;
        private int scrollY = 0;
        private int maxScroll = 0;

        private List<UserTicketDto> _allTickets = new List<UserTicketDto>();

        public int UserId
        {
            get => _userId;
            set { /* задаётся через конструктор / UserSession */ }
        }

        public TicketsListForm() : this(0)
        {
        }

        public TicketsListForm(int userId)
        {
            _userId = userId > 0 ? userId : UserSession.UserId;

            this.Text = "Папина кассета — Билеты";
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
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(80, 8)
            };
            this.Controls.Add(titleLabel);

            _searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск по фильму, заказу, залу...",
                Location = new Point(245, 6),
                Size = new Size(535, 32)
            };
            AttachSearchEvents(_searchBox);
            this.Controls.Add(_searchBox);

            var mainPanel = new RoundedPanel
            {
                Location = new Point(125, 44),
                Size = new Size(655, 445),
                BackColor = PanelColor,
                CornerRadius = 18
            };
            this.Controls.Add(mainPanel);

            viewportPanel = new Panel
            {
                Location = new Point(12, 12),
                Size = new Size(631, 421),
                BackColor = PanelColor,
                AutoScroll = false
            };
            mainPanel.Controls.Add(viewportPanel);

            rowsPanel = new Panel
            {
                Location = new Point(0, 0),
                Width = 631,
                BackColor = PanelColor
            };
            viewportPanel.Controls.Add(rowsPanel);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(12, 462),
                Size = new Size(85, 42),
                Font = new Font("Segoe UI", 11F)
            };
            backBtn.Click += (s, e) => NavigateBack();
            this.Controls.Add(backBtn);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadTicketsAsync();
        }

        private async Task LoadTicketsAsync()
        {
            try
            {
                if (_userId <= 0)
                {
                    _allTickets = new List<UserTicketDto>();
                    ApplyFilter();
                    return;
                }

                _allTickets = await UserTicketRepository.GetByUserAsync(_userId);
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Ошибка загрузки билетов с сервера API:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);

                _allTickets = new List<UserTicketDto>();
                ApplyFilter();
            }
        }

        private void ApplyFilter()
        {
            var search = GetInputText(_searchBox)?.Trim();

            IEnumerable<UserTicketDto> query = _allTickets ?? new List<UserTicketDto>();

            if (!string.IsNullOrWhiteSpace(search) &&
                !string.Equals(search, "Поиск по фильму, заказу, залу...", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t =>
                    (t.MovieTitle ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (t.OrderNumber ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (t.HallName ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (t.SeatType ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.RowNumber.ToString() == search ||
                    t.SeatNumber.ToString() == search);
            }

            PopulateRows(query.ToList());
        }

        private void PopulateRows(List<UserTicketDto> tickets)
        {
            rowsPanel.SuspendLayout();
            ClearRowsPanel();

            if (tickets.Count == 0)
            {
                var emptyLabel = new Label
                {
                    Text = "Билеты не найдены.",
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = Color.FromArgb(180, 180, 180),
                    BackColor = PanelColor,
                    AutoSize = true,
                    Location = new Point(20, 22)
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
            int rowStep = 40;

            foreach (var ticket in tickets)
            {
                var movieLabel = new Label
                {
                    Text = ticket.MovieTitle ?? "",
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(185, 30),
                    Location = new Point(15, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(movieLabel);

                string info = $"{ticket.SessionDate:dd.MM.yyyy} {ticket.StartTime:hh\\:mm} — {ticket.HallName} — " +
                              $"ряд {ticket.RowNumber}, место {ticket.SeatNumber} ({ticket.SeatType}) — {ticket.Price:0.00}₽";
                toolTip.SetToolTip(movieLabel, ticket.MovieTitle + "\n" + info);

                var infoLabel = new Label
                {
                    Text = info,
                    Font = new Font("Segoe UI", 9.5F),
                    ForeColor = Color.FromArgb(200, 200, 200),
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(280, 30),
                    Location = new Point(205, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(infoLabel);
                toolTip.SetToolTip(infoLabel, info);

                var ticketsBtn = new TicketButton
                {
                    Text = "Билеты",
                    Location = new Point(495, rowY),
                    Size = new Size(120, 30),
                    Font = new Font("Segoe UI", 10F)
                };
                ticketsBtn.Click += (s, e) => ShowTicketDetails(ticket);
                rowsPanel.Controls.Add(ticketsBtn);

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

        private void ShowTicketDetails(UserTicketDto ticket)
        {
            // Если TicketInfoForm имеет конструктор с int (ticketId) — откроем её
            try
            {
                var formType = typeof(TicketInfoForm);
                var ctors = formType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
                var intCtor = ctors.FirstOrDefault(c =>
                {
                    var ps = c.GetParameters();
                    return ps.Length == 1 && ps[0].ParameterType == typeof(int);
                });

                if (intCtor != null)
                {
                    var infoForm = (Form)intCtor.Invoke(new object[] { ticket.TicketId });
                    infoForm.Show(this);
                    return;
                }
            }
            catch
            {
                // игнорируем и покажем MessageBox ниже
            }

            MessageBox.Show(this,
                $"Заказ: {ticket.OrderNumber}\n" +
                $"Фильм: {ticket.MovieTitle}\n" +
                $"Зал: {ticket.HallName}\n" +
                $"Дата/время: {ticket.SessionDate:dd.MM.yyyy} {ticket.StartTime:hh\\:mm}\n" +
                $"Место: ряд {ticket.RowNumber}, место {ticket.SeatNumber} ({ticket.SeatType})\n" +
                $"Цена: {ticket.Price:0.00} ₽\n" +
                $"Статус: {ticket.StatusName}\n" +
                $"Покупка: {ticket.PurchaseDatetime:dd.MM.yyyy HH:mm}",
                "Информация о билете",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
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

        private class TicketButton : Button
        {
            private bool isHovered = false;
            private bool isPressed = false;

            public TicketButton()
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
                pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(42, 42, 42));

                Color bgColor = isPressed
                    ? Color.FromArgb(60, 60, 60)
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
                this.Font = new Font("Segoe UI", 11F);
                this.Cursor = Cursors.Hand;
                this.TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

                using var path = CreateRoundedPath(this.ClientRectangle, this.Height / 2);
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