using AutoMapper;
using ExpressHotel.Application.Contracts.RepositoryContracts;
using ExpressHotel.Application.Contracts.ServiceContracts;
using ExpressHotel.Application.Contracts.ServiceContracts.Email;
using ExpressHotel.Application.Contracts.ServiceContracts.Security;
using ExpressHotel.Application.Exceptions;
using ExpressHotel.Application.Models.Authentication;
using ExpressHotel.Application.Models.Identity;
using ExpressHotel.Domain.Entities;
using ExpressHotel.Infrastructure.Identity;
using ExpressHotel.Infrastructure.Persistance.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExpressHotel.Infrastructure.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IJwtTokenGenerator _tokenGenerator;
        private readonly IEmailService _emailService;
        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;
        private readonly IManagerService _managerService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly string _adminRole = "admin";
        private readonly string _managerRole = "manager";
        private readonly string _guestRole = "guest";
        private readonly string _emailConfirmationTitle = "Email Confirmation";

        public AuthenticationService(
            ApplicationDbContext context,
            IJwtTokenGenerator tokenGenerator,
            IEmailService emailService,
            IMapper mapper,
            IConfiguration configuration,
            IManagerService managerService,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _tokenGenerator = tokenGenerator;
            _emailService = emailService;
            _mapper = mapper;
            _configuration = configuration;
            _managerService = managerService;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<DtoLoginResponse> LoginAsync(DtoLoginRequest request)
        {
            var user = await _userManager.FindByNameAsync(request.Alias);

            if (user == null)
                throw new BadRequestException("No user found with matching credentials");

            bool verifiedCredentials = await _userManager.CheckPasswordAsync(user, request.Password);

            if (!verifiedCredentials)
                throw new BadRequestException("Username or password is incorrect");
            var roles = await _userManager.GetRolesAsync(user);
            
            return await BuildTokenPairAsync(user, roles);
        }

        public Task<string> RegisterGuestAsync(DtoRegistrationRequest request) =>
            RegisterUserAsync(request, _guestRole);

        public Task<string> RegisterManagerAsync(DtoRegistrationRequest request, string emailConfirmationUrl, Guid hotelId) =>
            RegisterUserAsync(request, _managerRole, emailConfirmationUrl, hotelId);

        #region Helpers
        private static string Normalize(string s) => s.ToLower().Trim();

        private async Task<DtoLoginResponse> BuildTokenPairAsync(ApplicationUser user, IList<string> roles)
        {
            var accessToken = _tokenGenerator.GenerateToken(user.Id, user.Email, roles);

            var refreshToken = new RefreshToken()
            {
                Token = _tokenGenerator.GenerateRefreshToken(),
                UserId = user.Id,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(int.Parse(_configuration["Jwt:RefreshTokenExpiryDays"]))
            };

            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync();

            return new DtoLoginResponse()
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken.Token
            };
        }

        private static string BuildEmailConfirmationUrl(string confirmationUrl, string userId, string token) => 
            $"{confirmationUrl}" +
            $"?userId={Uri.EscapeDataString(userId)}" +
            $"&token={Uri.EscapeDataString(token)}";

        private static string EmailConfirmationBody(string confirmationUrl) => $@"
            <h1>Email Confirmation</h1>
            <p>Your account has been created</p>
            <p>
                <a href=""{confirmationUrl}"">
                        Confirm Email
                </a>
            </p>
            ";

        private async Task<string> RegisterUserAsync(
            DtoRegistrationRequest registrationRequest,
            string role,
            string confirmationUrl = null,
            Guid? hotelId = null)
        {
            var user = _mapper.Map<ApplicationUser>(registrationRequest);
            user.EmailConfirmed = false;
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTime.UtcNow.AddDays(-1);

            var result = await _userManager.CreateAsync(user, registrationRequest.Password);

            if (!result.Succeeded)
                throw new BadRequestException(result.Errors.First().Description);

            if (!await _roleManager.RoleExistsAsync(role))
                await _roleManager.CreateAsync(new IdentityRole(role));

            await _userManager.AddToRoleAsync(user, role);

            if (role == _managerRole && hotelId is not null)
            {
                await _managerService.AssignToHotelAsync(user.Id, hotelId.Value);
            }

            if (role != _guestRole)
            {
                var confirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var emailConfirmationUrl = BuildEmailConfirmationUrl(confirmationUrl, user.Id, confirmationToken);

                var emailResponse = await _emailService.SendEmailAsync(
                    new Application.Models.Email.SendEmailRequest(user.Email,
                    _emailConfirmationTitle,
                    EmailConfirmationBody(emailConfirmationUrl)));

                if (!emailResponse.success)
                    throw new InternalServerException(emailResponse.error.Message);
            }

            return user.Id;
        }
        #endregion
    }
}
