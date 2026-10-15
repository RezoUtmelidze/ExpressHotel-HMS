using ExpressHotel.Application.Contracts.ServiceContracts;
using ExpressHotel.Application.Models.Hotel;
using ExpressHotel.Application.Models.Room;
using ExpressHotel.Application.Models.Reservation;
using ExpressHotel.Application.Models.Wrappings;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ExpressHotel.API.Controllers
{
    [ApiController]
    [Route("api/hotels")]
    public class HotelsController : ControllerBase
    {
        private readonly IHotelService _hotelService;
        private readonly IRoomService _roomService;
        private readonly IReservationService _reservationService;
        private readonly Application.Contracts.ServiceContracts.Security.IAuthenticationService _authService;

        public HotelsController(
            IHotelService hotelService,
            IRoomService roomService,
            IReservationService reservationService,
            Application.Contracts.ServiceContracts.Security.IAuthenticationService authService)
        {
            _hotelService = hotelService;
            _roomService = roomService;
            _reservationService = reservationService;
            _authService = authService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] DtoFrontRequest request)
        {
            var result = await _hotelService.GetAllAsync(request);
            return Ok(result);
        }

        [HttpGet("{hotelId}")]
        public async Task<IActionResult> Get(Guid hotelId)
        {
            var result = await _hotelService.GetAsync(hotelId);
            return Ok(result);
        }

        [HttpPost("{hotelId}/rooms")]
        public async Task<IActionResult> CreateRoom(Guid hotelId, [FromBody] DtoRoomForCreating model)
        {
            if (model == null)
                return BadRequest("Model is required");
            model.HotelId = hotelId;
            var id = await _roomService.CreateAsync(model);
            return CreatedAtAction(nameof(GetRoom), new { hotelId = hotelId, roomId = id }, new { id });
        }

        [HttpGet("{hotelId}/rooms/{roomId}")]
        public async Task<IActionResult> GetRoom(Guid hotelId, Guid roomId)
        {
            var result = await _roomService.GetAsync(roomId);
            return Ok(result);
        }

        [HttpPost("{hotelId}/managers")]
        public async Task<IActionResult> RegisterManager(Guid hotelId, [FromBody] ExpressHotel.Application.Models.Identity.DtoRegistrationRequest request)
        {
            if (request == null)
                return BadRequest("Model is required");

            var userId = await _authService.RegisterManagerAsync(request, null, hotelId);
            return Ok(new { userId });
        }

        [HttpPost("{hotelId}/reservations")]
        public async Task<IActionResult> CreateReservation(Guid hotelId, [FromBody] DtoReservationForCreating model)
        {
            if (model == null)
                return BadRequest("Model is required");

            if (string.IsNullOrWhiteSpace(model.GuestUserId))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(userId))
                    return Unauthorized();
                model.GuestUserId = userId;
            }

            var reservationId = await _reservationService.CreateAsync(model);
            return CreatedAtAction(nameof(Get), new { hotelId = hotelId }, new { reservationId });
        }
    }
}
