using System.Globalization;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>
/// Conversions between CLR types and SQLite storage. SQLite has no native decimal, date or
/// GUID types, so they are stored as invariant-culture TEXT to keep them exact and readable.
/// </summary>
internal static class SqliteMapping
{
    private const string DateFormat = "yyyy-MM-dd";

    public static string ToDb(Guid value) => value.ToString("D");
    public static Guid ToGuid(string value) => Guid.Parse(value);

    public static string ToDb(decimal value) => value.ToString(CultureInfo.InvariantCulture);
    public static decimal ToDecimal(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    public static string ToDb(DateOnly value) => value.ToString(DateFormat, CultureInfo.InvariantCulture);
    public static DateOnly ToDateOnly(string value) =>
        DateOnly.ParseExact(value, DateFormat, CultureInfo.InvariantCulture);
}
