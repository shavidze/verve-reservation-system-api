# ENTITY_CONVENTIONS

## Domain Entities

### BaseEntity

```csharp
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
```

### Entity Pattern

```csharp
public class Client : BaseEntity
{
    // Scalar properties
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Notes { get; set; }

    // Navigation properties
    public ICollection<Appointment> Appointments { get; set; } = [];
}

public class Appointment : BaseEntity
{
    // Foreign keys
    public int ClientId { get; set; }
    public int ServiceId { get; set; }

    // Scalar properties
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    public string? Notes { get; set; }

    // Navigation properties
    public Client Client { get; set; } = null!;
    public Service Service { get; set; } = null!;
    public ICollection<SmsReminder> SmsReminders { get; set; } = [];
}
```

### Setting (არ იყენებს BaseEntity-ს)

```csharp
public class Setting
{
    public string Key { get; set; } = string.Empty;   // PK
    public string Value { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
}
```

### Enums

```csharp
public enum AppointmentStatus { Scheduled, Completed, Cancelled, NoShow }
public enum ReminderType { DayBefore, HoursBefore }
public enum ReminderStatus { Pending, Queued, Sent, Failed, Cancelled }
```

### წესები

- `string.Empty` - required strings default
- `null!` - navigation properties trust assertion
- `[]` - collection properties
- Enum default: `= AppointmentStatus.Scheduled`

## როდის გამოვიყენო?

როცა Entity-ს ქმნი Domain/Entities/ ფოლდერში.
