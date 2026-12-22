namespace MyDesktopApplication.Shared.Services;

public sealed class Celebration : EventArgs
{
    public Celebration(string message, int intensity = 1)
    {
        Message = message;
        Intensity = intensity;
    }

    public string Message { get; }
    public int Intensity { get; }
}

public interface ICelebrationSource
{
    event EventHandler<Celebration>? Celebrated;
}
