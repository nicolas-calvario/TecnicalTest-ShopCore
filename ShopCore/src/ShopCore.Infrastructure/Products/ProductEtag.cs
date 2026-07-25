using ShopCore.Application.Products.Exceptions;

namespace ShopCore.Infrastructure.Products;

internal static class ProductEtag
{
    public static string Format(byte[] rowVersion)
    {
        return $"\"{Convert.ToBase64String(rowVersion)}\"";
    }

    public static byte[] Parse(string etag)
    {
        if (etag.Length < 3 || etag[0] != '"' || etag[^1] != '"')
            throw new InvalidEtagException();

        try
        {
            return Convert.FromBase64String(etag[1..^1]);
        }
        catch (FormatException)
        {
            throw new InvalidEtagException();
        }
    }
}
