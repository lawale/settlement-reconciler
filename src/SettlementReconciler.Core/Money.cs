namespace SettlementReconciler.Core;

/// <summary>
/// Represents a monetary value with an associated currency.
/// Immutable value type with arithmetic operators that enforce currency consistency.
/// </summary>
public readonly struct Money : IEquatable<Money>
{
    public decimal Amount { get; }
    public string CurrencyCode { get; }

    public Money(decimal amount, string currencyCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        Amount = amount;
        CurrencyCode = currencyCode.ToUpperInvariant();
    }

    /// <summary>
    /// Creates a zero-value Money instance for the given currency.
    /// </summary>
    public static Money Zero(string currencyCode) => new(0m, currencyCode);

    /// <summary>
    /// Creates a Money instance from the smallest currency unit (e.g. cents, pence).
    /// </summary>
    /// <param name="minorUnits">The amount in minor units (e.g. 1050 for $10.50).</param>
    /// <param name="currencyCode">ISO 4217 currency code.</param>
    /// <param name="decimalPlaces">Number of decimal places for the currency (default 2).</param>
    public static Money FromMinorUnits(long minorUnits, string currencyCode, int decimalPlaces = 2)
    {
        var divisor = (decimal)Math.Pow(10, decimalPlaces);
        return new Money(minorUnits / divisor, currencyCode);
    }

    public bool Equals(Money other) =>
        Amount == other.Amount &&
        string.Equals(CurrencyCode, other.CurrencyCode, StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => obj is Money other && Equals(other);

    public override int GetHashCode() =>
        HashCode.Combine(Amount, CurrencyCode?.ToUpperInvariant());

    public override string ToString() => $"{Amount:F2} {CurrencyCode}";

    public static bool operator ==(Money left, Money right) => left.Equals(right);
    public static bool operator !=(Money left, Money right) => !left.Equals(right);

    public static Money operator +(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(left.Amount + right.Amount, left.CurrencyCode);
    }

    public static Money operator -(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(left.Amount - right.Amount, left.CurrencyCode);
    }

    public static Money operator *(Money money, decimal multiplier) =>
        new(money.Amount * multiplier, money.CurrencyCode);

    public static Money operator *(decimal multiplier, Money money) =>
        money * multiplier;

    public static Money operator -(Money money) =>
        new(-money.Amount, money.CurrencyCode);

    public static bool operator >(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left.Amount > right.Amount;
    }

    public static bool operator <(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left.Amount < right.Amount;
    }

    public static bool operator >=(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left.Amount >= right.Amount;
    }

    public static bool operator <=(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left.Amount <= right.Amount;
    }

    private static void EnsureSameCurrency(Money left, Money right)
    {
        if (!string.Equals(left.CurrencyCode, right.CurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Cannot perform arithmetic on different currencies: {left.CurrencyCode} and {right.CurrencyCode}.");
        }
    }
}
