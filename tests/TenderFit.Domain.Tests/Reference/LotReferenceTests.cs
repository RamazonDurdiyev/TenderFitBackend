using TenderFit.Domain.LotReferences;

namespace TenderFit.Domain.Tests.Reference;

public sealed class LotReferenceTests
{
    [Fact]
    public void TryParse_ReadsAnId()
    {
        Assert.True(LotReference.TryParse("529731", out var reference));
        Assert.Equal(LotReferenceKind.Id, reference.Kind);
        Assert.Equal(529731, reference.Id);
    }

    [Fact]
    public void TryParse_ReadsADisplayNo()
    {
        Assert.True(LotReference.TryParse("26110012529731", out var reference));
        Assert.Equal(LotReferenceKind.DisplayNo, reference.Kind);
        Assert.Equal("26110012529731", reference.DisplayNo);
        Assert.Equal("26110012529731", reference.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("+5")]
    [InlineData("12a")]
    [InlineData(" 529731")]
    [InlineData("1234567890123")]   // 13 digits: neither
    [InlineData("123456789012345")] // 15 digits: neither
    [InlineData("٥٢٩٧٣١")]          // non-ASCII digits
    [InlineData("https://etender.uzex.uz/lot/529731")]
    public void TryParse_RejectsAnythingElse(string? value) => Assert.False(LotReference.TryParse(value, out _));

    [Theory]
    [InlineData("https://etender.uzex.uz/lot/529731", "529731")]
    [InlineData("  etender.uzex.uz/lot/529731/  ", "529731")]
    [InlineData("http://ETENDER.UZEX.UZ/lot/26110012529731?tab=docs#top", "26110012529731")]
    [InlineData(" 529731 ", "529731")]
    public void TryParseInput_AcceptsPastedUrlsAndNumbers(string input, string expected)
    {
        Assert.True(LotReference.TryParseInput(input, out var reference));
        Assert.Equal(expected, reference.ToString());
    }

    [Theory]
    [InlineData("https://example.com/lot/529731")]
    [InlineData("https://etender.uzex.uz/deal/529731")]
    [InlineData("https://etender.uzex.uz/lot/abc")]
    [InlineData("ftp://etender.uzex.uz/lot/529731")]
    [InlineData("lot 529731")]
    public void TryParseInput_RejectsOtherInput(string input) => Assert.False(LotReference.TryParseInput(input, out _));
}
