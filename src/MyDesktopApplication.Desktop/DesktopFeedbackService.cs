using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Audio;

namespace MyDesktopApplication.Desktop;

public sealed partial class DesktopFeedbackService : IFeedbackService
{
    private const uint SndAsync = 0x0001;
    private const uint SndNodefault = 0x0002;
    private const uint SndFilename = 0x00020000;

    private static readonly string[] LinuxPlayers = ["pw-play", "paplay", "aplay"];

    private readonly ConcurrentDictionary<FeedbackCue, string> _files = new();
    private readonly Lazy<string?> _player = new(FindPlayer);

    public void Play(FeedbackCue cue, FeedbackChannels channels)
    {
        if (channels.HasFlag(FeedbackChannels.Sound))
            _ = Task.Run(() => PlaySound(cue));
    }

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PlaySoundFile(string? fileName, IntPtr module, uint flags);

    private void PlaySound(FeedbackCue cue)
    {
        try
        {
            var path = _files.GetOrAdd(cue, WriteWav);
            if (OperatingSystem.IsWindows())
                PlaySoundFile(path, IntPtr.Zero, SndFilename | SndAsync | SndNodefault);
            else if (_player.Value is { } player)
                Launch(player, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception
            or InvalidOperationException)
        {
            Trace.TraceWarning("Could not play {0}: {1}", cue, ex.Message);
        }
    }

    private static string WriteWav(FeedbackCue cue)
    {
        var directory = Path.Combine(Path.GetTempPath(), "countryquiz-sounds");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, ToneSynthesizer.GetFileName(cue));
        File.WriteAllBytes(path, ToneSynthesizer.ForCue(cue));
        return path;
    }

    private static string? FindPlayer()
    {
        if (OperatingSystem.IsMacOS())
            return "afplay";

        var folders = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        return LinuxPlayers.FirstOrDefault(player =>
            folders.Any(folder => File.Exists(Path.Combine(folder, player))));
    }

    private static void Launch(string player, string path)
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = player,
            ArgumentList = { path },
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        });
    }
}
