using Microsoft.AspNetCore.Mvc;
using Cinema;
using Cinema.Shared;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/tickets")]
    public class TicketsController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<TicketEditItem>>> GetAll([FromQuery] string search = null)
            => Ok(await TicketEditRepository.GetTicketsAsync(search));

        [HttpPost]
        public async Task<IActionResult> Add([FromBody] TicketSaveRequest req)
        {
            await TicketEditRepository.AddTicketAsync(req.OrderId, req.RowNumber, req.SeatNumber,
                req.SeatType, req.Price);
            return Ok();
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] TicketSaveRequest req)
        {
            await TicketEditRepository.UpdateTicketAsync(id, req.RowNumber, req.SeatNumber,
                req.SeatType, req.Price);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await TicketEditRepository.DeleteTicketAsync(id);
            return NoContent();
        }
    }

    public class TicketSaveRequest
    {
        public int OrderId { get; set; }
        public int RowNumber { get; set; }
        public int SeatNumber { get; set; }
        public string SeatType { get; set; }
        public decimal Price { get; set; }
    }
}