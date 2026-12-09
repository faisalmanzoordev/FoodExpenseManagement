using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Application.DTOs.Authentication
{
    public sealed class LoginRequest
    {
        public string? Email { get; init; }
        public string? Password { get; init; }
    }
    public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    UserProfileDto User);

    public sealed record UserProfileDto(
   int Id,
   string UserName,
   string? Email,
   int? MemberId,
   IReadOnlyList<string> Roles);
}
