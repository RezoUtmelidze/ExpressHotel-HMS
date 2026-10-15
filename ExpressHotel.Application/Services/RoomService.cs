using AutoMapper;
using ExpressHotel.Application.Contracts.RepositoryContracts;
using ExpressHotel.Application.Contracts.ServiceContracts;
using ExpressHotel.Application.Exceptions;
using ExpressHotel.Application.Models.Hotel;
using ExpressHotel.Application.Models.Room;
using ExpressHotel.Application.Models.Wrappings;
using ExpressHotel.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace ExpressHotel.Application.Services
{
    public class RoomService : IRoomService
    {
        private readonly IRoomRepository _roomRepository;
        private readonly IHotelRepository _hotelRepository;
        private readonly IMapper _mapper;
        public RoomService(IRoomRepository roomRepository, IHotelRepository hotelRepository, IMapper mapper)
        {
            _roomRepository = roomRepository;
            _hotelRepository = hotelRepository;
            _mapper = mapper;
        }
        public async Task<Guid> CreateAsync(DtoRoomForCreating model)
        {
            if (model == null)
                throw new BadRequestException("Model is required");
            if (model.Name.Length > 100)
                throw new BadRequestException("Room's name exceeds maximum length of 100");
            if (model.Price <= 0)
                throw new BadRequestException("Room's price doesn't match price standards");
            if (!await _hotelRepository.ExistsAsync(h => h.Id == model.HotelId))
                throw new BadRequestException("Room cannot be part of none existant hotel");
            var room = _mapper.Map<Room>(model);
            await _roomRepository.AddAsync(room);
            await _roomRepository.SaveAsync();
            return room.Id;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            if (id == Guid.Empty)
                throw new BadRequestException("Room id is required");
            var room = await _roomRepository.GetAsync(r => r.Id == id, include: r => r.ReservationRooms);
            if (room == null)
                throw new NotFoundException("Room not found");
            if (room.ReservationRooms.Any(rm => rm.Reservation?.CheckOutDate > DateTime.UtcNow))
                throw new BadRequestException("Room has active or future reservation(s)");
            _roomRepository.Remove(room);
            await _roomRepository.SaveAsync();
            return true;
        }

        public async Task<DtoFrontResponse<DtoRoomForGetting>> GetAllAsync(DtoFrontRequest request)
        {
            var rooms = await _roomRepository.GetAllAsync(
                ascending: request.Ascending,
                pageNumber: request.PageNumber,
                pageSize: request.PageSize
                );
            if (!rooms.Items.Any())
                return new DtoFrontResponse<DtoRoomForGetting>()
                {
                    Items = Enumerable.Empty<DtoRoomForGetting>(),
                    TotalCount = 0,
                    PageNumber = request.PageNumber,
                    PageSize = request.PageSize
                };
            var response = _mapper.Map<IEnumerable<DtoRoomForGetting>>(rooms);
            return new DtoFrontResponse<DtoRoomForGetting>
            {
                Items = response,
                TotalCount = rooms.Quantity,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };
        }

        public async Task<DtoFrontResponse<DtoRoomForGetting>> GetAllRoomsByPriceRangeOrAvaliabilityAsync(DtoFrontRequest request, decimal? from = null, decimal? to = null, bool avaliable = false)
        {
            var now = DateTime.UtcNow;
            Expression<Func<Room, bool>> filter = r => (
            from.HasValue || r.Price >= from) &&
            (to.HasValue && r.Price <= to) &&
            (!avaliable || r.ReservationRooms.Any(rm => rm.Reservation.CheckOutDate < DateTime.UtcNow));

            var rooms = await _roomRepository.GetAllAsync(
                filter: filter,
                ascending: request.Ascending,
                pageNumber: request.PageNumber,
                pageSize: request.PageSize,
                includes: r => r.ReservationRooms
                );
            if (!rooms.Items.Any())
                return new DtoFrontResponse<DtoRoomForGetting>()
                {
                    Items = Enumerable.Empty<DtoRoomForGetting>(),
                    TotalCount = 0,
                    PageNumber = request.PageNumber,
                    PageSize = request.PageSize
                };
            var response = _mapper.Map<IEnumerable<DtoRoomForGetting>>(rooms.Items);
            return new DtoFrontResponse<DtoRoomForGetting>
            {
                Items = response,
                TotalCount = rooms.Quantity,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };
        }

        public async Task<DtoRoomForGetting> GetAsync(Guid id)
        {
            var room = await GetHelperAsync(id);
            var dtoRoom = _mapper.Map<DtoRoomForGetting>(room);
            return dtoRoom;
        }

        public async Task UpdateAsync(DtoRoomForUpdating model)
        {
            if (model == null)
                throw new BadRequestException("Model for creating is required");
            var room = await GetHelperAsync(model.Id);
            if (model == null)
                throw new BadRequestException("Model is required");
            if (model.Name is not null && model.Name.Length > 100)
                throw new BadRequestException("Room's name exceeds maximum length of 100");
            if (model.Price <= 0)
                throw new BadRequestException("Room's price doesn't match price standards");
            _mapper.Map(model, room);
            _roomRepository.Update(room);
            await _roomRepository.SaveAsync();
        }

        #region HELPERS
        private async Task<Room> GetHelperAsync(Guid id)
        {
            if (id == Guid.Empty)
                throw new BadRequestException("Room id is required");
            var room = await _roomRepository.GetAsync(h => h.Id == id);
            if (room is null)
                throw new NotFoundException("Room not found");
            return room;
        }
        #endregion
    }
}
