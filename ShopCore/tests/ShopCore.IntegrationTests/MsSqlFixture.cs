using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace ShopCore.IntegrationTests;

public sealed class MsSqlFixture : IAsyncLifetime
{
    private readonly MsSqlContainer container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public string ConnectionString
    {
        get
        {
            var builder = new SqlConnectionStringBuilder(container.GetConnectionString())
            {
                InitialCatalog = "ShopCoreTests"
            };
            return builder.ConnectionString;
        }
    }

    public Task InitializeAsync() => container.StartAsync();

    public Task DisposeAsync() => container.DisposeAsync().AsTask();
}

[CollectionDefinition(Name)]
public sealed class ShopCoreCollection : ICollectionFixture<MsSqlFixture>
{
    public const string Name = "ShopCore SQL Server";
}
