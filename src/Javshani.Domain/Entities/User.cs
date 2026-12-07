namespace Javshani.Domain.Entities;

using Javshani.Domain.Enums;

public class User : BaseEntity
{
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Admin;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
