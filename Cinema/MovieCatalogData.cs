using System.Collections.Generic;

namespace CinemaApp.UI
{
    public class MovieShortInfo
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string PosterFileName { get; set; }
        public string Genre { get; set; }
        public int Year { get; set; }
        public string Description { get; set; }
    }

    public static class MovieCatalogData
    {
        /// <summary>
        /// Список фильмов для каталога (пока 5 штук).
        /// Позже можно заменить на загрузку из БД (dbo.Movies).
        /// </summary>
        public static List<MovieShortInfo> GetMovies()
        {
            return new List<MovieShortInfo>
            {
                new MovieShortInfo
                {
                    Id = 1,
                    Title = "Последний аккорд",
                    PosterFileName = "poster1.png",
                    Genre = "Музыка, Комедия",
                    Year = 2024,
                    Description = "История о музыкальном коллективе."
                },
                new MovieShortInfo
                {
                    Id = 2,
                    Title = "Guardians of the Clouds",
                    PosterFileName = "poster2.png",
                    Genre = "Драма",
                    Year = 2023,
                    Description = "Драматическая история по роману Анджело Каннаваччуоло."
                },
                new MovieShortInfo
                {
                    Id = 3,
                    Title = "Пингвины из Мадагаскара",
                    PosterFileName = "poster3.png",
                    Genre = "Мультфильм, Комедия",
                    Year = 2024,
                    Description = "Лучшие агенты отправляются на каникулы."
                },
                new MovieShortInfo
                {
                    Id = 4,
                    Title = "Тайна старого театра",
                    PosterFileName = "poster4.png",
                    Genre = "Детектив",
                    Year = 2025,
                    Description = "Дело №2: расследование в старом театре."
                },
                new MovieShortInfo
                {
                    Id = 5,
                    Title = "Дюна: Пророчество",
                    PosterFileName = "poster5.png",
                    Genre = "Фантастика, Драма",
                    Year = 2024,
                    Description = "Становление сестринства Бене Гессерит."
                }
            };
        }
    }
}