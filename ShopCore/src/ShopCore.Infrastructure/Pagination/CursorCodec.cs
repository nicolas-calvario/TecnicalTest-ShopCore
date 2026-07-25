using ShopCore.Application.Common;
using System.Text.Json;

namespace ShopCore.Infrastructure.Pagination;

internal static class CursorCodec
{
    public static string Encode<T>(T value)
        => Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(value))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static T Decode<T>(string cursor)
    {
        try
        {
            var normalized = cursor.Replace('-', '+').Replace('_', '/');
            normalized = normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
            return JsonSerializer.Deserialize<T>(Convert.FromBase64String(normalized))
                ?? throw new InvalidCursorException();
        }
        catch (InvalidCursorException)
        {
            throw;
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            throw new InvalidCursorException();
        }
    }
}
