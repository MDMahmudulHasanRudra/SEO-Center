using System.ComponentModel.DataAnnotations;

namespace Seo.Api.Core;

/// <summary>A chosen check time. Weekday 0 is Sunday; no time zone means UTC.</summary>
public record ScheduleTime([Range(0, 6)] int? Weekday, [Range(0, 23)] int Hour, [Range(0, 59)] int Minute, string? TimeZone);

/// <summary>Works out when a daily, weekly or monthly job runs next. Monthly means the last day of the month.</summary>
public static class Schedule
{
    public static int PerMonth(string interval) => interval switch { "daily" => 30, "weekly" => 4, _ => 1 };

    /// <summary>The first run for a newly chosen schedule. Without a time, somewhere between 4 and 10 UTC so jobs don't pile up.</summary>
    public static string? First(string interval, ScheduleTime? time, DateTime? at = null)
    {
        if (interval == "manual") return time is null ? null : throw AppError.Invalid("A schedule time needs a daily, weekly, or monthly schedule");
        if (interval == "weekly" && time is { Weekday: null }) throw AppError.Invalid("A weekly schedule time needs a weekday");
        var now = at ?? DateTime.UtcNow;
        if (time is null)
        {
            var clock = new TimeSpan(4 + Random.Shared.Next(6), Random.Shared.Next(60), 0);
            return Clock.Iso(interval == "monthly" ? NextMonthEnd(now, 0, clock, now) : now.Date.AddDays(interval == "daily" ? 1 : 7) + clock);
        }
        TimeZoneInfo zone;
        try { zone = time.TimeZone is null ? TimeZoneInfo.Utc : TimeZoneInfo.FindSystemTimeZoneById(time.TimeZone); }
        catch (TimeZoneNotFoundException) { throw AppError.Invalid("Unknown time zone"); }
        var minutes = time.Hour * 60 + time.Minute - (int)zone.GetUtcOffset(now).TotalMinutes;
        var shift = (int)Math.Floor(minutes / 1440.0);
        var utc = TimeSpan.FromMinutes(minutes - shift * 1440);
        if (interval == "monthly") return Clock.Iso(NextMonthEnd(now.AddMonths(-1), shift, utc, now));
        var next = now.Date + utc;
        if (interval == "weekly") next = next.AddDays(((time.Weekday!.Value + shift + 7) % 7 - (int)next.DayOfWeek + 7) % 7);
        return Clock.Iso(next > now ? next : next.AddDays(interval == "weekly" ? 7 : 1));
    }

    /// <summary>The run after a scheduled one. Keeps the clock time and skips runs that were missed.</summary>
    public static string After(string interval, string previous, DateTime? at = null)
    {
        var (now, anchor) = (at ?? DateTime.UtcNow, Parse(previous));
        if (interval == "monthly")
        {
            // A time zone can move the last day's run to the day before or the 1st; keep that offset.
            var last = DateTime.DaysInMonth(anchor.Year, anchor.Month);
            var shift = anchor.Day == 1 ? 1 : anchor.Day == last - 1 ? -1 : 0;
            return Clock.Iso(NextMonthEnd(shift == 1 ? anchor : anchor.AddDays(1 - anchor.Day).AddMonths(1), shift, anchor.TimeOfDay, now));
        }
        var step = TimeSpan.FromDays(interval == "daily" ? 1 : 7);
        return Clock.Iso(anchor + step * (Math.Floor(Math.Max(0, (now - anchor).Ticks) / (double)step.Ticks) + 1));
    }

    static DateTime NextMonthEnd(DateTime month, int shift, TimeSpan clock, DateTime now)
    {
        for (var m = new DateTime(month.Year, month.Month, 1, 0, 0, 0, DateTimeKind.Utc); ; m = m.AddMonths(1))
            if (m.AddMonths(1).AddDays(shift - 1) + clock is var next && next > now) return next;
    }

    public static DateTime Parse(string iso) => DateTime.Parse(iso, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
}
