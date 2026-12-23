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
    public class TicketsEditForm : Form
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

        public TicketsEditForm()
        {
            this.Text = "Папина кассета — Редакция билетов";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1160, 620);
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
                await LoadTicketsAsync();
            };

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(115, 10)
            };
            this.Controls.Add(titleLabel);

            _searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск по логину, ФИО, заказу или типу места",
                Location = new Point(285, 8),
                Size = new Size(765, 32)
            };
            _searchBox.TextChanged += (s, e) =>
            {
                _searchTimer.Stop();
                _searchTimer.Start();
            };
            this.Controls.Add(_searchBox);

            var mainPanel = new RoundedPanel
            {
                Location = new Point(110, 50),
                Size = new Size(940, 535),
                BackColor = PanelColor,
                CornerRadius = 18
            };
            this.Controls.Add(mainPanel);

            viewportPanel = new Panel
            {
                Location = new Point(10, 10),
                Size = new Size(920, 515),
                BackColor = PanelColor,
                AutoScroll = false
            };
            mainPanel.Controls.Add(viewportPanel);

            rowsPanel = new Panel
            {
                Location = new Point(0, 0),
                Width = 920,
                BackColor = PanelColor
            };
            viewportPanel.Controls.Add(rowsPanel);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(12, 558),
                Size = new Size(90, 44),
                Font = new Font("Segoe UI", 11.5F)
            };
            backBtn.Click += (s, e) => NavigateBackToAdmin();
            this.Controls.Add(backBtn);

            var addTicketBtn = new PillButton
            {
                Text = "Добавить билет",
                Location = new Point(1058, 558),
                Size = new Size(95, 44),
                Font = new Font("Segoe UI", 8.5F)
            };
            addTicketBtn.Click += async (s, e) => await ShowAddTicketDialogAsync();
            this.Controls.Add(addTicketBtn);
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
                var search = _searchBox?.TextValue?.Trim();
                var tickets = await TicketEditRepository.GetTicketsAsync(search);
                PopulateRows(tickets);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка загрузки билетов из API:\n" + ex.Message,
                    "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);

                PopulateRows(new List<TicketEditItem>());
            }
        }

        private void PopulateRows(List<TicketEditItem> tickets)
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
                    Location = new Point(20, 18)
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
            int rowY = 14;
            int rowStep = 42;

            foreach (var ticket in tickets)
            {
                int ticketId = ticket.Id;

                var nickLabel = new Label
                {
                    Text = ticket.DisplayLogin,
                    Font = new Font("Segoe UI", 10.5F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(80, 30),
                    Location = new Point(15, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(nickLabel);
                toolTip.SetToolTip(nickLabel, ticket.DisplayLogin);

                var fioLabel = new Label
                {
                    Text = ticket.DisplayInfo,
                    Font = new Font("Segoe UI", 9.5F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(380, 30),
                    Location = new Point(100, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(fioLabel);
                toolTip.SetToolTip(fioLabel, ticket.DisplayInfo);

                var deleteBtn = new RowActionButton
                {
                    Text = "Удалить",
                    Size = new Size(95, 30),
                    Location = new Point(490, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                deleteBtn.Click += async (s, e) =>
                {
                    var res = MessageBox.Show(this,
                        $"Удалить билет #{ticket.Id} (Ряд {ticket.RowNumber}, Место {ticket.SeatNumber})?",
                        "Подтверждение удаления",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                    if (res != DialogResult.Yes) return;

                    try
                    {
                        await TicketEditRepository.DeleteTicketAsync(ticketId);
                        await LoadTicketsAsync();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Ошибка удаления билета:\n" + ex.Message,
                            "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                rowsPanel.Controls.Add(deleteBtn);

                var editBtn = new RowActionButton
                {
                    Text = "Редактировать",
                    Size = new Size(130, 30),
                    Location = new Point(595, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                editBtn.Click += async (s, e) => await ShowEditTicketDialogAsync(ticket);
                rowsPanel.Controls.Add(editBtn);

                var viewTicketsBtn = new RowActionButton
                {
                    Text = "Посмотреть билет",
                    Size = new Size(155, 30),
                    Location = new Point(735, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                viewTicketsBtn.Click += (s, e) => OpenTicketInfo(ticket);
                rowsPanel.Controls.Add(viewTicketsBtn);

                rowY += rowStep;
            }

            rowsPanel.Height = rowY + 10;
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

        private async Task ShowEditTicketDialogAsync(TicketEditItem ticket)
        {
            using var dialog = new TicketDialogForm(
                "Редактировать билет",
                ticket.OrderId,
                ticket.RowNumber,
                ticket.SeatNumber,
                ticket.SeatType,
                ticket.Price,
                isEdit: true);

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    await TicketEditRepository.UpdateTicketAsync(
                        ticket.Id,
                        dialog.RowNumber,
                        dialog.SeatNumber,
                        dialog.SeatType,
                        dialog.Price);

                    await LoadTicketsAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Ошибка сохранения билета:\n" + ex.Message,
                        "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async Task ShowAddTicketDialogAsync()
        {
            using var dialog = new TicketDialogForm(
                "Добавить билет",
                1,
                1,
                1,
                "Стандарт",
                0m,
                isEdit: false);

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    await TicketEditRepository.AddTicketAsync(
                        dialog.OrderId,
                        dialog.RowNumber,
                        dialog.SeatNumber,
                        dialog.SeatType,
                        dialog.Price);

                    await LoadTicketsAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Ошибка добавления билета:\n" + ex.Message,
                        "Ошибка API", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OpenTicketInfo(TicketEditItem ticket)
        {
            try
            {
                var formType = typeof(TicketInfoForm);
                var ctors = formType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
                Form form = null;

                // 1) Приоритет — админский конструктор TicketInfoForm(TicketEditItem)
                var editCtor = ctors.FirstOrDefault(c =>
                {
                    var ps = c.GetParameters();
                    return ps.Length == 1 && ps[0].ParameterType == typeof(TicketEditItem);
                });

                if (editCtor != null)
                {
                    form = (Form)editCtor.Invoke(new object[] { ticket });
                }
                else
                {
                    // 2) Fallback — пустой конструктор + свойство AdminTicket
                    var emptyCtor = ctors.FirstOrDefault(c => c.GetParameters().Length == 0);
                    if (emptyCtor != null)
                    {
                        form = (Form)emptyCtor.Invoke(null);
                        var adminProp = formType.GetProperty("AdminTicket",
                            BindingFlags.Public | BindingFlags.Instance);
                        if (adminProp != null && adminProp.CanWrite &&
                            adminProp.PropertyType == typeof(TicketEditItem))
                        {
                            adminProp.SetValue(form, ticket);
                        }
                    }
                }

                if (form != null)
                {
                    form.Show(this);
                    return;
                }

                ShowTicketInfoFallback(ticket);
            }
            catch (Exception ex)
            {
                ShowTicketInfoFallback(ticket, ex.Message);
            }
        }

        private void ShowTicketInfoFallback(TicketEditItem t, string error = null)
        {
            var msg =
                $"Билет #{t.Id}\n" +
                $"Заказ: #{t.OrderId}\n" +
                $"Логин: {(string.IsNullOrWhiteSpace(t.Login) ? "—" : t.Login)}\n" +
                $"ФИО: {(string.IsNullOrWhiteSpace(t.FullName) ? "—" : t.FullName)}\n" +
                $"Ряд: {t.RowNumber}, Место: {t.SeatNumber}\n" +
                $"Тип: {t.SeatType}\n" +
                $"Цена: {t.Price:0.00} ₽";

            if (!string.IsNullOrEmpty(error))
                msg += $"\n\n(Не удалось открыть TicketInfoForm: {error})";

            MessageBox.Show(this, msg, "Информация о билете",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void NavigateBackToAdmin()
        {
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

        // ================== ДИАЛОГ ДОБАВЛЕНИЯ / РЕДАКТИРОВАНИЯ БИЛЕТА ==================

        private class TicketDialogForm : Form
        {
            private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
            private readonly Color BgColor = Color.FromArgb(28, 28, 28);

            private readonly NumericUpDown _orderNum;
            private readonly NumericUpDown _rowNum;
            private readonly NumericUpDown _seatNum;
            private readonly TextBox _seatTypeBox;
            private readonly NumericUpDown _priceNum;

            public int OrderId => (int)_orderNum.Value;
            public int RowNumber => (int)_rowNum.Value;
            public int SeatNumber => (int)_seatNum.Value;
            public string SeatType => string.IsNullOrWhiteSpace(_seatTypeBox.Text) ? "Стандарт" : _seatTypeBox.Text.Trim();
            public decimal Price => _priceNum.Value;

            public TicketDialogForm(string title, int orderId, int rowNumber, int seatNumber,
                string seatType, decimal price, bool isEdit)
            {
                this.Text = title;
                this.ClientSize = new Size(380, 320);
                this.StartPosition = FormStartPosition.CenterParent;
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.MaximizeBox = false;
                this.MinimizeBox = false;
                this.BackColor = BgColor;

                int y = 18;

                AddLabel("Заказ (ID):", 20, y);
                _orderNum = AddNumeric(160, y, 180, 1, 1000000, orderId);
                if (isEdit) _orderNum.Enabled = false;
                y += 40;

                AddLabel("Ряд:", 20, y);
                _rowNum = AddNumeric(160, y, 180, 1, 100, rowNumber);
                y += 40;

                AddLabel("Место:", 20, y);
                _seatNum = AddNumeric(160, y, 180, 1, 1000, seatNumber);
                y += 40;

                AddLabel("Тип места:", 20, y);
                _seatTypeBox = new TextBox
                {
                    Location = new Point(160, y),
                    Size = new Size(180, 26),
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent,
                    BorderStyle = BorderStyle.FixedSingle,
                    Text = seatType ?? "Стандарт"
                };
                this.Controls.Add(_seatTypeBox);
                y += 40;

                AddLabel("Цена (₽):", 20, y);
                _priceNum = new NumericUpDown
                {
                    Location = new Point(160, y),
                    Size = new Size(180, 26),
                    Minimum = 0,
                    Maximum = 100000,
                    DecimalPlaces = 2,
                    Increment = 10,
                    Value = Math.Clamp(price, 0, 100000),
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                this.Controls.Add(_priceNum);
                y += 50;

                var okBtn = new Button
                {
                    Text = "Сохранить",
                    Location = new Point(160, y),
                    Size = new Size(90, 34),
                    DialogResult = DialogResult.OK,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                var cancelBtn = new Button
                {
                    Text = "Отмена",
                    Location = new Point(260, y),
                    Size = new Size(80, 34),
                    DialogResult = DialogResult.Cancel,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                this.Controls.Add(okBtn);
                this.Controls.Add(cancelBtn);
                this.AcceptButton = okBtn;
                this.CancelButton = cancelBtn;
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

            private NumericUpDown AddNumeric(int x, int y, int width, decimal min, decimal max, decimal value)
            {
                var num = new NumericUpDown
                {
                    Location = new Point(x, y),
                    Size = new Size(width, 26),
                    Minimum = min,
                    Maximum = max,
                    Value = Math.Clamp(value, min, max),
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                this.Controls.Add(num);
                return num;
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

        private class RoundedTextBox : UserControl
        {
            private readonly TextBox innerTextBox;
            private string placeholder = "";

            public string PlaceholderText
            {
                get => placeholder;
                set { placeholder = value; Invalidate(); }
            }

            // Добавлено свойство TextValue, которого не хватало:
            public string TextValue
            {
                get => innerTextBox?.Text ?? string.Empty;
                set
                {
                    if (innerTextBox != null && innerTextBox.Text != (value ?? string.Empty))
                        innerTextBox.Text = value ?? string.Empty;
                    Invalidate();
                }
            }

            public override string Text
            {
                get => innerTextBox?.Text ?? base.Text;
                set
                {
                    base.Text = value;
                    if (innerTextBox != null && innerTextBox.Text != (value ?? string.Empty))
                        innerTextBox.Text = value ?? string.Empty;
                    Invalidate();
                }
            }

            public RoundedTextBox()
            {
                this.SetStyle(ControlStyles.SupportsTransparentBackColor, true);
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

                // Важно: пробрасываем TextChanged наружу, чтобы работал _searchBox.TextChanged
                innerTextBox.TextChanged += (s, e) =>
                {
                    OnTextChanged(EventArgs.Empty);
                    Invalidate();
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
                this.Font = new Font("Segoe UI", 11F);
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