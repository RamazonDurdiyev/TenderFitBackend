namespace TenderFit.Domain.Verdicts;

/// <summary>
/// Every business threshold of the verdict engine, in one place (spec 7.4). They are code,
/// not environment variables: changing one changes the product and needs a test update.
/// </summary>
public static class Thresholds
{
    /// <summary>Time left until the application deadline.</summary>
    public static class TimeLeft
    {
        /// <summary>At least this long is GOOD.</summary>
        public static readonly TimeSpan GoodMin = TimeSpan.FromDays(5);

        /// <summary>At least this long (and less than <see cref="GoodMin"/>) is WARN; less is BLOCK.</summary>
        public static readonly TimeSpan WarnMin = TimeSpan.FromDays(1);
    }

    /// <summary>Lot budget divided by the supplier's maximum contract value.</summary>
    public static class BudgetRatio
    {
        /// <summary>A ratio up to and including this is GOOD.</summary>
        public const decimal GoodMax = 1m;

        /// <summary>A ratio up to and including this (and above <see cref="GoodMax"/>) is WARN; above is BLOCK.</summary>
        public const decimal WarnMax = 2m;
    }

    /// <summary>Median number of participants in similar past deals.</summary>
    public static class Competition
    {
        /// <summary>A median up to and including this is GOOD (and "o'rta" or "past").</summary>
        public const decimal GoodMaxMedian = 3m;

        /// <summary>A median up to and including this is "past" (low competition).</summary>
        public const decimal LowMaxMedian = 2m;

        /// <summary>Fewer deals with a known participant count than this is UNKNOWN.</summary>
        public const int MinSample = 10;

        /// <summary>How far back similar deals are taken from.</summary>
        public const int WindowMonths = 24;
    }

    /// <summary>Share of a buyer's deals that went to its most frequent supplier.</summary>
    public static class BuyerConcentration
    {
        /// <summary>A share at or above this is WARN.</summary>
        public const decimal WarnMinShare = 0.6m;

        /// <summary>Fewer counted deals than this is UNKNOWN.</summary>
        public const int MinDeals = 5;

        /// <summary>How far back the buyer's deals are taken from.</summary>
        public const int WindowMonths = 12;
    }

    /// <summary>How signals combine into a verdict.</summary>
    public static class Decision
    {
        /// <summary>This many WARN signals (or more) give EHTIYOT_BOL.</summary>
        public const int CautionMinWarn = 2;

        /// <summary>This many UNKNOWN signals (or more) give EHTIYOT_BOL.</summary>
        public const int CautionMinUnknown = 3;
    }
}
