namespace ChefExpress.Application.Common;

/// <summary>
/// Calendar dates (agenda, "today") follow Brasília time, not the server clock (containers run in UTC,
/// which is already "tomorrow" after 21:00 in Brazil).
/// </summary>
public static class BrazilTime
{
    public static readonly TimeZoneInfo Zone = FindZone();

    public static DateOnly Today(this TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime);

    private static TimeZoneInfo FindZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // No tz database in the image: Brazil has had no daylight saving time since 2019.
            return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "Brasília", "Brasília");
        }
    }
}
