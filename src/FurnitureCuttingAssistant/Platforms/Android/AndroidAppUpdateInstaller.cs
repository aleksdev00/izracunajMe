using Android.Content;
using Android.OS;
using Android.Provider;
using AndroidX.Core.Content;
using FurnitureCuttingAssistant.Services.Updates;

namespace FurnitureCuttingAssistant;

public sealed class AndroidAppUpdateInstaller : IAppUpdateInstaller
{
    public Task<UpdateInstallStatus> OpenInstallerAsync(string apkPath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var context = Android.App.Application.Context;
        if (OperatingSystem.IsAndroidVersionAtLeast(26) && !context.PackageManager!.CanRequestPackageInstalls())
            return Task.FromResult(UpdateInstallStatus.UnknownSourcesPermissionRequired);
        var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(context, $"{context.PackageName}.updateprovider", new Java.IO.File(apkPath));
        var intent = new Intent(Intent.ActionView).SetDataAndType(uri, "application/vnd.android.package-archive")
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.GrantReadUriPermission);
        context.StartActivity(intent);
        return Task.FromResult(UpdateInstallStatus.InstallerOpened);
    }

    public Task OpenUnknownSourcesSettingsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var context = Android.App.Application.Context;
        var intent = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Intent(Settings.ActionManageUnknownAppSources, Android.Net.Uri.Parse($"package:{context.PackageName}"))
            : new Intent(Settings.ActionSecuritySettings);
        intent.AddFlags(ActivityFlags.NewTask);
        context.StartActivity(intent);
        return Task.CompletedTask;
    }
}
