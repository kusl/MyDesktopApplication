namespace MyDesktopApplication.Core.Interfaces;

public interface IMonotonicIdGenerator
{
    Guid Next();

    Guid Next(DateTimeOffset timestamp);
}
