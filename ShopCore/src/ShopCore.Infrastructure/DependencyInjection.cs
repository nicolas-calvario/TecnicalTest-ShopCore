using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopCore.Application.Authentication;
using ShopCore.Application.Orders;
using ShopCore.Application.Outbox;
using ShopCore.Application.Products;
using ShopCore.Application.Reservations;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Authentication;
using ShopCore.Infrastructure.Orders;
using ShopCore.Infrastructure.Outbox;
using ShopCore.Infrastructure.Persistence;
using ShopCore.Infrastructure.Products;
using ShopCore.Infrastructure.Reservations;

namespace ShopCore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        JwtOptions? jwtOptions = null,
        WebhookOptions? webhookOptions = null)
    {
        services.AddDbContext<ShopCoreDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton(jwtOptions ?? new JwtOptions());
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IStockReservationService, StockReservationService>();
        services.AddScoped<IOutboxDispatcher, OutboxDispatcher>();
        services.AddSingleton(webhookOptions ?? new WebhookOptions());
        services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(15) });
        return services;
    }
}
