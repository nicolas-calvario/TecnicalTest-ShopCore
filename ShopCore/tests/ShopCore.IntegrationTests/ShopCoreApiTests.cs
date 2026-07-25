using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using ShopCore.Application.Reservations;
using ShopCore.Domain.Constants;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Persistence;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ShopCore.IntegrationTests;

[Collection(ShopCoreCollection.Name)]
public sealed class ShopCoreApiTests : IAsyncLifetime
{
    private const string CustomerEmail = "customer@shopcore.local";
    private const string CustomerPassword = "Customer123!";
    private const string AdminEmail = "admin@shopcore.local";
    private const string AdminPassword = "Admin123!";

    private readonly ShopCoreApiFactory factory;
    private readonly HttpClient client;

    public ShopCoreApiTests(MsSqlFixture sqlServer)
    {
        factory = new ShopCoreApiFactory(sqlServer.ConnectionString);
        client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
    }

    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public async Task DisposeAsync()
    {
        client.Dispose();
        await factory.DisposeAsync();
    }

    [Fact]
    public async Task Register_ValidRequest_CreatesCustomer()
    {
        var response = await RegisterAsync(CustomerEmail, CustomerPassword);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        Assert.Equal("Customer", body.RootElement.GetProperty("name").GetString());
        Assert.Equal(CustomerEmail, body.RootElement.GetProperty("email").GetString());
        Assert.Equal(UserRoles.Customer, body.RootElement.GetProperty("role").GetString());

        using var scope = factory.Services.CreateScope();
        var user = Assert.Single(scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>().Users);
        Assert.NotEqual(CustomerPassword, user.PasswordHash);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(CustomerEmail, CustomerPassword)).StatusCode);

        var duplicate = await RegisterAsync(CustomerEmail.ToUpperInvariant(), CustomerPassword);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await AssertProblemDetailsAsync(duplicate, 409);
    }

    [Fact]
    public async Task Register_WithoutRole_IsRejected()
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Customer",
            email = "attacker@shopcore.local",
            password = CustomerPassword
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.Empty(scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>().Users);
    }

    [Fact]
    public async Task Register_WithAdminRole_CreatesAdmin()
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Administrator",
            email = AdminEmail,
            password = AdminPassword,
            role = UserRoles.Admin
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        Assert.Equal("Administrator", body.RootElement.GetProperty("name").GetString());
        Assert.Equal(UserRoles.Admin, body.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsJwt()
    {
        await RegisterAsync(CustomerEmail, CustomerPassword);

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = CustomerEmail, password = CustomerPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("accessToken").GetString()));
        Assert.Equal("Bearer", body.RootElement.GetProperty("tokenType").GetString());
        Assert.True(body.RootElement.GetProperty("expiresIn").GetInt32() > 0);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        var response = await client.GetAsync($"/api/products/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertProblemDetailsAsync(response, 401);
    }

    [Fact]
    public async Task Customer_CannotCreateProduct()
    {
        var customer = await CreateCustomerClientAsync(CustomerEmail);

        var response = await CreateProductAsync(customer, "SKU-CUSTOMER", 10m, 5);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateProduct()
    {
        var admin = await CreateAdminClientAsync();

        var response = await CreateProductAsync(admin, "SKU-ADMIN", 499m, 50);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(response.Headers.Location is not null);
        Assert.True(response.Headers.ETag is not null);
    }

    [Fact]
    public async Task Update_WithValidEtag_ReturnsOk()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-ETAG", 499m, 50);

        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/products/{product.Id}")
        {
            Content = JsonContent.Create(new { price = 549m, stock = 45 })
        };
        request.Headers.TryAddWithoutValidation("If-Match", product.Etag);
        var response = await admin.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual(product.Etag, response.Headers.ETag?.ToString());
    }

    [Fact]
    public async Task Update_WithStaleEtag_ReturnsPreconditionFailed()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-STALE", 499m, 50);
        Assert.Equal(HttpStatusCode.OK, (await UpdateProductAsync(admin, product.Id, product.Etag, 500m, 49)).StatusCode);

        var staleResponse = await UpdateProductAsync(admin, product.Id, product.Etag, 501m, 48);

        Assert.Equal(HttpStatusCode.PreconditionFailed, staleResponse.StatusCode);
        await AssertProblemDetailsAsync(staleResponse, 412);
    }

    [Fact]
    public async Task Order_WithAvailableStock_ReturnsCreated()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-ORDER", 549m, 2);
        var customer = await CreateCustomerClientAsync(CustomerEmail);

        var response = await CreateOrderAsync(customer, product.Id, 2, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        Assert.Equal(1098m, body.RootElement.GetProperty("total").GetDecimal());
        Assert.Equal("Confirmed", body.RootElement.GetProperty("status").GetString());

        using var scope = factory.Services.CreateScope();
        var outbox = Assert.Single(scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>().OutboxMessages);
        Assert.Equal("order.confirmed", outbox.EventType);
        Assert.Null(outbox.ProcessedAt);
    }

    [Fact]
    public async Task Reservation_Confirm_CreatesOrderWithoutDiscountingStockTwice()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVE", 75m, 5);
        var customer = await CreateCustomerClientAsync(CustomerEmail);
        var reserve = new HttpRequestMessage(HttpMethod.Post, "/api/order-reservations")
        {
            Content = JsonContent.Create(new { items = new[] { new { productId = product.Id, quantity = 2 } } })
        };
        reserve.Headers.Add("Idempotency-Key", "reserve-1");

        var reserved = await customer.SendAsync(reserve);

        Assert.Equal(HttpStatusCode.Created, reserved.StatusCode);
        using var reservationBody = await ReadJsonAsync(reserved);
        var reservationId = reservationBody.RootElement.GetProperty("reservationId").GetGuid();
        var confirm = new HttpRequestMessage(HttpMethod.Post, $"/api/order-reservations/{reservationId}/confirm");
        confirm.Headers.Add("Idempotency-Key", "confirm-1");
        var confirmed = await customer.SendAsync(confirm);

        Assert.Equal(HttpStatusCode.Created, confirmed.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        Assert.Equal(3, db.Products.Single().Stock);
        Assert.Equal(StockReservationStatuses.Confirmed, db.StockReservations.Single().Status);
        Assert.Single(db.Orders);
        Assert.Single(db.OutboxMessages);
    }

    [Fact]
    public async Task Customer_ListsOnlyOwnReservations()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVATION-LIST", 50m, 10);
        var owner = await CreateCustomerClientAsync("reservation-owner@shopcore.local");
        var other = await CreateCustomerClientAsync("reservation-other@shopcore.local");
        Assert.Equal(HttpStatusCode.Created, (await CreateReservationAsync(owner, product.Id, 2, "owner-reservation")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreateReservationAsync(other, product.Id, 1, "other-reservation")).StatusCode);

        var response = await owner.GetAsync("/api/order-reservations?status=Active&limit=20");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        var reservations = body.RootElement.GetProperty("items").EnumerateArray().ToArray();
        var reservation = Assert.Single(reservations);
        Assert.Equal("Active", reservation.GetProperty("status").GetString());
        Assert.Equal(100m, reservation.GetProperty("total").GetDecimal());
        Assert.False(body.RootElement.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task RepeatingReservation_WithSameKey_DoesNotDiscountStockAgain()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVE-IDEMPOTENT", 20m, 5);
        var customer = await CreateCustomerClientAsync(CustomerEmail);

        var first = await CreateReservationAsync(customer, product.Id, 2, "same-reservation");
        var second = await CreateReservationAsync(customer, product.Id, 2, "same-reservation");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        using var firstBody = await ReadJsonAsync(first);
        using var secondBody = await ReadJsonAsync(second);
        Assert.Equal(firstBody.RootElement.GetProperty("reservationId").GetGuid(), secondBody.RootElement.GetProperty("reservationId").GetGuid());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        Assert.Single(db.StockReservations);
        Assert.Equal(3, db.Products.Single().Stock);
    }

    [Fact]
    public async Task ReusingReservationKey_WithDifferentRequest_ReturnsConflict()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVE-CONFLICT", 20m, 5);
        var customer = await CreateCustomerClientAsync(CustomerEmail);
        Assert.Equal(HttpStatusCode.Created, (await CreateReservationAsync(customer, product.Id, 1, "conflicting-reservation")).StatusCode);

        var conflict = await CreateReservationAsync(customer, product.Id, 2, "conflicting-reservation");

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.Equal(4, scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>().Products.Single().Stock);
    }

    [Fact]
    public async Task CancellingReservation_RestoresStockExactlyOnce()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVE-CANCEL", 20m, 5);
        var customer = await CreateCustomerClientAsync(CustomerEmail);
        var created = await CreateReservationAsync(customer, product.Id, 2, "cancel-reservation");
        using var body = await ReadJsonAsync(created);
        var reservationId = body.RootElement.GetProperty("reservationId").GetGuid();

        var cancelled = await customer.DeleteAsync($"/api/order-reservations/{reservationId}");
        var repeated = await customer.DeleteAsync($"/api/order-reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        Assert.Equal(5, db.Products.Single().Stock);
        Assert.Equal(StockReservationStatuses.Cancelled, db.StockReservations.Single().Status);
    }

    [Fact]
    public async Task ExpirationWorker_RestoresExpiredReservationStock()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVE-EXPIRE", 20m, 5);
        var customer = await CreateCustomerClientAsync(CustomerEmail);
        var created = await CreateReservationAsync(customer, product.Id, 2, "expire-reservation");
        using var body = await ReadJsonAsync(created);
        var reservationId = body.RootElement.GetProperty("reservationId").GetGuid();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
            var now = DateTime.UtcNow;
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE dbo.StockReservations SET CreatedAt = {now.AddMinutes(-20)}, ExpiresAt = {now.AddMinutes(-5)} WHERE Id = {reservationId}");
            var expired = await scope.ServiceProvider.GetRequiredService<IStockReservationService>().ExpireDueAsync(10);
            Assert.Equal(1, expired);
        }

        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        Assert.Equal(5, verificationDb.Products.Single().Stock);
        Assert.Equal(StockReservationStatuses.Expired, verificationDb.StockReservations.Single().Status);
    }

    [Fact]
    public async Task RepeatingReservationConfirmation_DoesNotCreateDuplicateOrderOrOutbox()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVE-CONFIRM-REPLAY", 20m, 5);
        var customer = await CreateCustomerClientAsync(CustomerEmail);
        var created = await CreateReservationAsync(customer, product.Id, 2, "confirm-replay-reservation");
        using var body = await ReadJsonAsync(created);
        var reservationId = body.RootElement.GetProperty("reservationId").GetGuid();

        var first = await ConfirmReservationAsync(customer, reservationId, "confirm-replay");
        var second = await ConfirmReservationAsync(customer, reservationId, "confirm-replay");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        using var firstBody = await ReadJsonAsync(first);
        using var secondBody = await ReadJsonAsync(second);
        Assert.Equal(firstBody.RootElement.GetProperty("orderId").GetGuid(), secondBody.RootElement.GetProperty("orderId").GetGuid());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        Assert.Single(db.Orders);
        Assert.Single(db.OutboxMessages);
        Assert.Equal(3, db.Products.Single().Stock);
    }

    [Fact]
    public async Task Customer_CannotReadAnotherCustomersReservation()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVE-OWNER", 20m, 5);
        var owner = await CreateCustomerClientAsync("reserve-owner@shopcore.local");
        var other = await CreateCustomerClientAsync("reserve-other@shopcore.local");
        var created = await CreateReservationAsync(owner, product.Id, 1, "owned-reservation");
        using var body = await ReadJsonAsync(created);
        var reservationId = body.RootElement.GetProperty("reservationId").GetGuid();

        var response = await other.GetAsync($"/api/order-reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ReservationCursor_ReturnsPagesWithoutDuplicates()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-RESERVE-CURSOR", 20m, 10);
        var customer = await CreateCustomerClientAsync(CustomerEmail);
        await CreateReservationAsync(customer, product.Id, 1, "cursor-reservation-1");
        await CreateReservationAsync(customer, product.Id, 1, "cursor-reservation-2");
        await CreateReservationAsync(customer, product.Id, 1, "cursor-reservation-3");

        var first = await customer.GetAsync("/api/order-reservations?limit=2");
        first.EnsureSuccessStatusCode();
        using var firstBody = await ReadJsonAsync(first);
        var firstIds = firstBody.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("reservationId").GetGuid()).ToArray();
        var cursor = firstBody.RootElement.GetProperty("nextCursor").GetString();
        var second = await customer.GetAsync($"/api/order-reservations?limit=2&cursor={Uri.EscapeDataString(cursor!)}");
        second.EnsureSuccessStatusCode();
        using var secondBody = await ReadJsonAsync(second);
        var secondIds = secondBody.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("reservationId").GetGuid()).ToArray();

        Assert.Equal(2, firstIds.Length);
        Assert.Single(secondIds);
        Assert.Empty(firstIds.Intersect(secondIds));
    }

    [Fact]
    public async Task ProductCatalog_CursorReturnsNextPageWithoutDuplicates()
    {
        var admin = await CreateAdminClientAsync();
        await CreateProductAsync(admin, "CURSOR-A", 10m, 1);
        await CreateProductAsync(admin, "CURSOR-B", 10m, 1);
        await CreateProductAsync(admin, "CURSOR-C", 10m, 1);

        var first = await client.GetAsync("/api/products?limit=2");
        first.EnsureSuccessStatusCode();
        using var firstBody = await ReadJsonAsync(first);
        var firstItems = firstBody.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
        var cursor = firstBody.RootElement.GetProperty("nextCursor").GetString();
        Assert.True(firstBody.RootElement.GetProperty("hasMore").GetBoolean());

        var second = await client.GetAsync($"/api/products?limit=2&cursor={Uri.EscapeDataString(cursor!)}");
        second.EnsureSuccessStatusCode();
        using var secondBody = await ReadJsonAsync(second);
        var secondItems = secondBody.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();

        Assert.Equal(2, firstItems.Length);
        Assert.Single(secondItems);
        Assert.Empty(firstItems.Intersect(secondItems));
    }

    [Fact]
    public async Task Order_WithInsufficientStock_ReturnsConflict()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-LOW", 100m, 1);
        var customer = await CreateCustomerClientAsync(CustomerEmail);

        var response = await CreateOrderAsync(customer, product.Id, 2, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        Assert.Equal(product.Id, body.RootElement.GetProperty("productId").GetGuid());
        Assert.Equal(1, body.RootElement.GetProperty("available").GetInt32());
    }

    [Fact]
    public async Task RepeatingOrder_WithSameKey_DoesNotCreateAnotherOrder()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-IDEMPOTENT", 100m, 5);
        var customer = await CreateCustomerClientAsync(CustomerEmail);
        var key = Guid.NewGuid().ToString();

        var first = await CreateOrderAsync(customer, product.Id, 2, key);
        var second = await CreateOrderAsync(customer, product.Id, 2, key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        using var firstBody = await ReadJsonAsync(first);
        using var secondBody = await ReadJsonAsync(second);
        Assert.Equal(firstBody.RootElement.GetProperty("orderId").GetGuid(), secondBody.RootElement.GetProperty("orderId").GetGuid());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        Assert.Single(db.Orders);
        Assert.Equal(3, db.Products.Single().Stock);
    }

    [Fact]
    public async Task Customer_CannotReadAnotherCustomersOrder()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-OWNERSHIP", 100m, 5);
        var owner = await CreateCustomerClientAsync("owner@shopcore.local");
        var other = await CreateCustomerClientAsync("other@shopcore.local");
        var created = await CreateOrderAsync(owner, product.Id, 1, Guid.NewGuid().ToString());
        using var body = await ReadJsonAsync(created);
        var orderId = body.RootElement.GetProperty("orderId").GetGuid();

        var response = await other.GetAsync($"/api/orders/{orderId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TwoConcurrentOrders_DoNotLeaveStockNegative()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAndReadAsync(admin, "SKU-CONCURRENT", 100m, 1);
        var firstCustomer = await CreateCustomerClientAsync("first@shopcore.local");
        var secondCustomer = await CreateCustomerClientAsync("second@shopcore.local");

        var responses = await Task.WhenAll(
            CreateOrderAsync(firstCustomer, product.Id, 1, Guid.NewGuid().ToString()),
            CreateOrderAsync(secondCustomer, product.Id, 1, Guid.NewGuid().ToString()));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopCoreDbContext>();
        Assert.Equal(0, db.Products.Single().Stock);
        Assert.Single(db.Orders);
    }

    private Task<HttpResponseMessage> RegisterAsync(string email, string password)
        => client.PostAsJsonAsync("/api/auth/register", new { name = "Customer", email, password, role = UserRoles.Customer });

    private async Task<HttpClient> CreateCustomerClientAsync(string email)
    {
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(email, CustomerPassword)).StatusCode);
        return await CreateAuthenticatedClientAsync(email, CustomerPassword);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            var hasher = services.GetRequiredService<IPasswordHasher<User>>();
            var placeholder = new User("Administrator", AdminEmail, "pending", UserRoles.Admin);
            var admin = new User("Administrator", AdminEmail, hasher.HashPassword(placeholder, AdminPassword), UserRoles.Admin);
            services.GetRequiredService<ShopCoreDbContext>().Users.Add(admin);
            await services.GetRequiredService<ShopCoreDbContext>().SaveChangesAsync();
        }

        return await CreateAuthenticatedClientAsync(AdminEmail, AdminPassword);
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        login.EnsureSuccessStatusCode();
        using var body = await ReadJsonAsync(login);
        var authenticatedClient = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        authenticatedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.RootElement.GetProperty("accessToken").GetString());
        return authenticatedClient;
    }

    private static Task<HttpResponseMessage> CreateProductAsync(HttpClient admin, string sku, decimal price, int stock)
        => admin.PostAsJsonAsync("/api/products", new { sku, name = sku, price, stock, category = "Peripherals" });

    private static async Task<(Guid Id, string Etag)> CreateProductAndReadAsync(HttpClient admin, string sku, decimal price, int stock)
    {
        var response = await CreateProductAsync(admin, sku, price, stock);
        response.EnsureSuccessStatusCode();
        using var body = await ReadJsonAsync(response);
        return (body.RootElement.GetProperty("id").GetGuid(), body.RootElement.GetProperty("etag").GetString()!);
    }

    private static Task<HttpResponseMessage> UpdateProductAsync(HttpClient admin, Guid productId, string etag, decimal price, int stock)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/products/{productId}")
        {
            Content = JsonContent.Create(new { price, stock })
        };
        request.Headers.TryAddWithoutValidation("If-Match", etag);
        return admin.SendAsync(request);
    }

    private static Task<HttpResponseMessage> CreateOrderAsync(HttpClient customer, Guid productId, int quantity, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = JsonContent.Create(new { items = new[] { new { productId, quantity } } })
        };
        request.Headers.Add("Idempotency-Key", key);
        return customer.SendAsync(request);
    }

    private static Task<HttpResponseMessage> CreateReservationAsync(HttpClient customer, Guid productId, int quantity, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/order-reservations")
        {
            Content = JsonContent.Create(new { items = new[] { new { productId, quantity } } })
        };
        request.Headers.Add("Idempotency-Key", key);
        return customer.SendAsync(request);
    }

    private static Task<HttpResponseMessage> ConfirmReservationAsync(HttpClient customer, Guid reservationId, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/order-reservations/{reservationId}/confirm");
        request.Headers.Add("Idempotency-Key", key);
        return customer.SendAsync(request);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json);
    }

    private static async Task AssertProblemDetailsAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = await ReadJsonAsync(response);
        Assert.Equal(status, body.RootElement.GetProperty("status").GetInt32());
    }
}
