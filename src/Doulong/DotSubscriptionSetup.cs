#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Doulong;

internal static class DotSubscriptionSetup
{
    private const string HostName = "com.doulong.community_bubble";
    private const string RegistryPath = @"Software\Microsoft\Edge\NativeMessagingHosts\" + HostName;
    private static string Bundle => Path.Combine(AppContext.BaseDirectory, "DotSubscription");
    private static string Extension => Path.Combine(Bundle, "edge");
    private static string Host => Path.Combine(Bundle, "host", "DoulongCommunityBrowserHost.exe");

    internal static string? ParseRoom(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var url)
            || url.Scheme != "https" || url.Host != "chatgpt.com" || !url.IsDefaultPort
            || url.UserInfo.Length != 0 || url.Fragment.Length != 0) return null;

        string path = url.AbsolutePath.TrimEnd('/');
        string[] ids;
        try
        {
            ids = url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part.Split('=', 2))
                .Where(p => Uri.UnescapeDataString(p[0]) == "id")
                .Select(p => p.Length == 2 ? Uri.UnescapeDataString(p[1]) : "")
                .ToArray();
            string? id = path == "/dots" && ids.Length == 1 ? ids[0]
                : path.StartsWith("/dots/", StringComparison.Ordinal) && ids.Length == 0
                    ? Uri.UnescapeDataString(path[6..]) : null;
            return id is not null && Regex.IsMatch(id, @"\A[A-Za-z0-9_~-]{6,180}\z") ? id : null;
        }
        catch (UriFormatException) { return null; }
    }

    internal static bool ValidExtensionId(string value) =>
        Regex.IsMatch(value.Trim(), @"\A[a-p]{32}\z", RegexOptions.CultureInvariant);

    private static void RequireNotLinked(string path, bool directory)
    {
        if (!Path.Exists(path)) return;
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReparsePoint) != 0
            || ((attributes & FileAttributes.Directory) != 0) != directory)
            throw new InvalidOperationException("本机配置位置不符合预期，没有继续写入。");
    }

    private static void AtomicWrite(string file, string contents)
    {
        string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(contents);
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, file, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    private static string VerifyRegistrationLocation()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DoulongCommunityWebBubble");
        RequireNotLinked(dir, directory: true);
        string manifest = Path.Combine(dir, "edge-host.json");
        RequireNotLinked(manifest, directory: false);
        RequireNotLinked(Path.Combine(dir, "binding.json"), directory: false);
        using var existing = Registry.CurrentUser.OpenSubKey(RegistryPath);
        if (existing is not null && !string.Equals(existing.GetValue("") as string, manifest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("同名接收端已经有其他配置，未覆盖。");
        return dir;
    }

    private static void Save(string url, string id)
    {
        string? room = ParseRoom(url);
        if (room is null) throw new InvalidOperationException("请粘贴 Edge 地址栏里这条 Dot 私聊的完整地址。");
        if (!ValidExtensionId(id)) throw new InvalidOperationException("请输入 Edge 扩展卡片上 32 位的扩展 ID。");
        if (!File.Exists(Host) || !File.Exists(Path.Combine(Extension, "manifest.json")))
            throw new InvalidOperationException("这份游戏缺少随包的扩展或本机接收程序，请保留完整发布目录。");
        RequireNotLinked(Bundle, directory: true);
        RequireNotLinked(Extension, directory: true);
        RequireNotLinked(Path.Combine(Bundle, "host"), directory: true);
        RequireNotLinked(Host, directory: false);
        var dir = VerifyRegistrationLocation();
        Directory.CreateDirectory(dir);
        string manifest = Path.Combine(dir, "edge-host.json");
        var origin = "chrome-extension://" + id.Trim() + "/";
        AtomicWrite(manifest, JsonSerializer.Serialize(new
        {
            name = HostName, description = "Doulong community: local bubble only", path = Host,
            type = "stdio", allowed_origins = new[] { origin }
        }));
        AtomicWrite(Path.Combine(dir, "binding.json"), JsonSerializer.Serialize(new
        {
            Room = room, ExtensionOrigin = origin
        }));
        using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
        key.SetValue("", manifest, RegistryValueKind.String);
        if (!string.Equals(key.GetValue("") as string, manifest, StringComparison.Ordinal))
            throw new InvalidOperationException("Edge 接收端注册未能确认。");
    }

    private static void Disconnect()
    {
        string dir = VerifyRegistrationLocation();
        Registry.CurrentUser.DeleteSubKey(RegistryPath, throwOnMissingSubKey: false);
        if (File.Exists(Path.Combine(dir, "binding.json"))) File.Delete(Path.Combine(dir, "binding.json"));
        if (File.Exists(Path.Combine(dir, "edge-host.json"))) File.Delete(Path.Combine(dir, "edge-host.json"));
    }

    private static void OpenEdgeExtensions()
    {
        string relative = Path.Combine("Microsoft", "Edge", "Application", "msedge.exe");
        var edge = new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles,
            Environment.SpecialFolder.LocalApplicationData }.Select(Environment.GetFolderPath)
            .Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => Path.Combine(p, relative))
            .FirstOrDefault(File.Exists);
        if (edge is null) throw new InvalidOperationException("没找到 Microsoft Edge，请先安装 Edge。");
        var start = new ProcessStartInfo(edge) { UseShellExecute = false };
        start.ArgumentList.Add("edge://extensions/");
        using var shell = Process.Start(start);
    }

    private static void OpenFolder()
    {
        if (!Directory.Exists(Extension) || !File.Exists(Path.Combine(Extension, "manifest.json")))
            throw new InvalidOperationException("找不到随包的扩展目录。");
        var link = new ProcessStartInfo(Extension) { UseShellExecute = true };
        using var shell = Process.Start(link);
    }

    internal static int CheckUi()
    {
        const string room = "demo-dot-room";
        if (ParseRoom("https://chatgpt.com/dots/" + room) != room ||
            ParseRoom("https://chatgpt.com/dots?id=" + room) != room ||
            ParseRoom("https://chatgpt.com/dots?id=" + room + "&%69d=other") != null ||
            ParseRoom("https://chatgpt.com.example/dots/" + room) != null ||
            ParseRoom("https://example@chatgpt.com/dots/" + room) != null ||
            ParseRoom("https://chatgpt.com/dots/" + room + "#other") != null ||
            ValidExtensionId(new string('q', 32)) || !ValidExtensionId(new string('a', 32))) return 10;
        foreach (string file in new[] { Host, Path.Combine(Extension, "manifest.json"), Path.Combine(Extension, "watch.js") })
            if (!File.Exists(file)) return 11;
        var window = Build();
        window.ShowActivated = false;
        window.Show();
        window.UpdateLayout();
        var ids = ((StackPanel)((ScrollViewer)window.Content).Content).Children.OfType<Panel>()
            .SelectMany(panel => panel.Children.OfType<Button>())
            .Select(System.Windows.Automation.AutomationProperties.GetAutomationId).ToArray();
        bool correct = new[] { "OpenDotEdgeAddons", "OpenBundledDotExtension", "RegisterDotReceiver", "UnregisterDotReceiver" }.All(ids.Contains);
        window.Close();
        return correct ? 0 : 12;
    }

    internal static Window Build(Window? owner = null)
    {
        var window = new Window
        {
            Title = "订阅 Dot 消息", Width = 465, MaxHeight = SystemParameters.WorkArea.Height - 38,
            MinWidth = 400, SizeToContent = SizeToContent.Height, ShowInTaskbar = false,
            WindowStartupLocation = owner is { IsVisible: true }
                ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            Background = new SolidColorBrush(Color.FromRgb(250, 245, 255))
        };
        if (owner is { IsVisible: true }) window.Owner = owner;
        var stack = new StackPanel { Margin = new Thickness(19), Background = Brushes.Transparent };
        var scroller = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        window.Content = scroller;

        TextBlock Label(string text, double size = 13)
        {
            var t = new TextBlock { Text = text, FontSize = size, Foreground = new SolidColorBrush(Color.FromRgb(76, 48, 106)),
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 7) };
            stack.Children.Add(t);
            return t;
        }
        var title = Label("订阅 Dot 消息", 23); title.FontWeight = FontWeights.Bold;
        Label("只把你选中私聊的新回复同步给本机豆龙，不发送聊天消息。");
        Label("① 在 Edge 安装扩展：开发人员模式 → 加载解压缩的扩展 → 选豆龙扩展文件夹。这个步骤需要你亲自确认 Edge 的 ChatGPT 网页权限。");
        var actions = new WrapPanel { Margin = new Thickness(0, 0, 0, 7) };
        stack.Children.Add(actions);
        Label("② 粘贴该私聊的网址，以及 Edge 扩展卡片上的 ID。");
        var address = new TextBox { MinHeight = 27, Margin = new Thickness(0, 0, 0, 8), MaxLength = 500 };
        System.Windows.Automation.AutomationProperties.SetName(address, "Dot 私聊地址");
        stack.Children.Add(address);
        var extensionId = new TextBox { MinHeight = 27, Margin = new Thickness(0, 0, 0, 8), MaxLength = 48 };
        System.Windows.Automation.AutomationProperties.SetName(extensionId, "Edge 扩展 ID");
        stack.Children.Add(extensionId);
        var controls = new WrapPanel { Margin = new Thickness(0, 0, 0, 7) };
        stack.Children.Add(controls);
        Label("③ 在 Edge 打开绑定的 Dot 私聊，就会自动同步新回复，不用按快捷键或点扩展。");
        var status = Label(CommunityBubble.Binding.Load() is null ? "未配置本机接收端。" : "已有本机配置。打开绑定的私聊即可等待新回复。");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);

        void ActionButton(Panel area, string text, Action click, string? automation = null)
        {
            var button = new Button { Content = text, Padding = new Thickness(11, 5, 11, 5),
                Background = new SolidColorBrush(Color.FromRgb(238, 223, 252)), Margin = new Thickness(0, 0, 7, 5) };
            if (automation is not null) System.Windows.Automation.AutomationProperties.SetAutomationId(button, automation);
            button.Click += (_, _) =>
            {
                try { click(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception or System.Runtime.InteropServices.ExternalException)
                {
                    status.Text = ex is InvalidOperationException ? ex.Message : "操作未完成，请检查浏览器和本机权限。";
                }
            };
            area.Children.Add(button);
        }

        ActionButton(actions, "打开 Edge 扩展页", OpenEdgeExtensions, "OpenDotEdgeAddons");
        ActionButton(actions, "打开扩展文件夹", OpenFolder, "OpenBundledDotExtension");
        ActionButton(actions, "复制文件夹位置", () =>
        {
            if (!Directory.Exists(Extension)) throw new InvalidOperationException("找不到随包的扩展目录。");
            Clipboard.SetText(Extension);
            status.Text = "已复制扩展目录。";
        });
        ActionButton(controls, "配置本机接收", () =>
        {
            Save(address.Text, extensionId.Text);
            status.Text = "本机接收已配置。打开绑定的私聊即可，收到一条新回复后才算连通。";
        }, "RegisterDotReceiver");
        ActionButton(controls, "解除本机配置", () =>
        {
            Disconnect();
            status.Text = "本机接收已关闭。若想卸载扩展，可以在 Edge 里移除。";
        }, "UnregisterDotReceiver");
        return window;
    }
}
