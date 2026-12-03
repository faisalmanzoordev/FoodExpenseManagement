using FoodExpenseManagement.Application.DTOs.Authentication;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using FoodExpenseManagement.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Services
{
    public sealed class AuthenticationService : IAuthenticationService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly JwtSettings _jwtSettings;

        public AuthenticationService(
            ApplicationDbContext dbContext,
            IPasswordHasher<User> passwordHasher,
            JwtSettings jwtSettings)
        {
            _dbContext = dbContext;
            _passwordHasher = passwordHasher;
            _jwtSettings = jwtSettings;
        }

        public async Task<LoginResponse?> LoginAsync(
            string email,
            string password,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                email.Trim().Length > 150 ||
                string.IsNullOrEmpty(password))
            {
                return null;
            }

            var trimmedEmail = email.Trim();

            var user = await _dbContext.Users
                .Include(x => x.UserRoles)
                    .ThenInclude(x => x.Role)
                .SingleOrDefaultAsync(
                    x => x.Email == trimmedEmail,
                    cancellationToken);

            if (user is null || !user.IsActive || string.IsNullOrEmpty(user.PasswordHash))
            {
                return null;
            }

            PasswordVerificationResult verificationResult;

            try
            {
                verificationResult = _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    password);
            }
            catch (FormatException)
            {
                // Treat an invalid or malformed stored hash as a failed login.
                return null;
            }

            if (verificationResult == PasswordVerificationResult.Failed)
            {
                return null;
            }

            if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            var roles = user.UserRoles
                .Select(userRole => userRole.Role.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(roleName => roleName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var profile = new UserProfileDto(
                user.Id,
                user.UserName,
                user.Email,
                user.MemberId,
                roles);

            var nowUtc = DateTime.UtcNow;
            var expiresAtUtc = nowUtc.AddMinutes(_jwtSettings.AccessTokenMinutes);

            var claims = new System.Collections.Generic.List<Claim>
        {
            new("sub", user.Id.ToString(CultureInfo.InvariantCulture)),
            new("name", user.UserName),
            new("jti", Guid.NewGuid().ToString("N"))
        };

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                claims.Add(new Claim("email", user.Email));
            }

            if (user.MemberId.HasValue)
            {
                claims.Add(new Claim(
                    "member_id",
                    user.MemberId.Value.ToString(CultureInfo.InvariantCulture)));
            }

            foreach (var roleName in roles)
            {
                claims.Add(new Claim("role", roleName));
            }

            var signingKey = new SymmetricSecurityKey(
                _jwtSettings.GetSigningKeyBytes());

            var signingCredentials = new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

            var jwtToken = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                notBefore: nowUtc,
                expires: expiresAtUtc,
                signingCredentials: signingCredentials);

            var accessToken = new JwtSecurityTokenHandler().WriteToken(jwtToken);

            return new LoginResponse(
                accessToken,
                "Bearer",
                new DateTimeOffset(expiresAtUtc),
                profile);
        }

        public async Task<UserProfileDto?> GetProfileAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .AsNoTracking()
                .Include(x => x.UserRoles)
                    .ThenInclude(x => x.Role)
                .SingleOrDefaultAsync(
                    x => x.Id == userId && x.IsActive,
                    cancellationToken);

            if (user is null)
            {
                return null;
            }

            var roles = user.UserRoles
                .Select(userRole => userRole.Role.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(roleName => roleName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return new UserProfileDto(
                user.Id,
                user.UserName,
                user.Email,
                user.MemberId,
                roles);
        }
    }
}
