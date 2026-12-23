using Microsoft.AspNetCore.Mvc;
using Cinema;
using Cinema.Shared;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/employees")]
    public class EmployeesController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<EmployeeItem>>> GetAll([FromQuery] string search = null)
            => Ok(await EmployeeRepository.GetEmployeesAsync(search));

        [HttpPut("{id:int}/role")]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateRoleRequest req)
        {
            await EmployeeRepository.UpdateRoleAsync(id, req.Status);
            return NoContent();
        }
    }

    public class UpdateRoleRequest
    {
        public string Status { get; set; }
    }
}