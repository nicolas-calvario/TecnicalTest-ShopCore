namespace ShopCore.Application.Common;

public sealed record CursorPage<T>(IReadOnlyCollection<T> Items, string? NextCursor, bool HasMore);
