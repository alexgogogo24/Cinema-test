using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class MovieAddForm : Form
    {
        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color InputBg = Color.FromArgb(48, 48, 48);

        public MovieAddForm()
        {
            this.Text = "Папина кассета — Добавление фильма";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1170, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;

            InitializeUI();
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

            var posterBox = new Panel
            {
                Location = new Point(60, 60),
                Size = new Size(290, 350),
                BackColor = Color.FromArgb(145, 0, 255)
            };
            this.Controls.Add(posterBox);

            var genreInput = new RoundedInputBox
            {
                PlaceholderText = "Жанр",
                Location = new Point(60, 432),
                Size = new Size(290, 42),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(genreInput);

            var durationInput = new RoundedInputBox
            {
                PlaceholderText = "Длительность",
                Location = new Point(60, 486),
                Size = new Size(290, 42),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(durationInput);

            var titleInput = new RoundedInputBox
            {
                PlaceholderText = "Название",
                Location = new Point(440, 60),
                Size = new Size(650, 42),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(titleInput);

            var yearInput = new RoundedInputBox
            {
                PlaceholderText = "Год",
                Location = new Point(440, 112),
                Size = new Size(200, 42),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(yearInput);

            var descriptionInput = new MultilineRoundedInputBox
            {
                PlaceholderText = "Описание",
                Location = new Point(440, 166),
                Size = new Size(650, 354),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(descriptionInput);

            var backButton = new PillButton
            {
                Text = "Назад",
                Location = new Point(18, 560),
                Size = new Size(130, 56),
                Font = new Font("Segoe UI", 14F)
            };
            this.Controls.Add(backButton);

            var addButton = new PillButton
            {
                Text = "Добавить",
                Location = new Point(1022, 560),
                Size = new Size(130, 56),
                Font = new Font("Segoe UI", 14F)
            };
            this.Controls.Add(addButton);
        }

        private class RoundedInputBox : UserControl
        {
            private readonly TextBox innerTextBox;
            private readonly Label placeholderLabel;

            public string PlaceholderText
            {
                get => placeholderLabel.Text;
                set => placeholderLabel.Text = value;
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

            public string PlaceholderText
            {
                get => placeholderLabel.Text;
                set => placeholderLabel.Text = value;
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