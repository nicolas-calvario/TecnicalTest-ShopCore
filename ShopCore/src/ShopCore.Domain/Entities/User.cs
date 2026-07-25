using ShopCore.Domain.Constants;

namespace ShopCore.Domain.Entities;

public sealed class User
{
    private User()
    {
    }

    public User(string name, string email, string passwordHash, string role = UserRoles.Customer)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        if (role is not UserRoles.Admin and not UserRoles.Customer)
            throw new ArgumentException("Role must be Admin or Customer.", nameof(role));

        Id = Guid.NewGuid();
        Name = name.Trim();
        Email = email.Trim();
        PasswordHash = passwordHash;
        Role = role;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;

    public ICollection<Order> Orders { get; private set; } = [];
    public ICollection<IdempotencyRequest> IdempotencyRequests { get; private set; } = [];
    public ICollection<StockReservation> StockReservations { get; private set; } = [];
}
