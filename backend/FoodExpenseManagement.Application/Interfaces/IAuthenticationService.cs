using FoodExpenseManagement.Application.DTOs.Authentication;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Application.Interfaces
{
    public interface IAuthenticationService
    {
        Task<LoginResponse?> LoginAsync(
            string email,
            string password,
            CancellationToken cancellationToken = default);

        Task<UserProfileDto?> GetProfileAsync(
            int userId,
            CancellationToken cancellationToken = default);
    }
}
