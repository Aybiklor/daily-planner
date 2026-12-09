namespace daily_planner.Data;

public sealed class UserClock(IHttpContextAccessor contextAccessor)
{
    private TimeZoneInfo? _zone;

    public TimeZoneInfo Zone => _zone ??= ResolveZone();
    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Zone);
    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);
    public string ZoneName => Zone.Id;

    public DateTimeOffset Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Zone);
    public DateOnly LocalDate(DateTimeOffset instant) => DateOnly.FromDateTime(Local(instant).DateTime);

    public DateTimeOffset Utc(DateTime local)
    {
        var wallTime = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(wallTime))
            throw new ArgumentException("Указанное время не существует в вашем часовом поясе из-за перевода часов.");
        return new DateTimeOffset(wallTime, Zone.GetUtcOffset(wallTime)).ToUniversalTime();
    }

    public DateTimeOffset StartOfDay(DateOnly date)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        while (Zone.IsInvalidTime(local)) local = local.AddMinutes(1);
        return Utc(local);
    }

    private TimeZoneInfo ResolveZone()
    {
        var id = contextAccessor.HttpContext?.Request.Cookies["planner_tz"];
        if (!string.IsNullOrWhiteSpace(id) && id.Length <= 100)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Utc;
    }
}
