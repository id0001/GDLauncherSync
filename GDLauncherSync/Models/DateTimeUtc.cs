using System.Globalization;

namespace GDLauncherSync.Models;

public readonly record struct DateTimeUtc
{
    private readonly DateTime _value;

    private DateTimeUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("DateTime must be in UTC", nameof(value));

        _value = value;
    }

    public static bool IsGreaterWithTolerance(DateTimeUtc left, DateTimeUtc right, TimeSpan tolerance) =>
        left._value > right._value.Add(tolerance);

    public static bool IsLessWithTolerance(DateTimeUtc left, DateTimeUtc right, TimeSpan tolerance) =>
        left._value < right._value.Subtract(tolerance);

    public override string ToString() => _value.ToString(CultureInfo.InvariantCulture);

    public static implicit operator DateTime(DateTimeUtc dateTimeUtc) => dateTimeUtc._value;
    public static implicit operator DateTimeUtc(DateTime dateTime) => new(dateTime);

    public static implicit operator DateTimeOffset(DateTimeUtc dateTimeUtc) => dateTimeUtc._value;
    public static implicit operator DateTimeUtc(DateTimeOffset dateTime) => new(dateTime.UtcDateTime);

    public static bool operator <(DateTimeUtc left, DateTimeUtc right) => left._value < right._value;
    public static bool operator >(DateTimeUtc left, DateTimeUtc right) => left._value > right._value;
}