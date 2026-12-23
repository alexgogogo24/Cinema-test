using System;
using System.Collections.Generic;

namespace Cinema.Shared
{
    public class SessionForBuyDto
    {
        public int Id { get; set; }
        public string MovieTitle { get; set; } = "";
        public string HallName { get; set; } = "";
        public DateTime SessionDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public decimal BasePrice { get; set; }
        public decimal VipPrice { get; set; }
        public int RowsCount { get; set; }
        public int SeatsPerRow { get; set; }
        public int VipRows { get; set; }
        public int Capacity { get; set; }
    }

    public class OccupiedSeatDto
    {
        public int RowNumber { get; set; }
        public int SeatNumber { get; set; }
    }

    public class PaymentMethodDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    public class CreateOrderSeatDto
    {
        public int RowNumber { get; set; }
        public int SeatNumber { get; set; }
        public string SeatType { get; set; } = "Стандарт";
        public decimal Price { get; set; }
    }

    public class CreateOrderRequest
    {
        public int UserId { get; set; }
        public int SessionId { get; set; }
        public string? BuyerEmail { get; set; }                 // <-- теперь необязательное
        public string PaymentMethodName { get; set; } = "";
        public string StatusName { get; set; } = "Оплачен";
        public List<CreateOrderSeatDto> Seats { get; set; } = new List<CreateOrderSeatDto>();
    }

    public class CreateOrderResponse
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = "";
        public int TicketCount { get; set; }
        public decimal TotalAmount { get; set; }
        public string Message { get; set; } = "";
    }

    namespace Cinema.Shared
    {
        public class SessionEditItem
        {
            public int Id { get; set; }
            public int MovieId { get; set; }
            public string MovieTitle { get; set; } = "";
            public int HallId { get; set; }
            public string HallName { get; set; } = "";
            public DateTime SessionDate { get; set; }
            public TimeSpan StartTime { get; set; }
            public decimal BasePrice { get; set; }
            public decimal VipPrice { get; set; }

            public string DisplayTitle =>
                $"{SessionDate:dd.MM.yyyy} {StartTime:hh\\:mm} — {HallName} — {BasePrice:0}₽ / VIP {VipPrice:0}₽";
        }

        public class SessionSaveRequest
        {
            public int MovieId { get; set; }
            public int HallId { get; set; }
            public DateTime SessionDate { get; set; }
            public TimeSpan StartTime { get; set; }
            public decimal BasePrice { get; set; }
            public decimal VipPrice { get; set; }
        }
    }
}