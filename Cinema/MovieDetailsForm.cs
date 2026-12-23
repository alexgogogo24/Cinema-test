using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cinema;
using Cinema.Shared;

namespace CinemaApp.UI
{
    public class MovieDetailsForm : Form
    {
        private readonly int _movieId;
        private readonly Image _initialPoster;

        private PictureBox posterBox;
        private Label titleLabel;
        private Label infoLabel;
        private Label genresLabel;
        private Label directorLabel;
        private Label castLabel;
        private TextBox descriptionBox;
        private ListBox sessionsList;
        private PillButton backBtn;
        private PillButton buyBtn;

        public MovieDetailsForm(int movieId, Image initialPoster = null)
        {
            _movieId = movieId;
            _initialPoster = initialPoster;
            InitializeUI();
        }

        private void InitializeUI()
        {
            this.Text = "Папина кассета — Информация о фильме";
            this.ClientSize = new Size(1200, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(28, 28, 28);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            posterBox = new PictureBox
            {
                Location = new Point(45, 90),
                Size = new Size(280, 400),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.FromArgb(42, 42, 42)
            };
            this.Controls.Add(posterBox);

            titleLabel = new Label
            {
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                ForeColor = Color.FromArgb(155, 0, 255),
                Location = new Point(360, 80),
                Size = new Size(790, 50)
            };
            this.Controls.Add(titleLabel);

            infoLabel = new Label
            {
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.White,
                Location = new Point(360, 135),
                Size = new Size(790, 30)
            };
            this.Controls.Add(infoLabel);

            genresLabel = new Label
            {
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(200, 200, 200),
                Location = new Point(360, 170),
                Size = new Size(790, 30)
            };
            this.Controls.Add(genresLabel);

            directorLabel = new Label
            {
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.White,
                Location = new Point(360, 205),
                Size = new Size(790, 30)
            };
            this.Controls.Add(directorLabel);

            castLabel = new Label
            {
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(200, 200, 200),
                Location = new Point(360, 240),
                Size = new Size(790, 55)
            };
            this.Controls.Add(castLabel);

            descriptionBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 10F),
                BackColor = Color.FromArgb(42, 42, 42),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(360, 305),
                Size = new Size(790, 140)
            };
            this.Controls.Add(descriptionBox);

            var sessionsHeader = new Label
            {
                Text = "Сеансы:",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(155, 0, 255),
                Location = new Point(360, 460),
                Size = new Size(200, 25)
            };
            this.Controls.Add(sessionsHeader);

            sessionsList = new ListBox
            {
                Font = new Font("Segoe UI", 10F),
                BackColor = Color.FromArgb(42, 42, 42),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(360, 490),
                Size = new Size(500, 150)
            };
            this.Controls.Add(sessionsList);

            buyBtn = new PillButton
            {
                Text = "Купить билет",
                Location = new Point(880, 490),
                Size = new Size(260, 48),
                Font = new Font("Segoe UI", 11F)
            };
            buyBtn.Click += (s, e) =>
            {
                if (UserSession.IsGuest || UserSession.UserId <= 0)
                {
                    MessageBox.Show(this, "Для покупки билета войдите в аккаунт.", "Покупка билета",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var buyForm = new BuyTicketForm(_movieId);
                buyForm.Show();
                this.Hide();
            };
            this.Controls.Add(buyBtn);

            backBtn = new PillButton
            {
                Text = "Назад в каталог",
                Location = new Point(880, 560),
                Size = new Size(260, 48),
                Font = new Font("Segoe UI", 11F)
            };
            backBtn.Click += (s, e) =>
            {
                var catalog = new CatalogForm();
                catalog.Show();
                this.Close();
            };
            this.Controls.Add(backBtn);
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (_initialPoster != null)
                posterBox.Image = _initialPoster;

            try
            {
                var movie = await MovieRepository.GetMovieDetailsAsync(_movieId);
                if (movie == null)
                {
                    MessageBox.Show(this, "Фильм не найден в БД.", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                this.Text = $"Папина кассета — {movie.Title}";
                titleLabel.Text = movie.Title;

                var yearPart = movie.ReleaseYear.HasValue ? $"{movie.ReleaseYear} г.  |  " : "";
                infoLabel.Text = $"{yearPart}{movie.DurationMin} мин  |  {movie.AgeRating}  |  ★ {movie.AvgRating:0.0}";

                genresLabel.Text = "Жанры: " + (string.IsNullOrWhiteSpace(movie.Genres) ? "—" : movie.Genres);
                directorLabel.Text = "Режиссёр: " + (movie.Director ?? "—");
                castLabel.Text = "В ролях: " + (movie.CastList ?? "—");
                descriptionBox.Text = movie.Description ?? "Описание отсутствует.";

                sessionsList.Items.Clear();
                if (movie.Sessions.Count == 0)
                {
                    sessionsList.Items.Add("Сеансов пока нет.");
                }
                else
                {
                    foreach (var s in movie.Sessions)
                    {
                        sessionsList.Items.Add(
                            $"{s.SessionDate:dd.MM.yyyy} {s.StartTime:hh\\:mm} — {s.HallName} — {s.BasePrice:0}₽ / VIP {s.VipPrice:0}₽");
                    }
                }

                if (posterBox.Image == null)
                {
                    var local = PosterService.TryLoadLocalPoster(movie.Id);
                    if (local != null) posterBox.Image = local;
                }

                _ = LoadRemotePosterAsync(movie);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка загрузки информации о фильме:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadRemotePosterAsync(MovieDetailsDto movie)
        {
            var urlImg = await PosterService.LoadFromUrlAsync(movie.PosterUrl);
            if (this.IsDisposed || posterBox.IsDisposed || urlImg == null) return;
            posterBox.Image = urlImg;
        }
    }
}