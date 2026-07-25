namespace ShopCore.Application.Authentication;

public sealed record RegisteredUserResult(Guid Id, string Email, string Role);

public sealed record LoginResult(string AccessToken, string TokenType, int ExpiresIn);
