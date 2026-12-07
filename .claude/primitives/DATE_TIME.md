# DATE_TIME

## Asia/Tbilisi Timezone Handling

TLine Reservation იყენებს **Asia/Tbilisi (UTC+4)** timezone-ს.

### პრინციპი

- **Database-ში** → UTC (`DateTime.UtcNow`)
- **User-facing** → Asia/Tbilisi (გარდაქმნილი)
- **SMS-ში** → Asia/Tbilisi

### TimeZoneHelper

```csharp
public static class TimeZoneHelper
{
    private static readonly TimeZoneInfo TbilisiTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Tbilisi");

    public static DateTime ToTbilisi(DateTime utcDateTime)
        => TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, TbilisiTimeZone);

    public static DateTime ToUtc(DateTime tbilisiDateTime)
        => TimeZoneInfo.ConvertTimeToUtc(tbilisiDateTime, TbilisiTimeZone);
}
```

### Entity-ში UTC შენახვა

```csharp
// Appointment შექმნისას
var appointment = new Appointment
{
    StartTime = startTimeUtc,          // UTC
    EndTime = startTimeUtc.Add(service.Duration),  // UTC
    CreatedAt = DateTime.UtcNow
};
```

### SMS-ში Tbilisi დრო

```csharp
// SMS template-ში ლოკალური დრო
var localTime = TimeZoneHelper.ToTbilisi(appointment.StartTime);
var message = $"ხვალ {localTime:HH:mm} საათზე გაქვთ ვიზიტი";
```

### SP-ში UTC შედარება

```sql
-- SP-ში UTC datetime პარამეტრები
CREATE OR ALTER PROCEDURE [dbo].[GetAppointmentsByDateRange]
    @StartDate DATETIME2,   -- UTC
    @EndDate DATETIME2       -- UTC
AS
BEGIN
    SELECT * FROM [dbo].[Appointment]
    WHERE [StartTime] >= @StartDate
      AND [StartTime] <= @EndDate
    ORDER BY [StartTime]
END
```

### Calendar API-ში Tbilisi display

```csharp
// Controller/Service - API აბრუნებს UTC-ს, frontend გარდაქმნის
// ან SP-ში DATEADD(HOUR, 4, StartTime) თუ server-side display გჭირდება
```

### Reminder scheduledAt გამოთვლა

```csharp
// DayBefore: appointment StartTime - 1 day (UTC)
var dayBeforeUtc = appointment.StartTime.AddDays(-1);

// HoursBefore: appointment StartTime - 2 hours (UTC)
var hoursBeforeUtc = appointment.StartTime.AddHours(-2);
```

### არასწორი მაგალითი

```csharp
// არა - DateTime.Now (local server time, არაპროგნოზირებადი)
var appointment = new Appointment { CreatedAt = DateTime.Now };

// არა - ტელეფონზე გაგზავნა UTC დროთი
var message = $"ხვალ {appointment.StartTime:HH:mm} საათზე";  // UTC! არა Tbilisi

// არა - hardcoded offset
var tbilisi = utcTime.AddHours(4);  // DST-ს არ ითვალისწინებს

// არა - string timezone ID
TimeZoneInfo.FindSystemTimeZoneById("Georgian Standard Time");  // Windows-only!
// სწორი: "Asia/Tbilisi" (cross-platform)
```

## წესები

1. **DateTime.UtcNow** - ყოველთვის, არა DateTime.Now
2. **TimeZoneInfo** - "Asia/Tbilisi" (cross-platform ID)
3. **Database UTC** - ყველა datetime UTC-ში ინახება
4. **Display Tbilisi** - user-facing output Asia/Tbilisi-ში
5. **SMS Tbilisi** - SMS ტექსტში ლოკალური დრო

## როდის გამოვიყენო?

როცა datetime-თან მუშაობ: appointment times, reminders, calendar, SMS templates.
