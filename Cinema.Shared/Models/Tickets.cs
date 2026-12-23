namespace Cinema.Shared
{
    public class TicketEditItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string Login { get; set; } = "";
        public string FullName { get; set; } = "";
        public int RowNumber { get; set; }
        public int SeatNumber { get; set; }
        public string SeatType { get; set; } = "Стандарт";
        public decimal Price { get; set; }

        public string DisplayLogin => !string.IsNullOrWhiteSpace(Login) ? Login : $"Заказ #{OrderId}";
        public string DisplayInfo => $"Ряд {RowNumber}, Место {SeatNumber} ({SeatType}) — {Price:0.00}₽";
    }
}