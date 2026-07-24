namespace ShopCore.Domain.Constants;

public static class IdempotencyStatuses
{
    public const string Processing = "Processing";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
}
