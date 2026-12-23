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
    public class HallsEditForm : Form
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

        public HallsEditForm()
        {
            this.Text = "Папина кассета — Редактирование залов";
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
                await LoadHallsAsync();
            };

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 15F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(175, 10)
            };
            this.Controls.Add(titleLabel);

            _searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск по названию или типу зала",
                Location = new Point(350, 8),
                Size = new Size(655, 32)
            };
            _searchBox.TextChanged += (s, e) =>
            {
                _searchTimer.Stop();
                _searchTimer.Start();
            };
            this.Controls.Add(_searchBox);

            var mainPanel = new RoundedPanel
            {
                Location = new Point(160, 55),
                Size = new Size(840, 545),
                BackColor = PanelColor,
                CornerRadius = 18
            };
            this.Controls.Add(mainPanel);

            viewportPanel = new Panel
            {
                Location = new Point(12, 12),
                Size = new Size(816, 521),
                BackColor = PanelColor,
                AutoScroll = false
            };
            mainPanel.Controls.Add(viewportPanel);

            rowsPanel = new Panel
            {
                Location = new Point(0, 0),
                Width = 816,
                BackColor = PanelColor
            };
            viewportPanel.Controls.Add(rowsPanel);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(14, 556),
                Size = new Size(115, 48),
                Font = new Font("Segoe UI", 13F)
            };
            backBtn.Click += (s, e) => NavigateBackToAdmin();
            this.Controls.Add(backBtn);

            var addHallBtn = new PillButton
            {
                Text = "Добавить зал",
                Location = new Point(1008, 556),
                Size = new Size(138, 48),
                Font = new Font("Segoe UI", 10.5F)
            };
            addHallBtn.Click += async (s, e) => await ShowAddHallDialogAsync();
            this.Controls.Add(addHallBtn);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadHallsAsync();
        }

        private async Task LoadHallsAsync()
        {
            try
            {
                var search = _searchBox?.TextValue?.Trim();
                var halls = await HallEditRepository.GetHallsAsync(search);
                PopulateRows(halls);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка загрузки залов из БД:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateRows(List<HallEditItem> halls)
        {
            rowsPanel.SuspendLayout();
            ClearRowsPanel();

            if (halls.Count == 0)
            {
                var emptyLabel = new Label
                {
                    Text = "Залы не найдены.",
                    Font = new Font("Segoe UI", 11.5F),
                    ForeColor = Color.FromArgb(180, 180, 180),
                    BackColor = PanelColor,
                    AutoSize = true,
                    Location = new Point(28, 18)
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
            int rowStep = 44;

            foreach (var hall in halls)
            {
                int hallId = hall.Id;

                var hallLabel = new Label
                {
                    Text = hall.DisplayTitle,
                    Font = new Font("Segoe UI", 11.5F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(230, 32),
                    Location = new Point(28, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(hallLabel);
                toolTip.SetToolTip(hallLabel, hall.DisplayTitle);

                var deleteBtn = new RowActionButton
                {
                    Text = "Удалить",
                    Size = new Size(115, 32),
                    Location = new Point(260, rowY),
                    Font = new Font("Segoe UI", 10.5F)
                };
                deleteBtn.Click += async (s, e) =>
                {
                    var res = MessageBox.Show(this,
                        $"Удалить зал «{hall.Name}» и все его сеансы/билеты?",
                        "Подтверждение удаления",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                    if (res != DialogResult.Yes) return;

                    try
                    {
                        await HallEditRepository.DeleteHallAsync(hallId);
                        await LoadHallsAsync();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Ошибка удаления зала:\n" + ex.Message,
                            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                rowsPanel.Controls.Add(deleteBtn);

                var editBtn = new RowActionButton
                {
                    Text = "Редактировать",
                    Size = new Size(155, 32),
                    Location = new Point(390, rowY),
                    Font = new Font("Segoe UI", 10.5F)
                };
                editBtn.Click += async (s, e) => await ShowEditHallDialogAsync(hall);
                rowsPanel.Controls.Add(editBtn);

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

        private async Task ShowAddHallDialogAsync()
        {
            try
            {
                var hallTypes = await HallEditRepository.GetHallTypesAsync();
                using var dialog = new HallDialogForm("Добавить зал", hallTypes, null);

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    await HallEditRepository.AddHallAsync(
                        dialog.HallName,
                        dialog.HallTypeId,
                        dialog.Capacity,
                        dialog.RowsCount,
                        dialog.SeatsPerRow,
                        dialog.VipRows);

                    await LoadHallsAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка добавления зала:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task ShowEditHallDialogAsync(HallEditItem hall)
        {
            try
            {
                var hallTypes = await HallEditRepository.GetHallTypesAsync();
                using var dialog = new HallDialogForm("Редактировать зал", hallTypes, hall);

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    await HallEditRepository.UpdateHallAsync(
                        hall.Id,
                        dialog.HallName,
                        dialog.HallTypeId,
                        dialog.Capacity,
                        dialog.RowsCount,
                        dialog.SeatsPerRow,
                        dialog.VipRows);

                    await LoadHallsAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка сохранения зала:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
                    scrollY -= Math.Sign(delta) * 55;
                    scrollY = Math.Clamp(scrollY, 0, maxScroll);
                    rowsPanel.Top = -scrollY;
                }
                return;
            }
            base.WndProc(ref m);
        }

        // ================== ДИАЛОГ ДОБАВЛЕНИЯ / РЕДАКТИРОВАНИЯ ЗАЛА ==================

        private class HallDialogForm : Form
        {
            private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
            private readonly Color BgColor = Color.FromArgb(28, 28, 28);

            private readonly TextBox _nameBox;
            private readonly ComboBox _typeCombo;
            private readonly NumericUpDown _capacityNum;
            private readonly NumericUpDown _rowsNum;
            private readonly NumericUpDown _seatsNum;
            private readonly NumericUpDown _vipRowsNum;

            public string HallName => _nameBox.Text.Trim();
            public int HallTypeId => (_typeCombo.SelectedItem as HallTypeItem)?.Id ?? 1;
            public int Capacity => (int)_capacityNum.Value;
            public int RowsCount => (int)_rowsNum.Value;
            public int SeatsPerRow => (int)_seatsNum.Value;
            public int VipRows => (int)_vipRowsNum.Value;

            public HallDialogForm(string title, List<HallTypeItem> hallTypes, HallEditItem existing)
            {
                this.Text = title;
                this.ClientSize = new Size(420, 390);
                this.StartPosition = FormStartPosition.CenterParent;
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.MaximizeBox = false;
                this.MinimizeBox = false;
                this.BackColor = BgColor;

                int y = 18;

                AddLabel("Название зала:", 20, y);
                _nameBox = new TextBox
                {
                    Location = new Point(170, y),
                    Size = new Size(220, 26),
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent,
                    BorderStyle = BorderStyle.FixedSingle,
                    Text = existing?.Name ?? ""
                };
                this.Controls.Add(_nameBox);
                y += 42;

                AddLabel("Тип зала:", 20, y);
                _typeCombo = new ComboBox
                {
                    Location = new Point(170, y),
                    Size = new Size(220, 26),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent,
                    FlatStyle = FlatStyle.Flat
                };
                foreach (var t in hallTypes) _typeCombo.Items.Add(t);
                if (existing != null)
                {
                    var match = hallTypes.FirstOrDefault(t => t.Id == existing.HallTypeId);
                    if (match != null) _typeCombo.SelectedItem = match;
                }
                if (_typeCombo.SelectedIndex < 0 && _typeCombo.Items.Count > 0)
                    _typeCombo.SelectedIndex = 0;
                this.Controls.Add(_typeCombo);
                y += 42;

                AddLabel("Вместимость:", 20, y);
                _capacityNum = AddNumeric(170, y, 220, 1, 10000, existing?.Capacity ?? 50);
                y += 42;

                AddLabel("Количество рядов:", 20, y);
                _rowsNum = AddNumeric(170, y, 220, 1, 200, existing?.RowsCount ?? 5);
                y += 42;

                AddLabel("Мест в ряду:", 20, y);
                _seatsNum = AddNumeric(170, y, 220, 1, 200, existing?.SeatsPerRow ?? 10);
                y += 42;

                AddLabel("VIP-рядов:", 20, y);
                _vipRowsNum = AddNumeric(170, y, 220, 0, 200, existing?.VipRows ?? 0);
                y += 52;

                var okBtn = new Button
                {
                    Text = "Сохранить",
                    Location = new Point(170, y),
                    Size = new Size(110, 34),
                    DialogResult = DialogResult.OK,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = PurpleAccent
                };
                var cancelBtn = new Button
                {
                    Text = "Отмена",
                    Location = new Point(290, y),
                    Size = new Size(100, 34),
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
                    if (this.DialogResult == DialogResult.OK && string.IsNullOrWhiteSpace(_nameBox.Text))
                    {
                        MessageBox.Show(this, "Введите название зала.", "Внимание",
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
                this.Size = new Size(320, 32);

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