namespace MyDesktopApplication.Core.Interfaces;

public interface ICaptureConsent
{
    bool CaptureContextEnabled { get; }
    bool PermissionsAsked { get; }
}
