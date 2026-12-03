using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text;
using System.Text.Json;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: false)
    .Build();

var connectionString = configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is missing from this utility's User Secrets.");
}

var options = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer(connectionString)
    .Options;

await using var dbContext = new ApplicationDbContext(options);

if (!await dbContext.Database.CanConnectAsync())
{
    throw new InvalidOperationException("The database is not reachable.");
}

if (await dbContext.Users.AnyAsync())
{
    Console.Error.WriteLine(
        "Bootstrap stopped: the Users table is not empty. This utility is one-time only.");
    return;
}

var adminRole = await dbContext.Roles
    .AsNoTracking()
    .SingleOrDefaultAsync(role => role.Name == "Admin");

if (adminRole is null)
{
    throw new InvalidOperationException(
        "The seeded Admin role was not found. Run the existing role seed script first.");
}

Console.Write("Admin username: ");
var userName = (Console.ReadLine() ?? string.Empty).Trim();

Console.Write("Admin email: ");
var email = (Console.ReadLine() ?? string.Empty).Trim();

if (string.IsNullOrWhiteSpace(userName) || userName.Length > 100)
{
    throw new InvalidOperationException("Username is required and must be at most 100 characters.");
}

if (string.IsNullOrWhiteSpace(email) ||
    email.Length > 150 ||
    !new EmailAddressAttribute().IsValid(email))
{
    throw new InvalidOperationException("Enter a valid email address of at most 150 characters.");
}

var password = ReadSecret("Admin password: ");
var confirmation = ReadSecret("Confirm password: ");

if (password.Length < 12 || password.Length > 1024)
{
    throw new InvalidOperationException(
        "For bootstrap, use a password between 12 and 1024 characters.");
}

if (!string.Equals(password, confirmation, StringComparison.Ordinal))
{
    throw new InvalidOperationException("The password confirmation did not match.");
}

if (await dbContext.Users.AnyAsync(
        user => user.Email == email || user.UserName == userName))
{
    throw new InvalidOperationException(
        "A user with this email address or username already exists.");
}

// Use the same ASP.NET Core PasswordHasher<User> algorithm registered by
// Infrastructure for normal User Management and login verification.
var passwordHasher = new PasswordHasher<User>();
var adminUser = new User
{
    UserName = userName,
    Email = email,
    PasswordHash = string.Empty,
    IsActive = true,
    MemberId = null
};
adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, password);
adminUser.UserRoles.Add(new UserRole
{
    User = adminUser,
    RoleId = adminRole.Id,
    AssignedAt = DateTime.UtcNow
});

await using var transaction = await dbContext.Database.BeginTransactionAsync(
    IsolationLevel.Serializable);

// Re-check while holding a serializable range lock so another bootstrap run
// cannot create a second first-user account concurrently.
if (await dbContext.Users.AnyAsync())
{
    Console.Error.WriteLine(
        "Bootstrap stopped: another user was created while this utility was running.");
    return;
}

dbContext.Users.Add(adminUser);
await dbContext.SaveChangesAsync();

dbContext.AuditLogs.Add(new AuditLog
{
    UserId = null,
    EntityName = nameof(User),
    EntityId = adminUser.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
    Action = "BootstrapCreated",
    NewValues = JsonSerializer.Serialize(new
    {
        adminUser.Id,
        adminUser.UserName,
        adminUser.Email,
        adminUser.MemberId,
        adminUser.IsActive,
        RoleIds = new[] { adminRole.Id },
        RoleNames = new[] { adminRole.Name }
    })
});

await dbContext.SaveChangesAsync();
await transaction.CommitAsync();

Console.WriteLine($"Bootstrap Admin user created successfully. User ID: {adminUser.Id}");
Console.WriteLine("No password, password hash, or connection string was written to the audit log.");

static string ReadSecret(string prompt)
{
    Console.Write(prompt);
    var value = new StringBuilder();

    while (true)
    {
        var key = Console.ReadKey(intercept: true);

        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return value.ToString();
        }

        if (key.Key == ConsoleKey.Backspace)
        {
            if (value.Length > 0)
            {
                value.Length--;
                Console.Write("\b \b");
            }

            continue;
        }

        if (!char.IsControl(key.KeyChar))
        {
            value.Append(key.KeyChar);
            Console.Write('*');
        }
    }
}
