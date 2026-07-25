using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopCore.Application.Authentication;
using ShopCore.Application.Orders;
using ShopCore.Application.Products;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Authentication;
using ShopCore.Infrastructure.Orders;
using ShopCore.Infrastructure.Persistence;
using ShopCore.Infrastructure.Products;

namespace ShopCore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString, JwtOptions? jwtOptions = null)
    {
        services.AddDbContext<ShopCoreDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton(jwtOptions ?? new JwtOptions());
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductConcurrencyService>(provider => provider.GetRequiredService<IProductService>());
        return services;
    }
}
