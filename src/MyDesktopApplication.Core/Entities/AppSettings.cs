namespace MyDesktopApplication.Core.Entities;

public class AppSettings : EntityBase
{
    public string UserId { get; set; } = "default";
    public bool SoundEnabled { get; set; } = true;
    public bool HapticsEnabled { get; set; } = true;
    public bool ReduceMotion { get; set; }
    public bool CaptureContextEnabled { get; set; } = true;
    public bool PermissionsAsked { get; set; }

    public void CopyFrom(AppSettings other)
    {
        ArgumentNullException.ThrowIfNull(other);
        SoundEnabled = other.SoundEnabled;
        HapticsEnabled = other.HapticsEnabled;
        ReduceMotion = other.ReduceMotion;
        CaptureContextEnabled = other.CaptureContextEnabled;
        PermissionsAsked = other.PermissionsAsked;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
