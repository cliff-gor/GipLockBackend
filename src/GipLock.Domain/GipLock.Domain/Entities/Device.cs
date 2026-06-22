namespace GipLock.Domain.Entities;

public class Device
{
    public Guid Id { get; set; }
    public string TuyaDevId { get; set; } = string.Empty;
    public string LocalKey { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeenAt { get; set; }
    public int? BatteryLevel { get; set; }

    public User Owner { get; set; } = null!;
    public ICollection<AccessLog> AccessLogs { get; set; } = new List<AccessLog>();
    public ICollection<GuestPass> GuestPasses { get; set; } = new List<GuestPass>();
}
