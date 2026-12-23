using Cinema.Cinema;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Cinema
{
    public class TicketEditItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public int RowNumber { get; set; }
        public int SeatNumber { get; set; }
        public string SeatType { get; set; }
        public decimal Price { get; set; }

        public string DisplayLogin => !string.IsNullOrWhiteSpace(Login) ? Login : $"Заказ #{OrderId}";
        public string DisplayInfo => $"Ряд {RowNumber}, Место {SeatNumber} ({SeatType}) — {Price:0.00}₽";
    }

    public static class TicketEditRepository
    {
        public static async Task<List<TicketEditItem>> GetTicketsAsync(string search = null)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            var list = await QueryTicketsSafeAsync(connection);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                list = list.Where(t =>
                    (t.Login ?? "").IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.OrderId.ToString().Contains(s) ||
                    t.SeatType.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.RowNumber.ToString() == s ||
                    t.SeatNumber.ToString() == s).ToList();
            }

            return list;
        }

        public static async Task DeleteTicketAsync(int ticketId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            await connection.ExecuteAsync("DELETE FROM dbo.Tickets WHERE id = @Id", new { Id = ticketId });
        }

        public static async Task UpdateTicketAsync(int ticketId, int rowNumber, int seatNumber, string seatType, decimal price)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            await connection.ExecuteAsync(@"
                UPDATE dbo.Tickets
                SET row_number = @RowNumber,
                    seat_number = @SeatNumber,
                    seat_type = @SeatType,
                    price = @Price
                WHERE id = @Id",
                new { Id = ticketId, RowNumber = rowNumber, SeatNumber = seatNumber, SeatType = seatType, Price = price });
        }

        public static async Task AddTicketAsync(int orderId, int rowNumber, int seatNumber, string seatType, decimal price)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            await connection.ExecuteAsync(@"
                INSERT INTO dbo.Tickets (order_id, row_number, seat_number, seat_type, price)
                VALUES (@OrderId, @RowNumber, @SeatNumber, @SeatType, @Price)",
                new { OrderId = orderId, RowNumber = rowNumber, SeatNumber = seatNumber, SeatType = seatType ?? "Стандарт", Price = price });
        }

        private static async Task<List<TicketEditItem>> QueryTicketsSafeAsync(SqlConnection connection)
        {
            const string joinedSql = @"
                SELECT 
                    t.id AS Id,
                    t.order_id AS OrderId,
                    ISNULL(u.login, N'') AS Login,
                    ISNULL(u.full_name, N'') AS FullName,
                    ISNULL(t.row_number, 0) AS RowNumber,
                    ISNULL(t.seat_number, 0) AS SeatNumber,
                    ISNULL(t.seat_type, N'Стандарт') AS SeatType,
                    ISNULL(t.price, 0) AS Price
                FROM dbo.Tickets t
                LEFT JOIN dbo.Orders o ON o.id = t.order_id
                LEFT JOIN dbo.Users u ON u.id = o.user_id
                ORDER BY t.id DESC";

            try
            {
                return (await connection.QueryAsync<TicketEditItem>(joinedSql)).ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[TicketEditRepository] joinedSql: " + ex.Message);
            }

            const string simpleSql = @"
                SELECT 
                    id AS Id,
                    order_id AS OrderId,
                    N'' AS Login,
                    N'' AS FullName,
                    ISNULL(row_number, 0) AS RowNumber,
                    ISNULL(seat_number, 0) AS SeatNumber,
                    ISNULL(seat_type, N'Стандарт') AS SeatType,
                    ISNULL(price, 0) AS Price
                FROM dbo.Tickets
                ORDER BY id DESC";

            return (await connection.QueryAsync<TicketEditItem>(simpleSql)).ToList();
        }
    }
}