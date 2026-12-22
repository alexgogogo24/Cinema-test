using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class ReviewsForm : Form
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        private readonly Color PurpleAccent = Color.FromArgb(155, 0, 255);

        private Panel viewportPanel;
        private Panel rowsPanel;
        private int scrollY = 0;
        private int maxScroll = 0;

        public ReviewsForm()
        {
            this.Text = "Папина кассета — Отзывы";
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(900, 540);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(28, 28, 28);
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
                AutoSize = true,
                Location = new Point(90, 8)
            };
            this.Controls.Add(titleLabel);

            var searchBox = new RoundedTextBox
            {
                PlaceholderText = "Поиск",
                Location = new Point(245, 6),
                Size = new Size(535, 32)
            };
            this.Controls.Add(searchBox);

            var mainPanel = new RoundedPanel
            {
                Location = new Point(125, 44),
                Size = new Size(655, 465),
                BackColor = Color.FromArgb(42, 42, 42),
                CornerRadius = 18
            };
            this.Controls.Add(mainPanel);

            viewportPanel = new Panel
            {
                Location = new Point(15, 15),
                Size = new Size(625, 435),
                BackColor = Color.FromArgb(42, 42, 42),
                AutoScroll = false
            };
            mainPanel.Controls.Add(viewportPanel);

            rowsPanel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(625, 520),
                BackColor = Color.FromArgb(42, 42, 42)
            };
            viewportPanel.Controls.Add(rowsPanel);

            int rowY = 10;
            int rowHeight = 36;
            int rowStep = 46;

            for (int i = 0; i < 3; i++)
            {
                AddWriteReviewRow(rowY);
                rowY += rowStep;
            }

            AddViewReviewRow(rowY);
            rowY += rowStep;

            AddWriteReviewRow(rowY);

            rowsPanel.Height = Math.Max(rowsPanel.Height, rowY + rowHeight + 20);
            maxScroll = Math.Max(0, rowsPanel.Height - viewportPanel.Height);

            var backBtn = new PillButton
            {
                Text = "Назад",
                Location = new Point(10, 480),
                Size = new Size(85, 42),
                Font = new Font("Segoe UI", 11F)
            };
            this.Controls.Add(backBtn);
        }

        private void AddWriteReviewRow(int y)
        {
            var movieTitle = new Label
            {
                Text = "Название фильма",
                Font = new Font("Segoe UI", 11F),
                ForeColor = PurpleAccent,
                BackColor = Color.FromArgb(42, 42, 42),
                AutoSize = false,
                Size = new Size(165, 34),
                Location = new Point(5, y),
                TextAlign = ContentAlignment.MiddleLeft
            };
            rowsPanel.Controls.Add(movieTitle);

            var reviewInput = new ReviewInputBox
            {
                Location = new Point(175, y),
                Size = new Size(285, 34),
                PlaceholderText = "Написать отзыв..."
            };
            rowsPanel.Controls.Add(reviewInput);

            var sendBtn = new PillButton
            {
                Text = "Отправить отзыв",
                Location = new Point(472, y),
                Size = new Size(148, 34),
                Font = new Font("Segoe UI", 9.5F)
            };
            rowsPanel.Controls.Add(sendBtn);
        }

        private void AddViewReviewRow(int y)
        {
            var movieTitle = new Label
            {
                Text = "Название фильма",
                Font = new Font("Segoe UI", 11F),
                ForeColor = PurpleAccent,
                BackColor = Color.FromArgb(42, 42, 42),
                AutoSize = false,
                Size = new Size(165, 34),
                Location = new Point(5, y),
                TextAlign = ContentAlignment.MiddleLeft
            };
            rowsPanel.Controls.Add(movieTitle);

            var viewBtn = new PillButton
            {
                Text = "Посмотреть отзыв",
                Location = new Point(175, y),
                Size = new Size(175, 34),
                Font = new Font("Segoe UI", 9.5F)
            };
            rowsPanel.Controls.Add(viewBtn);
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
    }

    public class ReviewInputBox : UserControl
    {
        private TextBox innerTextBox;
        private string placeholder = "";

        public string PlaceholderText
        {
            get => placeholder;
            set { placeholder = value; innerTextBox.PlaceholderText = ""; Invalidate(); }
        }

        public ReviewInputBox()
        {
            this.BackColor = Color.FromArgb(100, 100, 100);
            this.Size = new Size(285, 34);

            innerTextBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(100, 100, 100),
                ForeColor = Color.FromArgb(155, 0, 255),
                Font = new Font("Segoe UI", 10F),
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
            innerTextBox.Width = this.Width - 20;
            innerTextBox.Location = new Point(10, (this.Height - innerTextBox.Height) / 2);

            using var path = RoundedTextBox.GetRoundedRectPath(this.ClientRectangle, 8);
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
                    new Rectangle(10, 0, this.Width - 20, this.Height),
                    Color.FromArgb(155, 0, 255),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }
}