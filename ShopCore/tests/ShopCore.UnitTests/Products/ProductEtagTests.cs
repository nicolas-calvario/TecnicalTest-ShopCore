using ShopCore.Application.Products.Exceptions;
using ShopCore.Infrastructure.Products;

namespace ShopCore.UnitTests.Products;

public sealed class ProductEtagTests
{
    [Fact]
    public void Format_EncodesRowVersionAsQuotedBase64()
    {
        byte[] rowVersion = [1, 2, 3, 4, 5, 6, 7, 8];

        var etag = ProductEtag.Format(rowVersion);

        Assert.Equal("\"AQIDBAUGBwg=\"", etag);
    }

    [Fact]
    public void Parse_DecodesValidQuotedBase64()
    {
        var rowVersion = ProductEtag.Parse("\"AQIDBAUGBwg=\"");

        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, rowVersion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("AQIDBA==")]
    [InlineData("\"not-base64\"")]
    [InlineData("\"\"")]
    public void Parse_RejectsInvalidEtag(string etag)
    {
        Assert.Throws<InvalidEtagException>(() => ProductEtag.Parse(etag));
    }

    [Fact]
    public void FormatAndParse_RoundTripPreservesRowVersion()
    {
        byte[] expected = [255, 0, 127, 64, 32, 16, 8, 4];

        var actual = ProductEtag.Parse(ProductEtag.Format(expected));

        Assert.Equal(expected, actual);
    }
}
