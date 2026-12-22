using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration;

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

            var searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск",
                Location = new Point(285, 8),
                Size = new Size(765, 32)
            };
            this.Controls.Add(searchBox);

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

            var toolTip = new ToolTip();

            var records = new (string Nick, string FullName)[]
            {
                ("user1", "Иванов Иван Иванович"),
                ("user2", "Петров Пётр Петрович Петрович Петрович Петрович"),
                ("user3", "Сидорова Анна Сергеевна Александровна Сергеевна"),
                ("user4", "Смирнов Алексей Викторович"),
                ("user5", "Кузнецова Мария Дмитриевна Дмитриевна Дмитриевна"),
                ("user6", "Волков Дмитрий Андреевич Сергеевич Александрович"),
                ("user7", "Морозова Екатерина Павловна Ивановна Петровна"),
                ("user8", "Новиков Сергей Михайлович"),
                ("user9", "Фёдорова Ольга Николаевна Владимировна Алексеевна"),
                ("user10", "Соколов Андрей Игоревич"),
                ("user11", "Михайлова Татьяна Романовна Денисовна Артёмовна"),
                ("user12", "Алексеев Никита Максимович"),
                ("user13", "Егорова Юлия Константиновна Викторовна Олеговна"),
                ("user14", "Павлов Артём Евгеньевич"),
                ("user15", "Семёнова Дарья Антоновна Ильинична Романовна")
            };

            int rowY = 14;
            int rowStep = 42;

            foreach (var rec in records)
            {
                string nick = rec.Nick;
                string fullName = rec.FullName;

                var nickLabel = new Label
                {
                    Text = nick,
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
                toolTip.SetToolTip(nickLabel, nick);

                var fioLabel = new Label
                {
                    Text = fullName,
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
                toolTip.SetToolTip(fioLabel, fullName);

                var deleteBtn = new RowActionButton
                {
                    Text = "Удалить",
                    Size = new Size(95, 30),
                    Location = new Point(490, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                rowsPanel.Controls.Add(deleteBtn);

                var editBtn = new RowActionButton
                {
                    Text = "Редактировать",
                    Size = new Size(130, 30),
                    Location = new Point(595, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                rowsPanel.Controls.Add(editBtn);

                var viewTicketsBtn = new RowActionButton
                {
                    Text = "Посмотреть билет",
                    Size = new Size(155, 30),
                    Location = new Point(735, rowY),
                    Font = new Font("Segoe UI", 10F)
                };
                rowsPanel.Controls.Add(viewTicketsBtn);

                rowY += rowStep;
            }

            rowsPanel.Height = rowY + 10;
            maxScroll = Math.Max(0, rowsPanel.Height - viewportPanel.Height);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(12, 558),
                Size = new Size(90, 44),
                Font = new Font("Segoe UI", 11.5F)
            };
            this.Controls.Add(backBtn);

            var addTicketBtn = new PillButton
            {
                Text = "Добавить билет",
                Location = new Point(1058, 558),
                Size = new Size(95, 44),
                Font = new Font("Segoe UI", 8.5F)
            };
            this.Controls.Add(addTicketBtn);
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
                this.BackColor = BgColorStatic;
                this.ForeColor = Color.FromArgb(155, 0, 255);
                this.Font = new Font("Segoe UI", 11F);
                this.Cursor = Cursors.Hand;
                this.TabStop = false;
            }

            private static Color BgColorStatic => Color.FromArgb(28, 28, 28);

            protected override void OnPaint(PaintEventArgs pevent)
            {
                pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                pevent.Graphics.Clear(BgColorStatic);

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