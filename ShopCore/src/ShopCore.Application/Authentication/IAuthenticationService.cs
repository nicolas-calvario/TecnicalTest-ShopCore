namespace ShopCore.Application.Authentication;

public interface IAuthenticationService
{
    Task<RegisteredUserResult> RegisterAsync(string name, string email, string password, string role, CancellationToken cancellationToken = default);
    Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default);
}
