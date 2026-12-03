using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Application.DTOs.Authentication
{
    public sealed record UserProfileDto(
    int Id,
    string UserName,
    string? Email,
    int? MemberId,
    IReadOnlyList<string> Roles);
}
