using System;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using FoodExpenseManagement.Infrastructure.Security;
using FoodExpenseManagement.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodExpenseManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        JwtSettings jwtSettings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(jwtSettings);
        jwtSettings.Validate();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddSingleton(jwtSettings);
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IMemberManagementService, MemberManagementService>();
        services.AddScoped<IAccountingPeriodManagementService, AccountingPeriodManagementService>();
        return services;
    }
}
