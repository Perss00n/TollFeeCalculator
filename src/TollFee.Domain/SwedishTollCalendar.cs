namespace TollFee.Domain;

public sealed class SwedishTollCalendar
{
    private readonly IReadOnlyList<(int Month, int Day)> _fixedPublicHolidays = Array.AsReadOnly<(int Month, int Day)>(
    [
        (1, 1),
        (1, 6),
        (5, 1),
        (6, 6),
        (12, 25),
        (12, 26)
    ]);

    public TollFreeReason? GetFreeReason(DateOnly date)
    {
        if (date.Month == 7)
        {
            return TollFreeReason.July;
        }

        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return TollFreeReason.Weekend;
        }

        if (IsPublicHoliday(date))
        {
            return TollFreeReason.PublicHoliday;
        }

        // December 31 always precedes New Year's Day, including at DateOnly.MaxValue.
        if ((date.Month == 12 && date.Day == 31) || IsPublicHoliday(date.AddDays(1)))
        {
            return TollFreeReason.DayBeforePublicHoliday;
        }

        return null;
    }

    private bool IsPublicHoliday(DateOnly date)
    {
        // Easter Sunday and Pentecost are included in the rule for all Sundays.
        if (date.DayOfWeek == DayOfWeek.Sunday ||
            _fixedPublicHolidays.Contains((date.Month, date.Day)) ||
            IsMidsummerDay(date) ||
            IsAllSaintsDay(date))
        {
            return true;
        }

        DateOnly easterSunday = GetEasterSunday(date.Year);
        return date == easterSunday.AddDays(-2) ||
            date == easterSunday.AddDays(1) ||
            date == easterSunday.AddDays(39);
    }

    private static bool IsMidsummerDay(DateOnly date) =>
        date.DayOfWeek == DayOfWeek.Saturday &&
        date.Month == 6 && date.Day is >= 20 and <= 26;

    private static bool IsAllSaintsDay(DateOnly date) =>
        date.DayOfWeek == DayOfWeek.Saturday &&
        date >= new DateOnly(date.Year, 10, 31) &&
        date <= new DateOnly(date.Year, 11, 6);

    private static DateOnly GetEasterSunday(int year)
    {
        // Gregorian computus by J.-M. Oudin (1940); all divisions use integer arithmetic.
        // Source: https://aa.usno.navy.mil/faq/easter
        int century = year / 100;
        int yearInMetonicCycle = year % 19;
        // floor((century - 17) / 25), including negative numerators in the proleptic model.
        int centuryCorrection = (century + 8) / 25 - 1;
        int fullMoonOffset = century - century / 4 - (century - centuryCorrection) / 3 +
            19 * yearInMetonicCycle + 15;
        fullMoonOffset %= 30;

        // These two epact exceptions keep Easter within its ecclesiastical date limits.
        if (fullMoonOffset == 29 || (fullMoonOffset == 28 && yearInMetonicCycle >= 11))
        {
            fullMoonOffset--;
        }

        int weekdayCorrection = (year + year / 4 + fullMoonOffset + 2 - century + century / 4) % 7;
        int marchDayOffset = fullMoonOffset - weekdayCorrection;
        int month = 3 + (marchDayOffset + 40) / 44;
        int day = marchDayOffset + 28 - 31 * (month / 4);
        return new DateOnly(year, month, day);
    }
}
