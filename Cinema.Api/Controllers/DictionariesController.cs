using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Dapper;
using Microsoft.Data.SqlClient;
using Cinema;
using Cinema.Shared;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/dictionaries")]
    public class DictionariesController : ControllerBase
    {
        [HttpGet("payment-methods")]
        public async Task<ActionResult<List<PaymentMethodDto>>> GetPaymentMethods()
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            var list = (await connection.QueryAsync<PaymentMethodDto>(
                "SELECT id AS Id, name AS Name FROM dbo.PaymentMethods ORDER BY id")).ToList();

            return Ok(list);
        }
    }
}