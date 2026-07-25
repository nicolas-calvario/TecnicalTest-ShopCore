using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ShopCore.Application.Authentication;
using ShopCore.Application.Authentication.Exceptions;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Persistence;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ShopCore.Infrastructure.Authentication;

internal sealed class AuthenticationService(ShopCoreDbContext dbContext, IPasswordHasher<User> passwordHasher, JwtOptions jwtOptions) : IAuthenticationService
{
    public async Task<RegisteredUserResult> RegisterAsync(string name, string email, string password, string role, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(user => user.Email == normalizedEmail, cancellationToken))
            throw new DuplicateEmailException();

        var hashingUser = new User(name, normalizedEmail, "pending", role);
        var passwordHash = passwordHasher.HashPassword(hashingUser, password);
        var user = new User(name, normalizedEmail, passwordHash, role);
        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new DuplicateEmailException();
        }

        return new RegisteredUserResult(user.Id, user.Name, user.Email, user.Role);
    }

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(item => item.Email == normalizedEmail, cancellationToken) ?? throw new InvalidCredentialsException();
        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
            throw new InvalidCredentialsException();

        return new LoginResult(CreateToken(user), "Bearer", jwtOptions.ExpiresInSeconds);
    }

    private string CreateToken(User user)
    {
        var now = DateTime.UtcNow;
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(jwtOptions.Issuer, jwtOptions.Audience, claims, now, now.AddSeconds(jwtOptions.ExpiresInSeconds), credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
