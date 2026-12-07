# SMS_PATTERNS

## Twilio SMS + Queue Pattern

TLine Reservation იყენებს Twilio-ს ქართული SMS შეხსენებებისთვის.

### ISmsService Interface

```csharp
public interface ISmsService
{
    Task SendSmsAsync(string to, string message);
}
```

### TwilioSmsService (Infrastructure)

```csharp
public class TwilioSmsService : ISmsService
{
    private readonly TwilioSettings _settings;
    private readonly ILogger<TwilioSmsService> _logger;

    public TwilioSmsService(IOptions<TwilioSettings> settings, ILogger<TwilioSmsService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendSmsAsync(string to, string message)
    {
        TwilioClient.Init(_settings.AccountSid, _settings.AuthToken);

        var result = await MessageResource.CreateAsync(
            body: message,
            from: new PhoneNumber(_settings.FromNumber),
            to: new PhoneNumber(to));

        _logger.LogInformation("SMS გაიგზავნა: {To}, SID: {Sid}", to, result.Sid);
    }
}
```

### TwilioSettings Configuration

```csharp
public class TwilioSettings
{
    public string AccountSid { get; set; } = string.Empty;
    public string AuthToken { get; set; } = string.Empty;
    public string FromNumber { get; set; } = string.Empty;
}
```

### SMS Reminder Lifecycle

```
Appointment შეიქმნა
    ↓
SmsReminder (DayBefore) → Status: Pending → scheduledAt = StartTime - 1 day
SmsReminder (HoursBefore) → Status: Pending → scheduledAt = StartTime - 2 hours
    ↓
Queue Processor (ყოველ წუთს)
    ↓
Pending → Queued → Sent / Failed
    ↓
Appointment გაუქმდა → ორივე Reminder → Cancelled
```

### Reminder Creation (Appointment Service-ში)

```csharp
// ჯავშნის შექმნისას
var dayBefore = new SmsReminder
{
    AppointmentId = appointment.Id,
    Phone = client.Phone,
    Message = SmsTemplates.DayBefore(client.FirstName, appointment.StartTime),
    Type = ReminderType.DayBefore,
    ScheduledAt = appointment.StartTime.AddDays(-1),
    Status = ReminderStatus.Pending,
    CreatedAt = DateTime.UtcNow
};

var hoursBefore = new SmsReminder
{
    AppointmentId = appointment.Id,
    Phone = client.Phone,
    Message = SmsTemplates.HoursBefore(client.FirstName, appointment.StartTime),
    Type = ReminderType.HoursBefore,
    ScheduledAt = appointment.StartTime.AddHours(-2),
    Status = ReminderStatus.Pending,
    CreatedAt = DateTime.UtcNow
};

_db.Set<SmsReminder>().AddRange(dayBefore, hoursBefore);
```

### Reminder Cancellation (Appointment Service-ში)

```csharp
// ჯავშნის გაუქმებისას
var reminders = await _db.Set<SmsReminder>()
    .Where(r => r.AppointmentId == appointment.Id
             && r.Status == ReminderStatus.Pending)
    .ToListAsync();

foreach (var reminder in reminders)
{
    reminder.Status = ReminderStatus.Cancelled;
    reminder.UpdatedAt = DateTime.UtcNow;
}
```

### ქართული SMS Templates

```csharp
public static class SmsTemplates
{
    // წინა დღის შეხსენება
    public static string DayBefore(string firstName, DateTime startTime)
    {
        var time = TimeZoneHelper.ToTbilisi(startTime);
        return $"გამარჯობა {firstName}! შეგახსენებთ, რომ ხვალ {time:HH:mm} საათზე გაქვთ ვიზიტი TLine-ში. მისამართი: ვახუშტის ქუჩა 10.";
    }

    // 2 საათით ადრე შეხსენება
    public static string HoursBefore(string firstName, DateTime startTime)
    {
        var time = TimeZoneHelper.ToTbilisi(startTime);
        return $"გამარჯობა {firstName}! შეგახსენებთ, რომ დღეს {time:HH:mm} საათზე გაქვთ ვიზიტი TLine-ში. მისამართი: ვახუშტის ქუჩა 10.";
    }
}
```

### ქართული SMS - სიმბოლოების ლიმიტი

- Standard SMS: 160 სიმბოლო (Latin)
- ქართული SMS: 70 სიმბოლო (UCS-2 encoding)
- 2+ ნაწილიანი: 67 სიმბოლო/ნაწილი
- **შენიშვნა:** ქართული ტექსტი UCS-2 იყენებს, ამიტომ SMS ტექსტი მოკლე უნდა იყოს

### არასწორი მაგალითი

```csharp
// არა - სინქრონული SMS გაგზავნა
public void SendSms(string to, string message) { ... }

// არა - reminder-ების ხელით გაგზავნა controller-იდან
[HttpPost("send")]
public async Task SendReminder(int appointmentId) { ... }

// არა - ინგლისური SMS ტექსტი
var message = $"Hello {firstName}! Your appointment is tomorrow.";

// არა - UTC დრო SMS-ში (Asia/Tbilisi უნდა)
return $"ხვალ {startTime:HH:mm} საათზე";  // UTC დროა!
```

## როდის გამოვიყენო?

როცა SMS/Twilio ინტეგრაციას ან შეხსენებების ლოგიკას წერ.
