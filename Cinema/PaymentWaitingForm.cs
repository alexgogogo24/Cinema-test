using System;
using System.Drawing;
using System.Windows.Forms;

namespace CinemaApp.UI
{
    public class PaymentWaitingForm : Form
    {
        private System.Windows.Forms.Timer _timer;

        public PaymentWaitingForm()
        {
            this.Text = "Оплата";
            this.ClientSize = new Size(360, 140);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ControlBox = false;
            this.BackColor = Color.FromArgb(28, 28, 28);

            var lbl = new Label
            {
                Text = "Обработка оплаты...",
                ForeColor = Color.FromArgb(155, 0, 255),
                Font = new Font("Segoe UI", 12F),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 70
            };
            this.Controls.Add(lbl);

            var bar = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Location = new Point(40, 85),
                Size = new Size(280, 20)
            };
            this.Controls.Add(bar);

            _timer = new System.Windows.Forms.Timer { Interval = 1500 };
            _timer.Tick += (s, e) =>
            {
                _timer.Stop();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            this.Shown += (s, e) => _timer.Start();
        }
    }
}