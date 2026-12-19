using System.Globalization;
using TenderFit.Domain.Common;

namespace TenderFit.Domain.Localization;

/// <summary>
/// Uzbek display formats: a space between thousands, a comma before decimals, dates as
/// <c>dd.MM.yyyy HH:mm</c> in Tashkent time.
/// </summary>
public static class UzFormat
{
    private static readonly NumberFormatInfo Numbers = new()
    {
        NumberGroupSeparator = " ",
        NumberDecimalSeparator = ",",
        NegativeSign = "-",
    };

    /// <summary>A number with at most two decimals, trailing zeros dropped: <c>1 882 100 000</c>, <c>1,88</c>.</summary>
    public static string Number(decimal value) => value.ToString("#,0.##", Numbers);

    /// <summary>An integer with grouped thousands.</summary>
    public static string Number(long value) => value.ToString("#,0", Numbers);

    /// <summary>A money amount with its unit: <c>1 882 100 000 so'm</c>, <c>30 000 USD</c>.</summary>
    public static string Money(decimal amount, string? currency) => currency switch
    {
        "UZS" => $"{Number(amount)} {Uz.Text("currency.uzs")}",
        null => Number(amount),
        _ => $"{Number(amount)} {currency}",
    };

    /// <summary>An instant shown in Tashkent local time: <c>21.12.2026 18:23</c>.</summary>
    public static string DateTime(DateTimeOffset instant) =>
        TashkentTime.ToLocal(instant).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Formats a template parameter: numbers the Uzbek way, everything else as text.</summary>
    public static string Value(object value) => value switch
    {
        int number => Number(number),
        long number => Number(number),
        decimal number => Number(number),
        string text => text,
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
    };
}
