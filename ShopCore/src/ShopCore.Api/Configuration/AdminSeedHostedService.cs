using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShopCore.Domain.Constants;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Persistence;
using System.Net.Mail;

namespace ShopCore.Api.Configuration;

internal sealed class AdminSeedHostedService(IServiceScopeFactory scopeFactory, AdminSeedOptions options, ILogger<AdminSeedHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.Email) && string.IsNullOrWhiteSpace(options.Password))
            return;
        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password) || options.Password.Length < 8 || !MailAddress.TryCreate(options.Email, out _))
            throw new InvalidOperationException("AdminSeed requires a valid Email and a Password with at least 8 characters.");

        var email = options.Email.Trim().ToLowerInvariant();
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        var existingUser = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Email == email, cancellationToken);
        if (existingUser is not null)
        {
            if (existingUser.Role != UserRoles.Admin)
                logger.LogWarning("Admin bootstrap was skipped because the configured email belongs to a non-admin user.");
            return;
        }

        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var hashingUser = new User("ShopCore Admin", email, "pending", UserRoles.Admin);
        var admin = new User("ShopCore Admin", email, passwordHasher.HashPassword(hashingUser, options.Password), UserRoles.Admin);
        dbContext.Users.Add(admin);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("The configured ShopCore administrator was created.");
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
