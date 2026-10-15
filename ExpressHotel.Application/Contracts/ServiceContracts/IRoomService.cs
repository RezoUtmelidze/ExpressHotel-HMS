using ExpressHotel.Application.Abstractions;
using ExpressHotel.Application.Models.Room;
using ExpressHotel.Application.Models.Wrappings;
using ExpressHotel.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExpressHotel.Application.Contracts.ServiceContracts
{
    public interface IRoomService : IEntityService<DtoRoomForGetting, DtoRoomForCreating, DtoRoomForUpdating>
    {
        Task<DtoFrontResponse<DtoRoomForGetting>> GetAllRoomsByPriceRangeOrAvaliabilityAsync(
            DtoFrontRequest request, decimal? from = null, decimal? to = null,
            bool avaliable = false
            );
    }
}
