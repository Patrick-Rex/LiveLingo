using Avalonia;
using LiveLingo.Core.Desktop;
using LiveLingo.Runtime.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LiveLingo.Desktop.Windows;

/// <summary>Windows 唯一组合根；发布目录提供固定工作进程代码。</summary>
internal static class Program
{
    /// <summary>启动 UI 消息循环，返回后释放宿主，不以进程退出事件代替异步清理。</summary><param name="args">显式运行参数。</param><returns>桌面退出码。</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        var packageVersion = WindowsPackageIdentity.GetVersion();
        if (packageVersion is null) Velopack.VelopackApp.Build().SetAutoApplyOnStartup(false).Run();
        var restartArguments = args.ToArray();
        var settingsPath = Path.Combine(DesktopSettings.ResourceRoot, "data", "settings.json");
        var settingsIndex = Array.IndexOf(args, "--settings");
        if (settingsIndex >= 0)
        {
            if (settingsIndex + 1 >= args.Length || Array.LastIndexOf(args, "--settings") != settingsIndex) throw new ArgumentException("--settings 需要唯一的本地绝对文件路径。");
            settingsPath = args[settingsIndex + 1];
            args = args.Take(settingsIndex).Concat(args.Skip(settingsIndex + 2)).ToArray();
        }
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = AppContext.BaseDirectory, Args = [] });
        builder.Logging.ClearProviders();
        var verifyIndex = Array.IndexOf(args, "--verify");
        string? verificationData = null;
        if (verifyIndex >= 0)
        {
            if (verifyIndex + 1 >= args.Length || !DesktopSettings.IsLocalAbsolutePath(args[verifyIndex + 1]))
                throw new ArgumentException("验证需要本地绝对路径。");
            verificationData = args[verifyIndex + 1] + ".data";
        }
        var history = new DesktopHistory(verificationData);
        var previousSettings = settingsIndex < 0 && !File.Exists(settingsPath) ? ManagedSettingsLocation.Find(AppContext.BaseDirectory) : null;
        builder.Services.AddSingleton(history);
        builder.Services.AddSingleton(_ => new DesktopUpdates(packageVersion));
        var environment = new DesktopEnvironment(AppContext.BaseDirectory);
        builder.Services.AddSingleton<IDesktopEnvironment>(environment);
        builder.Services.AddSingleton(new DesktopSession(AppContext.BaseDirectory, history));
        builder.Services.AddSingleton<IDesktopSession>(services => services.GetRequiredService<DesktopSession>());
        builder.Services.AddSingleton<IDesktopSettingsStore>(new DesktopSettingsStore(settingsPath, packageVersion is not null
            ? new DesktopSettings { AsrBackend = ModelBackend.OpenAiCompatible, TranslationBackend = ModelBackend.OpenAiCompatible }
            : null, legacyPath: previousSettings,
            detectInitialSettings: environment.DetectInitialSettingsAsync));
        using var host = builder.Build();
        return AppBuilder.Configure(() => new DesktopApplication(host, args, restartArguments)).UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }
}
