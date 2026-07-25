using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using ShopCore.Api.Configuration;
using ShopCore.Api.Errors;
using ShopCore.Api.Health;
using ShopCore.Api.OpenApi;
using ShopCore.Infrastructure;
using ShopCore.Infrastructure.Authentication;
using ShopCore.Infrastructure.Outbox;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? throw new InvalidOperationException("JWT configuration is missing.");
var adminSeedOptions = builder.Configuration.GetSection(AdminSeedOptions.SectionName).Get<AdminSeedOptions>() ?? new AdminSeedOptions();
if (Encoding.UTF8.GetByteCount(jwtOptions.Secret) < 32)
    throw new InvalidOperationException("JWT secret must contain at least 32 bytes.");

builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
if (builder.Environment.IsDevelopment())
    builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = context =>
{
    var malformedRequest = context.ModelState.Keys.Any(key => key.StartsWith('$')) || context.ModelState.Values.SelectMany(value => value.Errors).Any(error => error.Exception is not null);
    var status = malformedRequest ? StatusCodes.Status400BadRequest : StatusCodes.Status422UnprocessableEntity;
    var problemDetails = new ValidationProblemDetails(context.ModelState)
    {
        Type = $"https://httpstatuses.io/{status}",
        Title = malformedRequest ? "Invalid request" : "Validation failed",
        Status = status,
        Instance = context.HttpContext.Request.Path
    };
    return new ObjectResult(problemDetails) { StatusCode = status };
});
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context => context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSingleton(adminSeedOptions);
builder.Services.AddHostedService<AdminSeedHostedService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
        ClockSkew = TimeSpan.Zero
    };
    options.Events = new JwtBearerEvents
    {
        OnChallenge = async context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            var problemDetailsService = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
            await problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context.HttpContext,
                ProblemDetails = new ProblemDetails { Type = "https://httpstatuses.io/401", Title = "Unauthorized", Status = StatusCodes.Status401Unauthorized }
            });
        }
    };
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", policy => policy.RequireRole("Admin"))
    .AddPolicy("Customer", policy => policy.RequireRole("Customer"));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.EnableAnnotations();
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml"));
    options.SchemaFilter<ShopCoreSchemaExampleFilter>();
    options.OperationFilter<ShopCoreHeaderExampleFilter>();
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "ShopCore API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT", Description = "Enter the JWT access token." });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] });
});
var webhookOptions = builder.Configuration.GetSection(WebhookOptions.SectionName).Get<WebhookOptions>() ?? new WebhookOptions();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("ShopCoreDatabase") ?? throw new InvalidOperationException("Connection string 'ShopCoreDatabase' is not configured."), jwtOptions, webhookOptions);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("sql-server");
builder.Services.AddHostedService<StockReservationExpirationWorker>();
builder.Services.AddHostedService<OutboxWorker>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "ShopCore API v1"));
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
public partial class Program;
