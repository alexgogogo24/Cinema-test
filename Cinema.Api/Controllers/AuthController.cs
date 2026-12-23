using Microsoft.AspNetCore.Mvc;
using Cinema;
using Cinema.Shared;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        [HttpPost("login")]
        public async Task<ActionResult<UserDto>> Login([FromBody] LoginRequest req)
        {
            var (ok, error, user) = await AuthService.LoginAsync(req.Login, req.Password);
            if (!ok) return Unauthorized(new { error });
            return Ok(user);
        }
    }

    public class LoginRequest
    {
        public string Login { get; set; }
        public string Password { get; set; }
    }
}