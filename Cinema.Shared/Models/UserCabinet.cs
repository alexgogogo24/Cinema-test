using System;

namespace Cinema.Shared
{
    public class UserTicketDto
    {
        public int TicketId { get; set; }
        public string OrderNumber { get; set; }
        public string MovieTitle { get; set; }
        public string HallName { get; set; }
        public DateTime SessionDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public int RowNumber { get; set; }
        public int SeatNumber { get; set; }
        public string SeatType { get; set; }
        public decimal Price { get; set; }
        public string StatusName { get; set; }
        public DateTime PurchaseDatetime { get; set; }
    }

    public class ReviewDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserLogin { get; set; }
        public int MovieId { get; set; }
        public string MovieTitle { get; set; }
        public int? OrderId { get; set; }
        public int Rating { get; set; }
        public string ReviewText { get; set; }
        public DateTime ReviewDatetime { get; set; }
    }

    public class CreateReviewRequest
    {
        public int UserId { get; set; }
        public int MovieId { get; set; }
        public int? OrderId { get; set; }
        public int Rating { get; set; }
        public string ReviewText { get; set; }
    }

    public class UserProfileDto
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public string BonusCard { get; set; }
        public int BonusLevelId { get; set; }
        public string BonusLevelName { get; set; }
        public DateTime? RegistrationDate { get; set; }
    }
}