using Microsoft.AspNetCore.Mvc;
using Cinema;
using Cinema.Shared;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/halls")]
    public class HallsController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<HallEditItem>>> GetAll([FromQuery] string search = null)
            => Ok(await HallEditRepository.GetHallsAsync(search));

        [HttpGet("types")]
        public async Task<ActionResult<List<HallTypeItem>>> GetTypes()
            => Ok(await HallEditRepository.GetHallTypesAsync());

        [HttpPost]
        public async Task<IActionResult> Add([FromBody] HallSaveRequest req)
        {
            await HallEditRepository.AddHallAsync(req.Name, req.HallTypeId, req.Capacity,
                req.RowsCount, req.SeatsPerRow, req.VipRows);
            return Ok();
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] HallSaveRequest req)
        {
            await HallEditRepository.UpdateHallAsync(id, req.Name, req.HallTypeId, req.Capacity,
                req.RowsCount, req.SeatsPerRow, req.VipRows);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await HallEditRepository.DeleteHallAsync(id);
            return NoContent();
        }
    }

    public class HallSaveRequest
    {
        public string Name { get; set; }
        public int HallTypeId { get; set; }
        public int Capacity { get; set; }
        public int RowsCount { get; set; }
        public int SeatsPerRow { get; set; }
        public int VipRows { get; set; }
    }
}