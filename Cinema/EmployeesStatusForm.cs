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
    public class EmployeesStatusForm : Form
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
        private bool _suppressRoleUpdate = false;

        public EmployeesStatusForm()
        {
            this.Text = "Папина кассета — Сотрудники и статусы";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1340, 720);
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
                await LoadEmployeesAsync();
            };

            var titleLabel = new Label
            {
                Text = "Папина кассета",
                Font = new Font("Segoe UI", 16F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(170, 15)
            };
            this.Controls.Add(titleLabel);

            _searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск",
                Location = new Point(395, 10),
                Size = new Size(775, 34)
            };
            _searchBox.TextChanged += (s, e) =>
            {
                _searchTimer.Stop();
                _searchTimer.Start();
            };
            this.Controls.Add(_searchBox);

            var mainPanel = new RoundedPanel
            {
                Location = new Point(170, 70),
                Size = new Size(1000, 635),
                BackColor = PanelColor,
                CornerRadius = 22
            };
            this.Controls.Add(mainPanel);

            viewportPanel = new Panel
            {
                Location = new Point(15, 15),
                Size = new Size(970, 605),
                BackColor = PanelColor,
                AutoScroll = false
            };
            mainPanel.Controls.Add(viewportPanel);

            rowsPanel = new Panel
            {
                Location = new Point(0, 0),
                Width = 970,
                BackColor = PanelColor
            };
            viewportPanel.Controls.Add(rowsPanel);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(16, 650),
                Size = new Size(130, 55),
                Font = new Font("Segoe UI", 14F)
            };
            backBtn.Click += (s, e) =>
            {
                var adminForm = new AdminMenuForm();
                adminForm.Show();
                this.Close();
            };
            this.Controls.Add(backBtn);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await LoadEmployeesAsync();
        }

        private async Task LoadEmployeesAsync()
        {
            try
            {
                var search = _searchBox?.TextValue?.Trim();
                var users = await EmployeeRepository.GetEmployeesAsync(search);
                PopulateRows(users);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка загрузки пользователей из БД:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateRows(List<EmployeeItem> users)
        {
            rowsPanel.SuspendLayout();
            rowsPanel.Controls.Clear();

            _suppressRoleUpdate = true;
            var toolTip = new ToolTip();

            if (users.Count == 0)
            {
                var emptyLabel = new Label
                {
                    Text = "Пользователи не найдены.",
                    Font = new Font("Segoe UI", 12F),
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
                _suppressRoleUpdate = false;
                rowsPanel.ResumeLayout(true);
                return;
            }

            int rowY = 20;
            int rowStep = 48;

            foreach (var user in users)
            {
                var loginLabel = new Label
                {
                    Text = user.Login,
                    Font = new Font("Segoe UI", 12F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(100, 34),
                    Location = new Point(20, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(loginLabel);
                toolTip.SetToolTip(loginLabel, user.Login);

                var fioLabel = new Label
                {
                    Text = user.FullName,
                    Font = new Font("Segoe UI", 11.5F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(340, 34),
                    Location = new Point(130, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(fioLabel);
                toolTip.SetToolTip(fioLabel, user.FullName);

                var phoneLabel = new Label
                {
                    Text = user.Phone,
                    Font = new Font("Segoe UI", 11.5F),
                    ForeColor = PurpleAccent,
                    BackColor = PanelColor,
                    AutoSize = false,
                    Size = new Size(240, 34),
                    Location = new Point(485, rowY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };
                rowsPanel.Controls.Add(phoneLabel);
                toolTip.SetToolTip(phoneLabel, user.Phone);

                var statusCombo = new StatusComboBox
                {
                    Location = new Point(745, rowY),
                    Size = new Size(160, 34),
                    Font = new Font("Segoe UI", 11F)
                };
                statusCombo.Items.AddRange(new object[] { "admin", "menedger", "user" });
                statusCombo.SelectedItem = user.Status;

                int capturedUserId = user.Id;
                statusCombo.SelectedIndexChanged += async (s, e) =>
                {
                    if (_suppressRoleUpdate) return;
                    if (statusCombo.SelectedItem is string newStatus)
                    {
                        try
                        {
                            await EmployeeRepository.UpdateRoleAsync(capturedUserId, newStatus);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(this, "Не удалось обновить роль в БД:\n" + ex.Message,
                                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                };

                rowsPanel.Controls.Add(statusCombo);
                rowY += rowStep;
            }

            _suppressRoleUpdate = false;

            rowsPanel.Height = rowY + 15;
            maxScroll = Math.Max(0, rowsPanel.Height - viewportPanel.Height);
            scrollY = 0;
            rowsPanel.Top = 0;

            rowsPanel.ResumeLayout(true);
            rowsPanel.BringToFront();
            rowsPanel.Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEWHEEL)
            {
                int delta = (short)((long)m.WParam >> 16);
                ScrollBy(-Math.Sign(delta) * 55);
                return;
            }
            base.WndProc(ref m);
        }

        public void ScrollBy(int deltaY)
        {
            if (maxScroll <= 0) return;
            scrollY = Math.Clamp(scrollY + deltaY, 0, maxScroll);
            rowsPanel.Top = -scrollY;
        }

        private class RoundedPanel : Panel
        {
            public int CornerRadius { get; set; } = 20;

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
                this.Size = new Size(320, 34);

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

        private class StatusComboBox : ComboBox
        {
            public StatusComboBox()
            {
                this.DrawMode = DrawMode.OwnerDrawFixed;
                this.DropDownStyle = ComboBoxStyle.DropDownList;
                this.FlatStyle = FlatStyle.Flat;
                this.BackColor = Color.FromArgb(48, 48, 48);
                this.ForeColor = Color.FromArgb(155, 0, 255);
                this.ItemHeight = 26;
                this.Font = new Font("Segoe UI", 11F);
                this.Cursor = Cursors.Hand;

                this.MouseWheel += (s, e) =>
                {
                    var form = this.FindForm() as EmployeesStatusForm;
                    if (form != null)
                    {
                        var args = e as HandledMouseEventArgs;
                        if (args != null) args.Handled = true;
                        form.ScrollBy(-Math.Sign(e.Delta) * 55);
                    }
                };
            }

            protected override void OnDrawItem(DrawItemEventArgs e)
            {
                if (e.Index < 0) return;

                using var bgBrush = new SolidBrush(Color.FromArgb(48, 48, 48));
                e.Graphics.FillRectangle(bgBrush, e.Bounds);

                bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                Color textColor = isSelected ? Color.White : Color.FromArgb(155, 0, 255);
                Color bgColor = isSelected ? Color.FromArgb(80, 40, 120) : Color.FromArgb(48, 48, 48);

                using var selBrush = new SolidBrush(bgColor);
                e.Graphics.FillRectangle(selBrush, e.Bounds);

                string text = this.Items[e.Index]?.ToString() ?? "";
                TextRenderer.DrawText(
                    e.Graphics,
                    text,
                    this.Font,
                    e.Bounds,
                    textColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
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