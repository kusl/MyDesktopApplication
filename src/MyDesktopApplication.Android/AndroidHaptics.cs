using Android.Content;
using Android.OS;
using MyDesktopApplication.Core.Interfaces;
using Application = Android.App.Application;
using Primitive = Android.OS.VibrationEffectCompositionPrimitive;

namespace MyDesktopApplication.Android;

internal sealed class AndroidHaptics
{
    private const int NoRepeat = -1;

    private readonly Vibrator? _vibrator = ResolveVibrator();
    private readonly bool _hasPrimitives;

    public AndroidHaptics()
    {
        _hasPrimitives = OperatingSystem.IsAndroidVersionAtLeast(31)
            && _vibrator is { HasVibrator: true } vibrator
            && vibrator.AreAllPrimitivesSupported(
                (int)Primitive.Click,
                (int)Primitive.Tick,
                (int)Primitive.QuickRise,
                (int)Primitive.Thud);
    }

    public void Play(FeedbackCue cue)
    {
        if (_vibrator is not { HasVibrator: true } vibrator)
            return;

        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
                vibrator.Vibrate(CreateEffect(vibrator, cue));
            else
                VibrateLegacy(vibrator, GetWaveform(cue).Timings);
        }
        catch (Java.Lang.RuntimeException ex)
        {
            global::Android.Util.Log.Warn("CountryQuiz", $"Vibration failed: {ex.Message}");
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
    private VibrationEffect? CreateEffect(Vibrator vibrator, FeedbackCue cue)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(31) && _hasPrimitives)
            return Compose(cue);
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
            return VibrationEffect.CreatePredefined(GetPredefined(cue));

        var (timings, amplitudes) = GetWaveform(cue);
        return vibrator.HasAmplitudeControl
            ? VibrationEffect.CreateWaveform(timings, amplitudes, NoRepeat)
            : VibrationEffect.CreateWaveform(timings, NoRepeat);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("android31.0")]
    private static VibrationEffect Compose(FeedbackCue cue)
    {
        (Primitive Primitive, float Scale, int Delay)[] steps = cue switch
        {
            FeedbackCue.Correct or FeedbackCue.Like => [(Primitive.QuickRise, 0.7f, 0), (Primitive.Click, 1f, 60)],
            FeedbackCue.Milestone or FeedbackCue.Success =>
                [(Primitive.QuickRise, 0.8f, 0), (Primitive.Click, 1f, 60), (Primitive.Click, 0.8f, 90)],
            FeedbackCue.Match => [(Primitive.Tick, 0.8f, 0), (Primitive.Tick, 1f, 80)],
            FeedbackCue.Incorrect => [(Primitive.Thud, 1f, 0), (Primitive.Thud, 0.8f, 90)],
            FeedbackCue.Dislike => [(Primitive.Thud, 0.6f, 0), (Primitive.Thud, 0.4f, 80)],
            _ => [(Primitive.Click, 0.6f, 0)]
        };

        var composition = VibrationEffect.StartComposition();
        foreach (var (primitive, scale, delay) in steps)
            composition.AddPrimitive((int)primitive, scale, delay);
        return composition.Compose();
    }

    [System.Runtime.Versioning.SupportedOSPlatform("android29.0")]
    private static int GetPredefined(FeedbackCue cue) => cue switch
    {
        FeedbackCue.Correct or FeedbackCue.Like => VibrationEffect.EffectHeavyClick,
        FeedbackCue.Tap => VibrationEffect.EffectClick,
        FeedbackCue.Dislike => VibrationEffect.EffectTick,
        _ => VibrationEffect.EffectDoubleClick
    };

    private static (long[] Timings, int[] Amplitudes) GetWaveform(FeedbackCue cue) => cue switch
    {
        FeedbackCue.Correct or FeedbackCue.Like => ([0, 30, 60, 50], [0, 160, 0, 255]),
        FeedbackCue.Milestone or FeedbackCue.Success => ([0, 30, 50, 40, 60, 60], [0, 140, 0, 200, 0, 255]),
        FeedbackCue.Match => ([0, 15, 80, 15], [0, 180, 0, 220]),
        FeedbackCue.Incorrect => ([0, 60, 70, 60], [0, 255, 0, 200]),
        FeedbackCue.Dislike => ([0, 40, 60, 30], [0, 160, 0, 110]),
        _ => ([0, 10], [0, 100])
    };

    private static void VibrateLegacy(Vibrator vibrator, long[] timings)
    {
#pragma warning disable CA1422, CS0618
        vibrator.Vibrate(timings, NoRepeat);
#pragma warning restore CA1422, CS0618
    }

    private static Vibrator? ResolveVibrator()
    {
        var context = Application.Context;
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            return (context.GetSystemService(Context.VibratorManagerService) as VibratorManager)?.DefaultVibrator;

#pragma warning disable CA1422, CS0618
        return context.GetSystemService(Context.VibratorService) as Vibrator;
#pragma warning restore CA1422, CS0618
    }
}
