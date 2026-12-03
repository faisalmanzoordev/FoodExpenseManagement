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
}
