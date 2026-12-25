using System.Globalization;

namespace TrainingDay.Maui.Extensions;

public static class TimeZoneExtensions
{
    /// <summary>
    /// The device's current UTC offset, daylight saving included, in the format the server stores: "+03:00".
    /// </summary>
    public static string GetCurrentUtcOffset() => TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.Now).ToZoneString();

    public static string ToZoneString(this TimeSpan offset)
    {
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        return sign + offset.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
    }
}
