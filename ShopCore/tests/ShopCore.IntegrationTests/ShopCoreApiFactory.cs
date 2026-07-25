using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShopCore.Infrastructure.Persistence;

namespace ShopCore.IntegrationTests;

public sealed class ShopCoreApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:ShopCoreDatabase", connectionString);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ShopCoreDbContext>>();
            services.RemoveAll<ShopCoreDbContext>();
            services.AddDbContext<ShopCoreDbContext>(options => options.UseSqlServer(connectionString));
        });
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();
    }
}
