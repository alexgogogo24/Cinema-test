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
    public class BuyTicketForm : Form
    {
        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color PanelColor = Color.FromArgb(42, 42, 42);

        private readonly int _movieId;

        private ComboBox _sessionCombo;
        private ComboBox _paymentCombo;
        private ListBox _selectedList;
        private Label _totalLabel;
        private Label _titleLabel;
        private Panel _hallContainer;
        private Panel _hallPanel;
        private PillButton _payBtn;
        private PillButton _backBtn;

        private List<SessionForBuyDto> _sessions = new List<SessionForBuyDto>();
        private List<PaymentMethodDto> _paymentMethods = new List<PaymentMethodDto>();

        private SessionForBuyDto _selectedSession;
        private HashSet<(int Row, int Seat)> _occupiedSeats = new HashSet<(int, int)>();
        private readonly HashSet<(int Row, int Seat)> _selectedSeats = new HashSet<(int, int)>();

        private bool _suppressSessionChanged;
        private bool _backToMovieDetails = true;

        public BuyTicketForm(int movieId)
        {
            _movieId = movieId;

            this.Text = "Папина кассета — Покупка билета";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1200, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeUI();
        }

        private void InitializeUI()
        {
            _titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 17F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(20, 15)
            };
            this.Controls.Add(_titleLabel);

            _hallContainer = new RoundedPanel
            {
                Location = new Point(20, 60),
                Size = new Size(760, 620),
                BackColor = PanelColor,
                CornerRadius = 18
            };
            this.Controls.Add(_hallContainer);

            _hallPanel = new Panel
            {
                Location = new Point(10, 10),
                BackColor = PanelColor,
                AutoScroll = false
            };
            _hallContainer.Controls.Add(_hallPanel);

            var infoPanel = new RoundedPanel
            {
                Location = new Point(800, 60),
                Size = new Size(380, 620),
                BackColor = PanelColor,
                CornerRadius = 18
            };
            this.Controls.Add(infoPanel);

            var sessionLabel = new Label
            {
                Text = "Сеанс:",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.White,
                BackColor = PanelColor,
                AutoSize = true,
                Location = new Point(20, 15)
            };
            infoPanel.Controls.Add(sessionLabel);

            _sessionCombo = new ComboBox
            {
                Location = new Point(20, 40),
                Size = new Size(340, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(48, 48, 48),
                ForeColor = PurpleAccent,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F)
            };
            _sessionCombo.SelectedIndexChanged += SessionCombo_SelectedIndexChanged;
            infoPanel.Controls.Add(_sessionCombo);

            var paymentLabel = new Label
            {
                Text = "Способ оплаты:",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.White,
                BackColor = PanelColor,
                AutoSize = true,
                Location = new Point(20, 85)
            };
            infoPanel.Controls.Add(paymentLabel);

            _paymentCombo = new ComboBox
            {
                Location = new Point(20, 110),
                Size = new Size(340, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(48, 48, 48),
                ForeColor = PurpleAccent,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F)
            };
            infoPanel.Controls.Add(_paymentCombo);

            var selectedLabel = new Label
            {
                Text = "Выбранные места:",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.White,
                BackColor = PanelColor,
                AutoSize = true,
                Location = new Point(20, 155)
            };
            infoPanel.Controls.Add(selectedLabel);

            _selectedList = new ListBox
            {
                Location = new Point(20, 180),
                Size = new Size(340, 160),
                BackColor = Color.FromArgb(48, 48, 48),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5F)
            };
            infoPanel.Controls.Add(_selectedList);

            _totalLabel = new Label
            {
                Text = "Итого: 0.00 ₽",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = PurpleAccent,
                BackColor = PanelColor,
                AutoSize = true,
                Location = new Point(20, 355)
            };
            infoPanel.Controls.Add(_totalLabel);

            _payBtn = new PillButton
            {
                Text = "Оплатить",
                Location = new Point(20, 400),
                Size = new Size(340, 50),
                Font = new Font("Segoe UI", 12F)
            };
            _payBtn.Click += PayBtn_Click;
            infoPanel.Controls.Add(_payBtn);

            _backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(20, 470),
                Size = new Size(340, 50),
                Font = new Font("Segoe UI", 12F)
            };
            _backBtn.Click += (s, e) => NavigateBack();
            infoPanel.Controls.Add(_backBtn);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadSessionsAsync();
            await LoadPaymentMethodsAsync();
        }

        private async Task LoadSessionsAsync()
        {
            try
            {
                _sessions = await SessionRepository.GetByMovieAsync(_movieId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Ошибка загрузки сеансов с сервера API:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _sessions = new List<SessionForBuyDto>();
            }

            _suppressSessionChanged = true;
            _sessionCombo.Items.Clear();

            foreach (var s in _sessions)
                _sessionCombo.Items.Add(new SessionComboItem(s));

            if (_sessions.Count == 0)
            {
                _titleLabel.Text = "Нет доступных сеансов";
                _payBtn.Enabled = false;
            }
            else
            {
                _titleLabel.Text = $"Покупка билета — {_sessions[0].MovieTitle}";
                _sessionCombo.SelectedIndex = 0;
            }

            _suppressSessionChanged = false;

            if (_sessionCombo.SelectedItem is SessionComboItem first)
            {
                _selectedSession = first.Session;
                await LoadOccupiedAndBuildAsync();
            }
        }

        private async Task LoadPaymentMethodsAsync()
        {
            try
            {
                _paymentMethods = await SessionRepository.GetPaymentMethodsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Ошибка загрузки способов оплаты:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _paymentMethods = new List<PaymentMethodDto>();
            }

            _paymentCombo.Items.Clear();
            foreach (var pm in _paymentMethods)
                _paymentCombo.Items.Add(new PaymentComboItem(pm));

            if (_paymentCombo.Items.Count > 0)
                _paymentCombo.SelectedIndex = 0;
        }

        private async void SessionCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressSessionChanged) return;

            if (_sessionCombo.SelectedItem is SessionComboItem item)
            {
                _selectedSession = item.Session;
                _selectedSeats.Clear();
                UpdateSelectedInfo();
                await LoadOccupiedAndBuildAsync();
            }
        }

        private async Task LoadOccupiedAndBuildAsync()
        {
            if (_selectedSession == null) return;

            try
            {
                var occupied = await SessionRepository.GetOccupiedSeatsAsync(_selectedSession.Id);
                _occupiedSeats = occupied.Select(o => (o.RowNumber, o.SeatNumber)).ToHashSet();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Ошибка загрузки занятых мест:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _occupiedSeats = new HashSet<(int, int)>();
            }

            BuildHallScheme();
        }

        private void BuildHallScheme()
        {
            _hallPanel.SuspendLayout();
            ClearHallPanel();

            if (_selectedSession == null ||
                _selectedSession.RowsCount <= 0 ||
                _selectedSession.SeatsPerRow <= 0)
            {
                var noScheme = new Label
                {
                    Text = "Схема зала недоступна.",
                    ForeColor = Color.FromArgb(180, 180, 180),
                    BackColor = PanelColor,
                    Font = new Font("Segoe UI", 11F),
                    AutoSize = true,
                    Location = new Point(20, 20)
                };
                _hallPanel.Controls.Add(noScheme);
                _hallPanel.Size = new Size(_hallContainer.Width - 20, _hallContainer.Height - 20);
                _hallPanel.ResumeLayout(true);
                return;
            }

            int rows = _selectedSession.RowsCount;
            int seatsPerRow = _selectedSession.SeatsPerRow;
            int vipRows = _selectedSession.VipRows;

            int startX = 80;
            int startY = 20;
            int cellW = 32;
            int cellH = 32;

            for (int r = 1; r <= rows; r++)
            {
                int y = startY + (r - 1) * cellH;

                var rowLabel = new Label
                {
                    Text = $"Ряд {r}",
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.FromArgb(200, 200, 200),
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(65, 26),
                    Location = new Point(10, y + 3),
                    TextAlign = ContentAlignment.MiddleLeft
                };
                _hallPanel.Controls.Add(rowLabel);

                bool isVipRow = vipRows > 0 && r > (rows - vipRows);

                for (int s = 1; s <= seatsPerRow; s++)
                {
                    var seatBtn = new SeatButton
                    {
                        Row = r,
                        Seat = s,
                        IsVip = isVipRow,
                        IsOccupied = _occupiedSeats.Contains((r, s)),
                        IsSelected = _selectedSeats.Contains((r, s)),
                        Size = new Size(28, 28),
                        Location = new Point(startX + (s - 1) * cellW, y),
                        Text = s.ToString(),
                        Font = new Font("Segoe UI", 8.5F)
                    };

                    int row = r;
                    int seat = s;

                    seatBtn.Click += (sender, ev) =>
                    {
                        if (seatBtn.IsOccupied) return;

                        if (_selectedSeats.Contains((row, seat)))
                        {
                            _selectedSeats.Remove((row, seat));
                            seatBtn.IsSelected = false;
                        }
                        else
                        {
                            _selectedSeats.Add((row, seat));
                            seatBtn.IsSelected = true;
                        }

                        seatBtn.Invalidate();
                        UpdateSelectedInfo();
                    };

                    _hallPanel.Controls.Add(seatBtn);
                }
            }

            _hallPanel.Size = new Size(
                Math.Max(startX + seatsPerRow * cellW + 20, _hallContainer.Width - 20),
                Math.Max(startY + rows * cellH + 20, _hallContainer.Height - 20));

            _hallPanel.ResumeLayout(true);
            _hallPanel.BringToFront();
            _hallPanel.Invalidate();
        }

        private void ClearHallPanel()
        {
            var old = _hallPanel.Controls.Cast<Control>().ToList();
            _hallPanel.Controls.Clear();
            foreach (var c in old) c.Dispose();
        }

        private void UpdateSelectedInfo()
        {
            _selectedList.Items.Clear();

            if (_selectedSession == null)
            {
                _totalLabel.Text = "Итого: 0.00 ₽";
                return;
            }

            decimal sum = 0;

            foreach (var (row, seat) in _selectedSeats.OrderBy(x => x.Row).ThenBy(x => x.Seat))
            {
                bool isVip = _selectedSession.VipRows > 0 &&
                             row > (_selectedSession.RowsCount - _selectedSession.VipRows);

                decimal price = isVip ? _selectedSession.VipPrice : _selectedSession.BasePrice;
                if (price <= 0) price = _selectedSession.BasePrice;

                _selectedList.Items.Add(
                    $"Ряд {row}, место {seat} — {price:0.00} ₽{(isVip ? " (VIP)" : "")}");

                sum += price;
            }

            _totalLabel.Text = $"Итого: {sum:0.00} ₽";
        }

        private async void PayBtn_Click(object sender, EventArgs e)
        {
            if (_selectedSession == null)
            {
                MessageBox.Show(this, "Выберите сеанс.", "Покупка билета",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_selectedSeats.Count == 0)
            {
                MessageBox.Show(this, "Выберите хотя бы одно место.", "Покупка билета",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (UserSession.IsGuest || UserSession.UserId <= 0)
            {
                MessageBox.Show(this, "Для покупки билета войдите в аккаунт.", "Покупка билета",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_paymentCombo.SelectedItem is not PaymentComboItem paymentItem)
            {
                MessageBox.Show(this, "Выберите способ оплаты.", "Покупка билета",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var wait = new PaymentWaitingForm())
            {
                if (wait.ShowDialog(this) != DialogResult.OK)
                    return;
            }

            _payBtn.Enabled = false;
            try
            {
                // Получаем e-mail пользователя из профиля (или формируем технический)
                string buyerEmail = null;
                try
                {
                    var profile = await UserProfileRepository.GetAsync(UserSession.UserId);
                    buyerEmail = profile?.Email;
                }
                catch { /* если не удалось — не критично */ }

                if (string.IsNullOrWhiteSpace(buyerEmail))
                    buyerEmail = $"{UserSession.Login}@cinema.local";

                var seats = _selectedSeats
                    .OrderBy(x => x.Row).ThenBy(x => x.Seat)
                    .Select(x =>
                    {
                        bool isVip = _selectedSession.VipRows > 0 &&
                                     x.Row > (_selectedSession.RowsCount - _selectedSession.VipRows);
                        decimal price = isVip ? _selectedSession.VipPrice : _selectedSession.BasePrice;
                        if (price <= 0) price = _selectedSession.BasePrice;

                        return new CreateOrderSeatDto
                        {
                            RowNumber = x.Row,
                            SeatNumber = x.Seat,
                            SeatType = isVip ? "VIP" : "Стандарт",
                            Price = price
                        };
                    }).ToList();

                var req = new CreateOrderRequest
                {
                    UserId = UserSession.UserId,
                    SessionId = _selectedSession.Id,
                    BuyerEmail = buyerEmail,
                    PaymentMethodName = paymentItem.Method.Name,
                    StatusName = "Оплачен",
                    Seats = seats
                };

                var resp = await OrderRepository.CreateAsync(req);

                MessageBox.Show(this,
                    $"Оплата прошла успешно!\n\nЗаказ: {resp.OrderNumber}\nБилетов: {resp.TicketCount}\nСумма: {resp.TotalAmount:0.00} ₽",
                    "Покупка билета", MessageBoxButtons.OK, MessageBoxIcon.Information);

                _backToMovieDetails = false;

                var movieDetails = Application.OpenForms.OfType<MovieDetailsForm>().FirstOrDefault(f => !f.IsDisposed);
                movieDetails?.Close();

                var userTickets = Application.OpenForms.OfType<UserTicketsForm>().FirstOrDefault(f => !f.IsDisposed);
                if (userTickets != null)
                {
                    userTickets.Show();
                    userTickets.BringToFront();
                }
                else
                {
                    new UserTicketsForm().Show();
                }

                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Ошибка при оплате:\n" + ex.Message,
                    "Покупка билета", MessageBoxButtons.OK, MessageBoxIcon.Error);

                await LoadOccupiedAndBuildAsync();
                _selectedSeats.RemoveWhere(s => _occupiedSeats.Contains(s));
                UpdateSelectedInfo();
            }
            finally
            {
                _payBtn.Enabled = true;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);

            if (_backToMovieDetails && !this.IsDisposed)
            {
                var movieDetails = Application.OpenForms.OfType<MovieDetailsForm>().FirstOrDefault(f => !f.IsDisposed);
                if (movieDetails != null && !movieDetails.Visible)
                {
                    movieDetails.Show();
                    movieDetails.BringToFront();
                }
            }
        }

        private void NavigateBack()
        {
            _backToMovieDetails = true;

            var movieDetails = Application.OpenForms.OfType<MovieDetailsForm>().FirstOrDefault(f => !f.IsDisposed);
            if (movieDetails != null)
            {
                movieDetails.Show();
                movieDetails.BringToFront();
                movieDetails.Activate();
            }
            else
            {
                var catalog = Application.OpenForms.OfType<CatalogForm>().FirstOrDefault(f => !f.IsDisposed);
                if (catalog != null)
                {
                    catalog.Show();
                    catalog.BringToFront();
                }
                else
                {
                    new CatalogForm().Show();
                }
            }

            if (Application.OpenForms.Count > 0 && ReferenceEquals(Application.OpenForms[0], this))
                this.Hide();
            else
                this.Close();
        }

        private class SessionComboItem
        {
            public SessionForBuyDto Session { get; }
            public SessionComboItem(SessionForBuyDto session) => Session = session;
            public override string ToString()
                => $"{Session.SessionDate:dd.MM.yyyy} {Session.StartTime:hh\\:mm} — {Session.HallName} — {Session.BasePrice:0}₽ / VIP {Session.VipPrice:0}₽";
        }

        private class PaymentComboItem
        {
            public PaymentMethodDto Method { get; }
            public PaymentComboItem(PaymentMethodDto method) => Method = method;
            public override string ToString() => Method.Name;
        }

        private class SeatButton : Button
        {
            public int Row { get; set; }
            public int Seat { get; set; }
            public bool IsVip { get; set; }
            public bool IsOccupied { get; set; }
            public bool IsSelected { get; set; }

            private bool _hovered;

            public SeatButton()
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
                this.ForeColor = Color.White;
                this.TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                _hovered = true;
                if (!IsOccupied) Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _hovered = false;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                var g = pevent.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(this.Parent?.BackColor ?? Color.FromArgb(42, 42, 42));

                Color bg;
                Color fg;
                Color border;

                if (IsOccupied)
                {
                    bg = Color.FromArgb(60, 60, 60);
                    fg = Color.FromArgb(110, 110, 110);
                    border = Color.FromArgb(60, 60, 60);
                }
                else if (IsSelected)
                {
                    bg = Color.FromArgb(155, 0, 255);
                    fg = Color.White;
                    border = Color.White;
                }
                else if (IsVip)
                {
                    bg = _hovered ? Color.FromArgb(95, 65, 135) : Color.FromArgb(75, 45, 110);
                    fg = Color.Gold;
                    border = Color.Gold;
                }
                else
                {
                    bg = _hovered ? Color.FromArgb(70, 70, 70) : Color.FromArgb(48, 48, 48);
                    fg = Color.FromArgb(210, 210, 210);
                    border = Color.FromArgb(80, 80, 80);
                }

                using var path = CreateRoundedPath(this.ClientRectangle, 5);
                using var brush = new SolidBrush(bg);
                g.FillPath(brush, path);

                using var pen = new Pen(border, 1);
                g.DrawPath(pen, path);

                TextRenderer.DrawText(
                    g,
                    this.Text,
                    this.Font,
                    this.ClientRectangle,
                    fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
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