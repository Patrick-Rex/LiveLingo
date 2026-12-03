using LiveLingo.Desktop.Windows;
using LiveLingo.Runtime.Storage;

namespace LiveLingo.Windows.Tests;

/// <summary>验证托管安装配置的发现、默认目录优先级与原文件保留。</summary>
public sealed class ManagedSettingsLocationTests
{
    /// <summary>从含空格及中文的安装位置发现配置，跳过无托管标记的目录，并验证后续保存位置。</summary>
    /// <returns>临时托管安装及独立用户配置的读写验证任务。</returns>
    [Fact]
    public async Task ManagedInstallationResolvesExistingSettingsWithoutAnAccountFile()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var token = TestContext.Current.CancellationToken;
            var install = root.CreateSubdirectory(Path.Combine("自定义 位置", "app", "字幕工具"));
            var current = install.CreateSubdirectory("current");
            var shared = Path.Combine(install.Parent!.Parent!.FullName, "data", "settings.json");
            var account = Path.Combine(root.FullName, "账户", "settings.json");
            var sharedStore = new DesktopSettingsStore(shared);
            await sharedStore.SaveAsync(new() { FontSize = 37 }, token);
            Assert.Null(ManagedSettingsLocation.FindInInstallation(install.FullName));
            await File.WriteAllTextAsync(Path.Combine(install.FullName, "Update.exe"), "", token);
            await File.WriteAllTextAsync(Path.Combine(current.FullName, "LiveLingo.Desktop.Windows.exe"), "", token);
            Assert.Equal(shared, ManagedSettingsLocation.Find(current.FullName + Path.DirectorySeparatorChar));
            var local = Path.Combine(install.FullName, "data", "settings.json");
            await new DesktopSettingsStore(local).SaveAsync(new() { FontSize = 32 }, token);
            Assert.Equal(local, ManagedSettingsLocation.FindInInstallation(install.FullName));
            var store = new DesktopSettingsStore(account, legacyPath: ManagedSettingsLocation.Find(current.FullName));
            var found = await store.LoadAsync(token);
            Assert.Null(found.Error);
            Assert.Equal(32, found.Settings.FontSize);
            Assert.False(File.Exists(account));
            await store.SaveAsync(found.Settings with { FontSize = 41 }, token);
            Assert.Equal(41, (await store.LoadAsync(token)).Settings.FontSize);
            Assert.Equal(32, (await new DesktopSettingsStore(local).LoadAsync(token)).Settings.FontSize);
            Assert.Equal(37, (await sharedStore.LoadAsync(token)).Settings.FontSize);
        }
        finally { root.Delete(recursive: true); }
    }
}
