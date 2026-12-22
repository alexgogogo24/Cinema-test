using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class SessionAddForm : Form
    {
        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);
        private readonly Color BgColor = Color.FromArgb(28, 28, 28);
        private readonly Color InputBg = Color.FromArgb(48, 48, 48);

        public SessionAddForm()
        {
            this.Text = "Папина кассета — Добавление сеанса";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(1100, 650);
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
                Font = new Font("Segoe UI", 18F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(60, 20)
            };
            this.Controls.Add(headerLabel);

            var titleLabel = new Label
            {
                Text = "Название",
                Font = new Font("Segoe UI", 18F),
                ForeColor = PurpleAccent,
                BackColor = BgColor,
                AutoSize = true,
                Location = new Point(265, 20)
            };
            this.Controls.Add(titleLabel);

            var posterBox = new Panel
            {
                Location = new Point(60, 65),
                Size = new Size(270, 380),
                BackColor = Color.FromArgb(145, 0, 255)
            };
            this.Controls.Add(posterBox);

            var timeInput = new RoundedInputBox
            {
                PlaceholderText = "Время",
                Location = new Point(390, 65),
                Size = new Size(260, 44),
                Font = new Font("Segoe UI", 14F)
            };
            this.Controls.Add(timeInput);

            var hallInput = new RoundedInputBox
            {
                PlaceholderText = "зал",
                Location = new Point(390, 125),
                Size = new Size(260, 44),
                Font = new Font("Segoe UI", 14F)
            };
            this.Controls.Add(hallInput);

            var acceptButton = new PillButton
            {
                Text = "Принять",
                Location = new Point(390, 280),
                Size = new Size(145, 65),
                Font = new Font("Segoe UI", 12F)
            };
            this.Controls.Add(acceptButton);

            var backButton = new PillButton
            {
                Text = "Назад",
                Location = new Point(20, 540),
                Size = new Size(125, 60),
                Font = new Font("Segoe UI", 15F)
            };
            this.Controls.Add(backButton);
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
                this.Size = new Size(260, 44);

                innerTextBox = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    BackColor = Color.FromArgb(48, 48, 48),
                    ForeColor = Color.FromArgb(155, 0, 255),
                    Font = new Font("Segoe UI", 14F),
                    Anchor = AnchorStyles.Left | AnchorStyles.Right
                };

                placeholderLabel = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 14F),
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

        private class PillButton : Button
        {
            private bool isHovered;
            private bool isPressed;

            public PillButton()
            {
                this.SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.ResizeRedraw,
                    true);
                this.SetStyle(ControlStyles.Selectable, false);

                this.FlatStyle = FlatStyle.Flat;
                this.FlatAppearance.BorderSize = 0;
                this.BackColor = Color.FromArgb(28, 28, 28);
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
                pevent.Graphics.Clear(Color.FromArgb(28, 28, 28));

                Color bg = isPressed
                    ? Color.FromArgb(64, 64, 64)
                    : isHovered
                        ? Color.FromArgb(56, 56, 56)
                        : Color.FromArgb(48, 48, 48);

                using var path = CreateRoundedPath(this.ClientRectangle, this.Height / 2);
                using var brush = new SolidBrush(bg);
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