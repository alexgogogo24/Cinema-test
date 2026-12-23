using System;
using System.Collections.Generic;

namespace Cinema.Shared
{
    public class MovieCatalogItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string PosterUrl { get; set; }
        public string Genres { get; set; }
        public int DurationMin { get; set; }
        public string AgeRating { get; set; }
        public decimal? AvgRating { get; set; }
        public int? ReleaseYear { get; set; }
    }

    public class MovieDetailsDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int DurationMin { get; set; }
        public string AgeRating { get; set; }
        public string Director { get; set; }
        public string CastList { get; set; }
        public string Description { get; set; }
        public string PosterUrl { get; set; }
        public decimal? AvgRating { get; set; }
        public int? ReleaseYear { get; set; }
        public string Genres { get; set; }
        public List<SessionInfoDto> Sessions { get; set; } = new List<SessionInfoDto>();
    }

    public class SessionInfoDto
    {
        public int Id { get; set; }
        public string HallName { get; set; }
        public DateTime SessionDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public decimal BasePrice { get; set; }
        public decimal VipPrice { get; set; }
    }

    public class FilmEditItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int DurationMin { get; set; }
        public string AgeRating { get; set; }
        public decimal? AvgRating { get; set; }
        public int? ReleaseYear { get; set; }
        public string Genres { get; set; }
    }

    public class MovieEditModel
    {
        public int Id { get; set; }
        public string OriginalTitle { get; set; }
        public string Title { get; set; }
        public string Genres { get; set; }
        public int DurationMin { get; set; }
        public int? ReleaseYear { get; set; }
        public string Description { get; set; }
        public string PosterUrl { get; set; }
        public string AgeRating { get; set; }
        public string Director { get; set; }
        public string CastList { get; set; }
        public decimal? AvgRating { get; set; }
    }

    public class MovieSelectionItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public override string ToString() => Title;
    }
}