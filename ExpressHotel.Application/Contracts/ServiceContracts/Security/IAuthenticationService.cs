using ExpressHotel.Application.Models.Authentication;
using ExpressHotel.Application.Models.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExpressHotel.Application.Contracts.ServiceContracts.Security
{
    public interface IAuthenticationService
    {
        Task<string> RegisterManagerAsync(DtoRegistrationRequest request, string emailConfirmationUrl, Guid hotelId);
        Task<string> RegisterGuestAsync(DtoRegistrationRequest request);
        Task<DtoLoginResponse> LoginAsync(DtoLoginRequest request);
    }
}
