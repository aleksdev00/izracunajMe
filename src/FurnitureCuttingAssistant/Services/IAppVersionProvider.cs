namespace FurnitureCuttingAssistant.Services;

public interface IAppVersionProvider
{
    string Version { get; }
    int VersionCode { get; }
}

#if ANDROID
public sealed class MauiAppVersionProvider : IAppVersionProvider
{
    public string Version => AppInfo.Current.VersionString;
    public int VersionCode => int.TryParse(AppInfo.Current.BuildString, out var value) ? value : 0;
}
#endif
