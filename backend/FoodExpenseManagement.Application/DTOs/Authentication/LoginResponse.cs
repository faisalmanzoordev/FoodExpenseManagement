using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Application.DTOs.Authentication
{
    public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    UserProfileDto User);
}
