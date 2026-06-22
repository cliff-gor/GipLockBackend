using GipLock.Domain.Enums;

namespace GipLock.Domain.Entities;

public class AccessLog
{
    public long Id { get; set; }
    public Guid DeviceId { get; set; }
    public Guid? UserId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public TriggerType TriggerType { get; set; }
    public bool Success { get; set; }
    public string? Details { get; set; }

    public Device Device { get; set; } = null!;
    public User? User { get; set; }
}
