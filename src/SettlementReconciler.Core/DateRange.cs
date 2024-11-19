namespace SettlementReconciler.Core;

/// <summary>
/// An inclusive date/time range used to scope reconciliation runs.
/// </summary>
public sealed record DateRange(DateTimeOffset Start, DateTimeOffset End)
{
    /// <summary>
    /// Duration of the range.
    /// </summary>
    public TimeSpan Duration => End - Start;

    /// <summary>
    /// Returns true if the given instant falls within this range (inclusive of both bounds).
    /// </summary>
    public bool Contains(DateTimeOffset instant) => instant >= Start && instant <= End;

    public override string ToString() => $"{Start:O} .. {End:O}";
}
