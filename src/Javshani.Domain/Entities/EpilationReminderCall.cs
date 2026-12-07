namespace Javshani.Domain.Entities;

/// <summary>
/// ოპერატორმა დაურეკა კლიენტს განმეორებითი ეპილაციის შესახსენებლად.
/// AppointmentId — ის ეპილაციის ვიზიტი, რომლის საფუძველზეც კლიენტი სიაში მოხვდა,
/// ამიტომ შემდეგი ვიზიტის შემდეგ კლიენტი ისევ გამოჩნდება სიაში.
/// </summary>
public class EpilationReminderCall : BaseEntity
{
    public int ClientId { get; set; }
    public int AppointmentId { get; set; }
    public int? CalledByUserId { get; set; }
    public string CalledByName { get; set; } = string.Empty;

    public Client Client { get; set; } = null!;
    public Appointment Appointment { get; set; } = null!;
}
