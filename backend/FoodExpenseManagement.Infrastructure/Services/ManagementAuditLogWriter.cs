using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace FoodExpenseManagement.Infrastructure.Services
{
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
}
