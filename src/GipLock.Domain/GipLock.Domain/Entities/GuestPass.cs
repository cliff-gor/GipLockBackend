namespace GipLock.Domain.Entities;

public class GuestPass
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public string PassCode { get; set; } = string.Empty;
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Device Device { get; set; } = null!;
}
