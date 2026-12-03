using LiveLingo.Core.Desktop;
using Microsoft.Win32;

namespace LiveLingo.Desktop.Windows;

/// <summary>根据当前运行位置及当前账户的 Velopack 安装记录查找既有配置。</summary>
internal static class ManagedSettingsLocation
{
    /// <summary>优先查找正在运行的托管安装，再查当前账户登记的安装目录。</summary>
    /// <param name="contentRoot">当前程序内容目录。</param><returns>现有设置文件的完整路径，找不到时为空。</returns>
    internal static string? Find(string contentRoot)
    {
        var current = new DirectoryInfo(contentRoot);
        if (current.Name.Equals("current", StringComparison.OrdinalIgnoreCase) &&
            FindInInstallation(current.Parent?.FullName) is { } found) return found;

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LiveLingo");
            return FindInInstallation(key?.GetValue("InstallLocation") as string);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return null;
        }
    }

    /// <summary>只从可识别的托管安装查找其 data 目录，以及 app 布局旁的共享 data 目录。</summary>
    /// <param name="installRoot">可能的 Velopack 安装根。</param><returns>该安装关联的首个现有配置路径。</returns>
    internal static string? FindInInstallation(string? installRoot)
    {
        if (string.IsNullOrWhiteSpace(installRoot) || !DesktopSettings.IsLocalAbsolutePath(installRoot)) return null;
        var root = new DirectoryInfo(installRoot);
        if (!File.Exists(Path.Combine(root.FullName, "Update.exe")) ||
            !File.Exists(Path.Combine(root.FullName, "current", "LiveLingo.Desktop.Windows.exe"))) return null;

        var local = Path.Combine(root.FullName, "data", "settings.json");
        if (File.Exists(local)) return local;
        if (root.Parent is not { Parent: { } shared } app || !app.Name.Equals("app", StringComparison.OrdinalIgnoreCase)) return null;
        var adjacent = Path.Combine(shared.FullName, "data", "settings.json");
        return File.Exists(adjacent) ? adjacent : null;
    }
}
