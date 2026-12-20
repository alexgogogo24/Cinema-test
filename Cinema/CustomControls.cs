using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CinemaApp.UI
{
    public class RoundedPanel : Panel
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
                using var path = RoundedTextBox.GetRoundedRectPath(this.ClientRectangle, CornerRadius);
                this.Region = new Region(path);
            }
        }
    }

    public class PlaceholderTextBox : TextBox
    {
        private string placeholder = "";
        public Color PlaceholderColor { get; set; } = Color.FromArgb(155, 0, 255);

        public string PlaceholderText
        {
            get => placeholder;
            set { placeholder = value; Invalidate(); }
        }

        public PlaceholderTextBox()
        {
            this.BorderStyle = BorderStyle.None;
            this.BackColor = Color.FromArgb(45, 45, 45);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 11F);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F)
            {
                if (string.IsNullOrEmpty(this.Text) && !string.IsNullOrEmpty(placeholder))
                {
                    using var g = Graphics.FromHwnd(this.Handle);
                    TextRenderer.DrawText(
                        g,
                        placeholder,
                        this.Font,
                        new Rectangle(0, 0, this.Width, this.Height),
                        PlaceholderColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
        }
    }

    public class RoundedTextBox : UserControl
    {
        private PlaceholderTextBox innerTextBox;

        public string PlaceholderText
        {
            get => innerTextBox.PlaceholderText;
            set => innerTextBox.PlaceholderText = value;
        }

        public bool UseSystemPasswordChar
        {
            get => innerTextBox.UseSystemPasswordChar;
            set => innerTextBox.UseSystemPasswordChar = value;
        }

        public RoundedTextBox()
        {
            this.BackColor = Color.FromArgb(45, 45, 45);
            this.Size = new Size(320, 40);

            innerTextBox = new PlaceholderTextBox
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right
            };

            this.Controls.Add(innerTextBox);
            this.Resize += (s, e) => UpdateLayout();
            this.Load += (s, e) => UpdateLayout();
            this.Click += (s, e) => innerTextBox.Focus();
        }

        private void UpdateLayout()
        {
            innerTextBox.Width = this.Width - 30;
            innerTextBox.Location = new Point(15, (this.Height - innerTextBox.Height) / 2);

            using var path = GetRoundedRectPath(this.ClientRectangle, 10);
            this.Region = new Region(path);
        }

        public static GraphicsPath GetRoundedRectPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class PillButton : Button
    {
        public PillButton()
        {
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.BackColor = Color.Transparent;
            this.ForeColor = Color.FromArgb(155, 0, 255);
            this.Font = new Font("Segoe UI", 11F);
            this.Size = new Size(320, 44);
            this.Cursor = Cursors.Hand;
            this.SetStyle(
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

            using var path = RoundedTextBox.GetRoundedRectPath(this.ClientRectangle, this.Height / 2);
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

    public class FilterCheckBox : Control
    {
        private bool isChecked;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get => isChecked;
            set { isChecked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
        }

        public FilterCheckBox()
        {
            this.Size = new Size(175, 20);
            this.Cursor = Cursors.Hand;
            this.ForeColor = Color.FromArgb(155, 0, 255);
            this.Font = new Font("Segoe UI", 9.5F);
            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor,
                true);
            this.BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

            int boxSize = 13;
            int boxY = (this.Height - boxSize) / 2;
            Rectangle boxRect = new Rectangle(0, boxY, boxSize, boxSize);

            Color boxColor = isChecked ? Color.FromArgb(155, 0, 255) : Color.FromArgb(240, 240, 240);
            using (var brush = new SolidBrush(boxColor))
            {
                e.Graphics.FillRectangle(brush, boxRect);
            }

            if (isChecked)
            {
                using var pen = new Pen(Color.White, 1.5f);
                e.Graphics.DrawRectangle(pen, boxRect.X + 3, boxRect.Y + 3, boxSize - 6, boxSize - 6);
            }

            Rectangle textRect = new Rectangle(20, 0, this.Width - 20, this.Height);
            TextRenderer.DrawText(
                e.Graphics,
                this.Text,
                this.Font,
                textRect,
                this.ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !Checked;
        }
    }

    public class PosterButton : Button
    {
        public PosterButton()
        {
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.BackColor = Color.FromArgb(140, 0, 255);
            this.BackgroundImageLayout = ImageLayout.Stretch;
            this.Cursor = Cursors.Hand;
            this.Text = "";
            this.TabStop = false;
            this.SetStyle(ControlStyles.Selectable, false);
        }
    }

    public class AvatarButton : Button
    {
        public AvatarButton()
        {
            this.Size = new Size(52, 52);
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.BackColor = Color.Transparent;
            this.Cursor = Cursors.Hand;
            this.TabStop = false;

            this.SetStyle(
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);

            this.SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(this.Parent?.BackColor ?? Color.FromArgb(28, 28, 28));

            using (var bgBrush = new SolidBrush(Color.FromArgb(45, 45, 45)))
            {
                pevent.Graphics.FillEllipse(bgBrush, 0, 0, this.Width - 1, this.Height - 1);
            }

            using (var purpleBrush = new SolidBrush(Color.FromArgb(155, 0, 255)))
            {
                pevent.Graphics.FillEllipse(purpleBrush, 18, 9, 16, 16);
                pevent.Graphics.FillPie(purpleBrush, 11, 26, 30, 25, 180, 180);
            }
        }
    }
}