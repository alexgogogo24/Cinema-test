using Cinema.Cinema;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Cinema
{
    public static class DbInitializer
    {
        private static bool _seeded;

        /// <summary>
        /// Автоматически заполняет справочники Roles и BonusLevels, если в них нет записей.
        /// Безопасно вызывать много раз.
        /// </summary>
        public static async Task EnsureSeededAsync(bool force = false)
        {
            if (_seeded && !force) return;

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            await SeedRolesAsync(connection);
            await SeedBonusLevelsAsync(connection);

            _seeded = true;
        }

        private static async Task SeedRolesAsync(SqlConnection conn)
        {
            var tableExists = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM sys.tables WHERE name = 'Roles'") > 0;
            if (!tableExists) return;

            var existingIds = (await conn.QueryAsync<int>("SELECT id FROM dbo.Roles")).ToHashSet();

            var roles = new (int Id, string Name)[]
            {
                (1, "клиент"),
                (2, "администратор"),
                (3, "кассир")
            };

            var isIdentity = await IsIdentityColumnAsync(conn, "Roles", "id");
            var textColumn = await FindTextColumnAsync(conn, "Roles", preferred: new[] { "name", "role_name", "title" });

            foreach (var role in roles)
            {
                if (existingIds.Contains(role.Id)) continue;

                if (isIdentity)
                    await conn.ExecuteAsync("SET IDENTITY_INSERT dbo.Roles ON");

                try
                {
                    if (textColumn != null)
                    {
                        await conn.ExecuteAsync(
                            $"INSERT INTO dbo.Roles (id, [{textColumn}]) VALUES (@Id, @Name)",
                            new { role.Id, role.Name });
                    }
                    else
                    {
                        await conn.ExecuteAsync(
                            "INSERT INTO dbo.Roles (id) VALUES (@Id)",
                            new { role.Id });
                    }
                }
                finally
                {
                    if (isIdentity)
                        await conn.ExecuteAsync("SET IDENTITY_INSERT dbo.Roles OFF");
                }
            }
        }

        private static async Task SeedBonusLevelsAsync(SqlConnection conn)
        {
            var tableExists = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM sys.tables WHERE name = 'BonusLevels'") > 0;
            if (!tableExists) return;

            var existingIds = (await conn.QueryAsync<int>("SELECT id FROM dbo.BonusLevels")).ToHashSet();

            var levels = new (int Id, string Name)[]
            {
                (1, "Базовый"),
                (2, "Серебряный"),
                (3, "Золотой")
            };

            var isIdentity = await IsIdentityColumnAsync(conn, "BonusLevels", "id");
            var columns = (await conn.QueryAsync<ColumnInfo>(@"
                SELECT COLUMN_NAME AS Name, DATA_TYPE AS DataType, 
                       IS_NULLABLE AS IsNullable, COLUMN_DEFAULT AS DefaultValue
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = 'BonusLevels' AND TABLE_SCHEMA = 'dbo'")).ToList();

            var textColumns = columns
                .Where(c => c.IsNullable == "NO" && IsTextType(c.DataType))
                .ToList();

            var nameColumn = columns.FirstOrDefault(c =>
                IsTextType(c.DataType) &&
                (c.Name.Equals("name", StringComparison.OrdinalIgnoreCase) ||
                 c.Name.Equals("level_name", StringComparison.OrdinalIgnoreCase) ||
                 c.Name.Equals("bonus_level_name", StringComparison.OrdinalIgnoreCase) ||
                 c.Name.Equals("title", StringComparison.OrdinalIgnoreCase)))?.Name
                ?? textColumns.FirstOrDefault()?.Name;

            var otherRequiredCols = columns
                .Where(c => !c.Name.Equals("id", StringComparison.OrdinalIgnoreCase)
                         && c.IsNullable == "NO"
                         && string.IsNullOrEmpty(c.DefaultValue)
                         && (nameColumn == null || !c.Name.Equals(nameColumn, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            foreach (var level in levels)
            {
                if (existingIds.Contains(level.Id)) continue;

                if (isIdentity)
                    await conn.ExecuteAsync("SET IDENTITY_INSERT dbo.BonusLevels ON");

                try
                {
                    var colNames = new List<string> { "id" };
                    var paramNames = new List<string> { "@Id" };
                    var dynamicParams = new DynamicParameters();
                    dynamicParams.Add("Id", level.Id);

                    if (nameColumn != null)
                    {
                        colNames.Add($"[{nameColumn}]");
                        paramNames.Add("@Name");
                        dynamicParams.Add("Name", level.Name);
                    }

                    int idx = 0;
                    foreach (var col in otherRequiredCols)
                    {
                        var p = $"@p{idx++}";
                        colNames.Add($"[{col.Name}]");
                        paramNames.Add(p);

                        if (IsNumericType(col.DataType))
                            dynamicParams.Add(p, 0);
                        else if (col.DataType == "bit")
                            dynamicParams.Add(p, false);
                        else if (col.DataType == "datetime" || col.DataType == "datetime2" || col.DataType == "date")
                            dynamicParams.Add(p, DateTime.Now);
                        else
                            dynamicParams.Add(p, level.Name);
                    }

                    var sql = $"INSERT INTO dbo.BonusLevels ({string.Join(", ", colNames)}) VALUES ({string.Join(", ", paramNames)})";
                    await conn.ExecuteAsync(sql, dynamicParams);
                }
                finally
                {
                    if (isIdentity)
                        await conn.ExecuteAsync("SET IDENTITY_INSERT dbo.BonusLevels OFF");
                }
            }
        }

        private static async Task<bool> IsIdentityColumnAsync(SqlConnection conn, string table, string column)
        {
            var result = await conn.ExecuteScalarAsync<int?>($@"
                SELECT CAST(COLUMNPROPERTY(OBJECT_ID('dbo.{table}'), '{column}', 'IsIdentity') AS INT)");
            return result == 1;
        }

        private static async Task<string> FindTextColumnAsync(SqlConnection conn, string table, string[] preferred)
        {
            var cols = await conn.QueryAsync<ColumnInfo>(@"
                SELECT COLUMN_NAME AS Name, DATA_TYPE AS DataType, 
                       IS_NULLABLE AS IsNullable, COLUMN_DEFAULT AS DefaultValue
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = @Table AND TABLE_SCHEMA = 'dbo'",
                new { Table = table });

            var list = cols.ToList();
            foreach (var pref in preferred)
            {
                var match = list.FirstOrDefault(c => c.Name.Equals(pref, StringComparison.OrdinalIgnoreCase));
                if (match != null) return match.Name;
            }
            return list.FirstOrDefault(c => IsTextType(c.DataType) && !c.Name.Equals("id", StringComparison.OrdinalIgnoreCase))?.Name;
        }

        private static bool IsTextType(string dataType) =>
            dataType == "nvarchar" || dataType == "varchar" || dataType == "nchar" || dataType == "char";

        private static bool IsNumericType(string dataType) =>
            dataType == "int" || dataType == "bigint" || dataType == "smallint" ||
            dataType == "decimal" || dataType == "numeric" || dataType == "float" || dataType == "money";

        private class ColumnInfo
        {
            public string Name { get; set; }
            public string DataType { get; set; }
            public string IsNullable { get; set; }
            public string DefaultValue { get; set; }
        }
    }
}