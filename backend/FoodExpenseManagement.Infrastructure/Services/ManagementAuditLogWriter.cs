#nullable enable

using System.Globalization;
using System.Text.Json;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;

namespace FoodExpenseManagement.Infrastructure.Services;

internal static class ManagementAuditLogWriter
{
    public static void Add(
        ApplicationDbContext dbContext,
        int? actorUserId,
        string entityName,
        int entityId,
        string action,
        object? oldValues,
        object? newValues)
    {
        Add(
            dbContext,
            actorUserId,
            entityName,
            (long)entityId,
            action,
            oldValues,
            newValues);
    }

    public static void Add(
        ApplicationDbContext dbContext,
        int? actorUserId,
        string entityName,
        long entityId,
        string action,
        object? oldValues,
        object? newValues)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            EntityName = entityName,
            EntityId = entityId.ToString(CultureInfo.InvariantCulture),
            Action = action,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues)
        });
    }
}
