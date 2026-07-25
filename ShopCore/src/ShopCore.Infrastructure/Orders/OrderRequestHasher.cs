using ShopCore.Application.Orders;
using System.Security.Cryptography;
using System.Text;

namespace ShopCore.Infrastructure.Orders;

internal static class OrderRequestHasher
{
    public static string Compute(IReadOnlyCollection<CreateOrderItemCommand> items)
    {
        var canonicalRequest = string.Join('|', items.OrderBy(item => item.ProductId).Select(item => $"{item.ProductId:D}:{item.Quantity}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest)));
    }
}
