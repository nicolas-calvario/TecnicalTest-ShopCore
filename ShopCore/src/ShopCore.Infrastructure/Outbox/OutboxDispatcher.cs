using Microsoft.EntityFrameworkCore;
using ShopCore.Application.Outbox;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Persistence;
using System.Data;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace ShopCore.Infrastructure.Outbox;

internal sealed class OutboxDispatcher(
    ShopCoreDbContext dbContext,
    HttpClient httpClient,
    WebhookOptions options) : IOutboxDispatcher
{
    public async Task<bool> DispatchNextAsync(CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(options.OrderConfirmedUrl, UriKind.Absolute, out var webhookUri)
            || webhookUri.Scheme is not ("http" or "https"))
            return false;

        var now = DateTime.UtcNow;
        await using (var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken))
        {
            var message = await dbContext.OutboxMessages
                .FromSqlInterpolated($"SELECT TOP (1) * FROM dbo.OutboxMessages WITH (UPDLOCK, READPAST, ROWLOCK) WHERE ProcessedAt IS NULL AND (NextAttemptAt IS NULL OR NextAttemptAt <= {now}) AND (LockedUntil IS NULL OR LockedUntil <= {now}) ORDER BY OccurredAt")
                .SingleOrDefaultAsync(cancellationToken);
            if (message is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return false;
            }

            message.Claim(now.AddMinutes(2));
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await DeliverAsync(message, webhookUri, cancellationToken);
            return true;
        }
    }

    private async Task DeliverAsync(OutboxMessage message, Uri webhookUri, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, webhookUri);
            request.Content = new StringContent(message.Payload, Encoding.UTF8, "application/json");
            request.Headers.Add("X-ShopCore-Event", message.EventType);
            request.Headers.Add("X-ShopCore-Delivery", message.Id.ToString());
            if (!string.IsNullOrWhiteSpace(options.SigningSecret))
                request.Headers.Add("X-ShopCore-Signature", $"sha256={Sign(message.Payload, options.SigningSecret)}");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            message.Complete(DateTime.UtcNow);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            message.Fail(DateTime.UtcNow.Add(RetryDelay(message.Attempts)), exception.Message);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string Sign(string payload, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    private static TimeSpan RetryDelay(int attempts) => attempts switch
    {
        <= 1 => TimeSpan.FromMinutes(1),
        2 => TimeSpan.FromMinutes(5),
        3 => TimeSpan.FromMinutes(15),
        _ => TimeSpan.FromHours(1)
    };
}
