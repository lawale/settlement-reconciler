namespace SettlementReconciler.Core;

/// <summary>
/// A lightweight monetary amount used in reconciliation comparisons.
/// Simpler than <see cref="Money"/> -- carries only the raw amount and currency code with equality support.
/// </summary>
public sealed class ReconciliationAmount : IEquatable<ReconciliationAmount>
{
    public decimal Amount { get; }
    public string CurrencyCode { get; }

    public ReconciliationAmount(decimal amount, string currencyCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        Amount = amount;
        CurrencyCode = currencyCode.ToUpperInvariant();
    }

    public bool Equals(ReconciliationAmount? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Amount == other.Amount &&
               string.Equals(CurrencyCode, other.CurrencyCode, StringComparison.OrdinalIgnoreCase);
    }

    public override bool Equals(object? obj) => Equals(obj as ReconciliationAmount);

    public override int GetHashCode() =>
        HashCode.Combine(Amount, CurrencyCode.ToUpperInvariant());

    public override string ToString() => $"{Amount:F2} {CurrencyCode}";

    public static bool operator ==(ReconciliationAmount? left, ReconciliationAmount? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(ReconciliationAmount? left, ReconciliationAmount? right) =>
        !(left == right);
}
