using Android.Content;
using Android.Content.PM;
using Android.Provider;
using MyDesktopApplication.Core.Interfaces;
using Application = Android.App.Application;
using Permissions = Android.Manifest.Permission;
using Uri = Android.Net.Uri;

namespace MyDesktopApplication.Android;

public sealed class AndroidPermissionService : IPermissionService
{
    private const int RequestCode = 7301;
    private const int ActivityRecognitionApi = 29;

    public bool IsSupported => true;

    public bool HasMissingPermissions => !HasLocation || !HasActivityRecognition;

    public static bool HasFineLocation => IsGranted(Permissions.AccessFineLocation);

    public static bool HasLocation => HasFineLocation || IsGranted(Permissions.AccessCoarseLocation);

    public static bool HasActivityRecognition
        => !OperatingSystem.IsAndroidVersionAtLeast(ActivityRecognitionApi) || IsGranted(Permissions.ActivityRecognition);

    public async Task RequestAsync(CancellationToken ct = default)
    {
        if (MainActivity.Current is not { } activity)
            return;

        List<string> requested = [];
        if (!HasLocation)
            requested.AddRange([Permissions.AccessFineLocation, Permissions.AccessCoarseLocation]);
        if (OperatingSystem.IsAndroidVersionAtLeast(ActivityRecognitionApi) && !HasActivityRecognition)
            requested.Add(Permissions.ActivityRecognition);
        if (requested.Count == 0)
            return;

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Action<int, string[], Permission[]> onResult = (code, _, _) =>
        {
            if (code == RequestCode)
                completion.TrySetResult();
        };

        activity.RequestPermissionsResult += onResult;
        try
        {
            activity.RequestPermissions([.. requested], RequestCode);
            await completion.Task.WaitAsync(ct);
        }
        finally
        {
            activity.RequestPermissionsResult -= onResult;
        }
    }

    public void OpenSystemSettings()
    {
        var context = Application.Context;
        var intent = new Intent(
            Settings.ActionApplicationDetailsSettings,
            Uri.FromParts("package", context.PackageName, null));
        intent.AddFlags(ActivityFlags.NewTask);
        context.StartActivity(intent);
    }

    private static bool IsGranted(string permission)
        => Application.Context.CheckSelfPermission(permission) == Permission.Granted;
}
