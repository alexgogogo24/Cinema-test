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
    public class HallEditItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int HallTypeId { get; set; }
        public string HallTypeName { get; set; }
        public int Capacity { get; set; }
        public int RowsCount { get; set; }
        public int SeatsPerRow { get; set; }
        public int VipRows { get; set; }

        public string DisplayTitle =>
            $"{Name} ({HallTypeName}) — {Capacity} мест, {RowsCount}×{SeatsPerRow}, VIP: {VipRows}";
    }

    public class HallTypeItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public override string ToString() => Name;
    }

    public static class HallEditRepository
    {
        public static async Task<List<HallEditItem>> GetHallsAsync(string search = null)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT 
                    h.id AS Id,
                    h.name AS Name,
                    ISNULL(h.hall_type_id, 0) AS HallTypeId,
                    ISNULL(ht.name, N'Не указан') AS HallTypeName,
                    ISNULL(h.capacity, 0) AS Capacity,
                    ISNULL(h.rows_count, 0) AS RowsCount,
                    ISNULL(h.seats_per_row, 0) AS SeatsPerRow,
                    ISNULL(h.vip_rows, 0) AS VipRows
                FROM dbo.Halls h
                LEFT JOIN dbo.HallTypes ht ON ht.id = h.hall_type_id
                ORDER BY h.id";

            var list = (await connection.QueryAsync<HallEditItem>(sql)).ToList();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                list = list.Where(h =>
                    (h.Name ?? "").IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (h.HallTypeName ?? "").IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }

            return list;
        }

        public static async Task<List<HallTypeItem>> GetHallTypesAsync()
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = "SELECT id AS Id, name AS Name FROM dbo.HallTypes ORDER BY id";
            return (await connection.QueryAsync<HallTypeItem>(sql)).ToList();
        }

        public static async Task<int> AddHallAsync(string name, int hallTypeId, int capacity,
            int rowsCount, int seatsPerRow, int vipRows)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            return await connection.QueryFirstAsync<int>(@"
                INSERT INTO dbo.Halls (name, hall_type_id, capacity, rows_count, seats_per_row, vip_rows)
                VALUES (@Name, @HallTypeId, @Capacity, @RowsCount, @SeatsPerRow, @VipRows);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new
                {
                    Name = name.Trim(),
                    HallTypeId = hallTypeId,
                    Capacity = capacity,
                    RowsCount = rowsCount,
                    SeatsPerRow = seatsPerRow,
                    VipRows = vipRows
                });
        }

        public static async Task UpdateHallAsync(int hallId, string name, int hallTypeId, int capacity,
            int rowsCount, int seatsPerRow, int vipRows)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            await connection.ExecuteAsync(@"
                UPDATE dbo.Halls
                SET name = @Name,
                    hall_type_id = @HallTypeId,
                    capacity = @Capacity,
                    rows_count = @RowsCount,
                    seats_per_row = @SeatsPerRow,
                    vip_rows = @VipRows
                WHERE id = @Id",
                new
                {
                    Id = hallId,
                    Name = name.Trim(),
                    HallTypeId = hallTypeId,
                    Capacity = capacity,
                    RowsCount = rowsCount,
                    SeatsPerRow = seatsPerRow,
                    VipRows = vipRows
                });
        }

        public static async Task DeleteHallAsync(int hallId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            using var transaction = await connection.BeginTransactionAsync();
            try
            {
                // Удаляем билеты у сеансов этого зала
                await connection.ExecuteAsync(@"
                    DELETE FROM dbo.Tickets
                    WHERE order_id IN (
                        SELECT o.id FROM dbo.Orders o
                        JOIN dbo.Sessions s ON s.id = o.session_id
                        WHERE s.hall_id = @HallId
                    )",
                    new { HallId = hallId }, transaction);

                // Удаляем заказы, привязанные к сеансам этого зала
                await connection.ExecuteAsync(@"
                    DELETE FROM dbo.Orders
                    WHERE session_id IN (SELECT id FROM dbo.Sessions WHERE hall_id = @HallId)",
                    new { HallId = hallId }, transaction);

                // Удаляем отзывы, ссылающиеся на эти заказы (если есть)
                await connection.ExecuteAsync(@"
                    DELETE FROM dbo.Reviews
                    WHERE order_id IS NULL AND movie_id IN (
                        SELECT movie_id FROM dbo.Sessions WHERE hall_id = @HallId
                    )",
                    new { HallId = hallId }, transaction);

                // Удаляем сеансы
                await connection.ExecuteAsync(
                    "DELETE FROM dbo.Sessions WHERE hall_id = @HallId",
                    new { HallId = hallId }, transaction);

                // Удаляем сам зал
                await connection.ExecuteAsync(
                    "DELETE FROM dbo.Halls WHERE id = @HallId",
                    new { HallId = hallId }, transaction);

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}