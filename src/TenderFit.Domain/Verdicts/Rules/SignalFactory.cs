using System.Collections.ObjectModel;
using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Verdicts.Rules;

/// <summary>Builds a <see cref="Signal"/> and renders its reason from <see cref="Uz"/>.</summary>
internal static class SignalFactory
{
    public static Signal Create(
        SignalKey key,
        SignalStatus status,
        string reasonKey,
        Dictionary<string, object> parameters,
        Evidence evidence,
        int? sampleSize) =>
        new(
            key,
            status,
            reasonKey,
            new ReadOnlyDictionary<string, object>(parameters),
            Uz.Render(reasonKey, parameters),
            evidence,
            sampleSize);

    /// <summary>A comma-separated list of labels, or "yo'q" when empty.</summary>
    public static string JoinOrNone(IEnumerable<string> labels)
    {
        var text = string.Join(", ", labels);
        return text.Length == 0 ? Uz.Text("evidence.none") : text;
    }
}
