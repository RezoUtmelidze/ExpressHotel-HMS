using AutoMapper;
using ExpressHotel.Application.Models.Identity;
using ExpressHotel.Infrastructure.Identity;

namespace ExpressHotel.Infrastructure.Mappers
{
    public class AutoMapperConfig : Profile
    {
        public AutoMapperConfig()
        {
            CreateMap<DtoRegistrationRequest, ApplicationUser>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => string.IsNullOrWhiteSpace(src.Email) ? src.PhoneNumber : src.Email))
                .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src => src.PhoneNumber));
        }
    }
}
