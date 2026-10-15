using ExpressHotel.Application.Contracts.ServiceContracts.Security;
using ExpressHotel.Application.Models.Authentication;
using ExpressHotel.Application.Models.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace ExpressHotel.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthenticationService _authService;

        public AuthController(IAuthenticationService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] DtoLoginRequest request)
        {
            if (request == null)
                return BadRequest("Request is required");

            var tokens = await _authService.LoginAsync(request);
            return Ok(tokens);
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] DtoRegistrationRequest request, [FromQuery] string? role = "guest", [FromQuery] Guid? hotelId = null)
        {
            if (request == null)
                return BadRequest("Request is required");

            if (string.Equals(role, "manager", StringComparison.OrdinalIgnoreCase))
            {
                if (!hotelId.HasValue)
                    return BadRequest("hotelId is required for manager registration");
                var userId = await _authService.RegisterManagerAsync(request, null, hotelId.Value);
                return Ok(new { userId });
            }

            var guestId = await _authService.RegisterGuestAsync(request);
            return Ok(new { guestId });
        }
    }
}
