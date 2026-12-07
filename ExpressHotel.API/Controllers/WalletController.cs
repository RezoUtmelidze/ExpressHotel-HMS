using AutoMapper;
using ExpressHotel.Application.Contracts;
using ExpressHotel.Application.Contracts.ServiceContracts.Security;
using ExpressHotel.Application.Models.Wrappings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ExpressHotel.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WalletController : ControllerBase
    {
        IAuthenticationService _authenticationService;
        IWalletService _walletService;
        ILogger<WalletController> _logger;

        public WalletController(IAuthenticationService authenticationService, IWalletService walletService, ILogger<WalletController> logger)
        {
            _authenticationService = authenticationService;
            _walletService = walletService;
            _logger = logger;
        }

        [HttpPost]
        [Authorize]
        [ProducesResponseType<APIResponse>(StatusCodes.Status204NoContent)]
        [ProducesResponseType<APIResponse>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<APIResponse>(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<APIResponse>> FillBallance(decimal amount)
        {
            _logger.LogInformation("Filling user's account with ${Amount}", amount);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!await _authenticationService.IsEmailConfirmedAsync(userId))
                return Forbid();

            await _walletService.FillUserBallanceAsync(userId, amount);

            return NoContent();
        }
    }
}
