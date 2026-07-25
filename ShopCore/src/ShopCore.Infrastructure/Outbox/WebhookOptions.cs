namespace ShopCore.Infrastructure.Outbox;

public sealed class WebhookOptions
{
    public const string SectionName = "Webhooks";
    public string? OrderConfirmedUrl { get; init; }
    public string SigningSecret { get; init; } = string.Empty;
}
