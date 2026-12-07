namespace Javshani.Common.Time;

public static class TimeZoneHelper
{
    private static readonly TimeZoneInfo TbilisiTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Tbilisi");

    public static DateTime ToTbilisi(DateTime utcDateTime)
        => TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc),
            TbilisiTimeZone);

    public static DateTime ToUtc(DateTime tbilisiDateTime)
        => TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(tbilisiDateTime, DateTimeKind.Unspecified),
            TbilisiTimeZone);

    public static DateTime TbilisiTodayStartUtc()
    {
        var nowTbilisi = ToTbilisi(DateTime.UtcNow);
        var startTbilisi = nowTbilisi.Date;
        return ToUtc(startTbilisi);
    }

    public static DateTime TbilisiTomorrowStartUtc()
    {
        var nowTbilisi = ToTbilisi(DateTime.UtcNow);
        var nextDayTbilisi = nowTbilisi.Date.AddDays(1);
        return ToUtc(nextDayTbilisi);
    }
}
