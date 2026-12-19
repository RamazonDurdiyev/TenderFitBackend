using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Tests.Reference;

public sealed class UzTextTests
{
    private static readonly Dictionary<string, object> AllParameters = new()
    {
        ["category"] = "Mebel",
        ["days"] = 2,
        ["hours"] = 5,
        ["ratio"] = 1.88m,
        ["currency"] = "USD",
        ["region"] = "Samarqand viloyati",
        ["n"] = 217,
        ["median"] = 3m,
        ["level"] = "o'rta raqobat",
        ["min"] = 10,
        ["months"] = 12,
        ["top"] = 4,
        ["share"] = 20,
        ["id"] = "177638",
        ["tin"] = "200626780",
    };

    [Fact]
    public void EveryTemplate_RendersWithoutLeftoverPlaceholders()
    {
        foreach (var key in Uz.Keys)
        {
            var text = Uz.Render(key, AllParameters);
            Assert.DoesNotContain("{", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Render_Throws_WhenAParameterIsMissing() =>
        Assert.Throws<KeyNotFoundException>(() => Uz.Render("signal.timeLeft.warn", new Dictionary<string, object>()));

    [Fact]
    public void Text_Throws_ForUnknownKey() => Assert.Throws<KeyNotFoundException>(() => Uz.Text("no.such.key"));

    [Fact]
    public void NoText_SpeaksOfProbabilityOrChance()
    {
        foreach (var key in Uz.Keys)
        {
            var text = Uz.Text(key);
            Assert.DoesNotContain("ehtimol", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("imkoniyat", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("g'alaba", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData(1, "Eng yaxshi takliflarni tanlash")]
    [InlineData(2, "Tender")]
    [InlineData(9, "Noma'lum")]
    [InlineData(null, "Noma'lum")]
    public void ProcedureType_HasAnUzbekName(int? typeId, string expected) => Assert.Equal(expected, Uz.ProcedureType(typeId));

    [Theory]
    [InlineData(1882100000, "UZS", "1 882 100 000 so'm")]
    [InlineData(30000, "USD", "30 000 USD")]
    [InlineData(0.5, null, "0,5")]
    public void Money_IsFormattedTheUzbekWay(double amount, string? currency, string expected) =>
        Assert.Equal(expected, UzFormat.Money((decimal)amount, currency));
}
