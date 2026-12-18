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
    private const string EdgeExtensionsUrl = "edge://extensions/";
    private const string DotWebEntry = "https://chatgpt.com/auth/login?next=%2Fdots";
    private static readonly string[] ExtensionFiles = ["manifest.json", "watch.js", "local.js", "panel.html", "panel.js"];
    private static string Extension => ExtensionFolderFor(AppContext.BaseDirectory);
    internal static string ExtensionFolderFor(string installDirectory) => Path.Combine(installDirectory, "DotSubscription", "edge");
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
        if (!File.Exists(Host))
            throw new InvalidOperationException("这份游戏缺少随包的扩展或本机接收程序，请保留完整发布目录。");
        RequireNotLinked(Bundle, directory: true);
        VerifyPackagedExtension();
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

    private static void VerifyPackagedExtension()
    {
        RequireNotLinked(Bundle, directory: true);
        RequireNotLinked(Extension, directory: true);
        foreach (string name in ExtensionFiles)
        {
            string file = Path.Combine(Extension, name);
            if (!File.Exists(file))
                throw new InvalidOperationException("这份包缺少豆龙扩展文件。请解压完整发布包，不要只复制 EXE。");
            RequireNotLinked(file, directory: false);
        }
    }

    private static void OpenFolder()
    {
        VerifyPackagedExtension();
        var link = new ProcessStartInfo(Extension) { UseShellExecute = true };
        using var shell = Process.Start(link);
    }

    private static void OpenDotWeb(string address)
    {
        if (!string.Equals(address, DotWebEntry, StringComparison.Ordinal))
            throw new InvalidOperationException("只能打开官方 Dot 网页入口。");
        string relative = Path.Combine("Microsoft", "Edge", "Application", "msedge.exe");
        string? edge = new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles,
            Environment.SpecialFolder.LocalApplicationData }.Select(Environment.GetFolderPath)
            .Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => Path.Combine(p, relative))
            .FirstOrDefault(File.Exists);
        if (edge is null) throw new InvalidOperationException("没找到 Microsoft Edge。请安装 Edge 后再打开 Dot 网页版。");
        var start = new ProcessStartInfo(edge) { UseShellExecute = false };
        start.ArgumentList.Add(DotWebEntry);
        using var browser = Process.Start(start);
        if (browser is null) throw new InvalidOperationException("没能启动 Edge。请在 Edge 打开 chatgpt.com，选择自己的 Dot。");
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
        if (!File.Exists(Host) || ExtensionFiles.Any(name => !File.Exists(Path.Combine(Extension, name)))) return 11;
        string fakeInstall = Path.Combine(Path.GetTempPath(), "任意玩家的游戏目录");
        if (ExtensionFolderFor(fakeInstall) != Path.Combine(fakeInstall, "DotSubscription", "edge")) return 21;
        int folder = 0, copy = 0, saves = 0, removals = 0;
        bool configured = false;
        var openedUrls = new System.Collections.Generic.List<string>();
        var hints = new System.Collections.Generic.List<string?>();
        string fakeId = new('a', 32);
        string fakeAddress = "https://chatgpt.com/dots/" + room;
        var mock = new SetupActions(() => folder++, () => copy++, (url, id) =>
        {
            if (url != fakeAddress || id != fakeId) throw new InvalidOperationException("invalid fixture");
            saves++;
            configured = true;
        }, () => { removals++; configured = false; }, () => configured, openedUrls.Add);
        var window = Build(bubble: hints.Add, workflow: mock);
        window.ShowActivated = false;
        window.Show();
        window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
        window.UpdateLayout();
        var items = ((StackPanel)((ScrollViewer)window.Content).Content).Children;
        var buttons = items.OfType<Panel>().SelectMany(x => x.Children.OfType<Button>())
            .ToDictionary(System.Windows.Automation.AutomationProperties.GetAutomationId);
        var fields = items.OfType<TextBox>().ToArray();
        bool correct = new[] { "OpenBundledDotExtension", "CopyDotExtensionPath", "OpenDotWeb", "RegisterDotReceiver", "UnregisterDotReceiver" }
            .All(buttons.ContainsKey) && !buttons.ContainsKey("OpenDotEdgeAddons") && !buttons.ContainsKey("CopyDotEdgeAddress")
            && new[] { "① " + InstallStep, "② " + WebStep, "③ " + BindStep, "④ " + TestStep }.All(step => items.OfType<TextBlock>().Any(x => x.Text == step)) && fields.Length == 2;
        if (!correct || hints.LastOrDefault() != InstallHint || !InstallHint.Contains(EdgeExtensionsUrl)) { window.Close(); return 12; }
        void Click(string id) => buttons[id].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Click("OpenDotWeb");
        if (configured || openedUrls.Count != 1 || openedUrls[0] != "https://chatgpt.com/auth/login?next=%2Fdots"
            || hints[^1] != DotWebHint) { window.Close(); return 24; }
        Click("OpenBundledDotExtension"); Click("CopyDotExtensionPath");
        if (folder != 1 || copy != 1 || !hints[^1]!.Contains("选择文件夹")) { window.Close(); return 13; }
        Click("RegisterDotReceiver");
        if (configured || hints[^1] != "invalid fixture") { window.Close(); return 14; }
        fields[0].Text = fakeAddress;
        if (!hints[^1]!.Contains("第二格")) { window.Close(); return 15; }
        fields[1].Text = fakeId;
        if (hints[^1] != SaveHint) { window.Close(); return 16; }
        Click("RegisterDotReceiver");
        if (saves != 1 || hints[^1] != RefreshAfterBindingHint || !configured) { window.Close(); return 17; }
        Click("OpenDotWeb");
        if (!configured || openedUrls.Count != 2 || openedUrls[0] != openedUrls[1]) { window.Close(); return 25; }
        Click("UnregisterDotReceiver");
        if (removals != 1 || hints[^1] != RemoveHint || configured) { window.Close(); return 18; }
        bool rendered = PetWindow.CheckDotSubscriptionHintBubble();
        window.Close();
        return hints[^1] is not null ? 19 : !rendered ? 20 : CheckHelpEntry() ? 0 : 22;
    }

    private const string HelpTitle = "Dot 接入说明";

    internal static MenuItem[] SettingsEntries(Action openHelp, Action openSubscription)
    {
        MenuItem Entry(string title, string automationId, Action action)
        {
            var item = new MenuItem { Header = title };
            System.Windows.Automation.AutomationProperties.SetAutomationId(item, automationId);
            item.Click += (_, _) => action();
            return item;
        }
        return [Entry(HelpTitle, "OpenDotIntegrationHelp", openHelp),
                Entry("订阅 Dot 消息", "OpenDotSubscription", openSubscription)];
    }

    private static readonly (string Heading, string Body)[] GuideSections =
    [
        ("① 在 Edge 加载扩展", InstallStep),
        ("② 打开 Dot 网页版并复制网址", WebStep),
        ("③ 复制扩展 ID，配置一次", BindStep),
        ("④ 回到私聊，确认自动同步", TestStep),
        ("同步什么", "只把这条私聊的新助手回复、可读的图片预览和附件入口同步到本机。不转发你发的话，也不补发历史。如果旅行故事或自拍已发在该私聊，它就和普通回复一样同步。"),
        ("原有 Dot 联动", "ChatGPT 的「电脑和应用」授权不等于豆龙已接通。豆龙输入框直发、旅行任务、手帐提醒、主动搭话、农场和鱼塘行动回执不由网页扩展开通。已配置的旧联动照旧，各项开关独立；截图仍需单独授权。"),
        ("安全与关闭", "查看这份说明不会启动配对、授予权限或改动绑定。不需要密码、Cookie、会话令牌或 API Key。要停止网页同步，可在扩展菜单暂停，或在「订阅 Dot 消息」里解除本机配置。")
    ];

    internal static Window BuildHelp(Window? owner = null)
    {
        var panel = new StackPanel { Margin = new Thickness(21) };
        var scroll = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var help = new Window
        {
            Title = HelpTitle, Content = scroll, Width = 455, MinWidth = 365,
            SizeToContent = SizeToContent.Height, MaxHeight = Math.Max(350, SystemParameters.WorkArea.Height - 55),
            ShowInTaskbar = false, Background = new SolidColorBrush(Color.FromRgb(250, 245, 255)),
            WindowStartupLocation = owner is { IsVisible: true } ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };
        if (owner is { IsVisible: true }) help.Owner = owner;
        var ink = new SolidColorBrush(Color.FromRgb(76, 48, 106));
        void Text(string content, double size, bool heading)
        {
            panel.Children.Add(new TextBlock { Text = content, Foreground = ink, FontSize = size,
                FontWeight = heading ? FontWeights.Bold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap,
                Margin = heading ? new Thickness(0, 8, 0, 4) : new Thickness(0, 0, 0, 5) });
        }
        Text(HelpTitle, 23, true);
        foreach (var (heading, body) in GuideSections)
        {
            Text(heading, 14, true);
            Text(body, 13, false);
        }
        return help;
    }

    private static bool CheckHelpEntry()
    {
        int helpCount = 0, setupCount = 0;
        var entries = SettingsEntries(() => helpCount++, () => setupCount++);
        entries[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        if (helpCount != 1 || setupCount != 0 || !Equals(entries[0].Header, HelpTitle)) return false;
        entries[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        if (helpCount != 1 || setupCount != 1) return false;
        var help = BuildHelp();
        var panel = (StackPanel)((ScrollViewer)help.Content).Content;
        var text = string.Join(" ", panel.Children.OfType<TextBlock>().Select(x => x.Text));
        bool ok = help.Title == HelpTitle && text.Contains("旅行") && text.Contains("手帐") &&
            text.Contains("农场") && text.Contains("鱼塘") && text.Contains("不会启动配对");
        help.Close();
        return ok;
    }

    internal sealed record SetupActions(Action OpenFolder, Action CopyPath, Action<string, string> Save,
        Action Disconnect, Func<bool> IsConfigured, Action<string> OpenWeb);

    private static readonly SetupActions LiveActions = new(OpenFolder, () =>
    {
        VerifyPackagedExtension();
        Clipboard.SetText(Extension);
    }, Save, Disconnect, () => CommunityBubble.Binding.Load() is not null, OpenDotWeb);

    private const string InstallHint = "请在 Edge 地址栏输入 " + EdgeExtensionsUrl + " 后回车。打开「开发人员模式」，点「加载解压缩的扩展」，选豆龙的扩展文件夹；如果提示授权，请亲自确认。";
    private const string InstallStep = "在 Edge 地址栏输入 " + EdgeExtensionsUrl + " 并回车。打开「开发人员模式」，点「加载解压缩的扩展」，选择随游戏附带的豆龙扩展文件夹。权限由你本人确认。";
    private const string WebStep = "在订阅窗口点「打开 Dot 网页版」。在 Edge 登录你自己的 ChatGPT 账号，选择已有的 Dot 私聊，从地址栏复制完整网址，粘贴到「Dot 私聊地址」。不用新建会话。";
    private const string BindStep = "回到 Edge 扩展页，复制豆龙扩展卡片上写着「ID」的一串字符，粘贴到「Edge 扩展 ID」，再点「配置本机接收」。";
    private const string TestStep = "每次完成绑定或重新配置后，回到刚才那条 Edge 私聊，刷新这条网页一次，再等一条新的助手回复出现在气泡里。平时打开已绑定的私聊不用再刷新，也不用按快捷键或点扩展。";
    private const string DotWebHint = "在 Edge 登录自己的 ChatGPT 账号，选一个已有的 Dot 私聊。复制地址栏的完整网址，贴进订阅窗口的「Dot 私聊地址」。";
    private const string FieldsHint = "安装好啦？把 Edge 扩展卡片上的 ID 和你已有的 Dot 私聊网址贴到订阅窗口。没登录的话，先在 Edge 登录。";
    private const string SaveHint = "两项都填好了，点一下「配置本机接收」就完成绑定。";
    private const string OpenHint = "如果还没打开绑定的 Dot 私聊，现在去 Edge 打开它。已打开就不用再点，下一条新回复会自动同步。";
    private const string RefreshAfterBindingHint = "本机配置已保存。回到刚才那条 Edge 私聊，刷新这条网页一次，再用一条新回复确认气泡。之后打开私聊就会自动同步，不用反复刷新。";
    private const string RemoveHint = "本机订阅已解除。若要卸载扩展，在 Edge 扩展页找到豆龙扩展，点「移除」。";

    internal static Window Build(Window? owner = null, Action<string?>? bubble = null, SetupActions? workflow = null)
    {
        var steps = workflow ?? LiveActions;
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
        Label("① " + InstallStep);
        var actions = new WrapPanel { Margin = new Thickness(0, 0, 0, 7) };
        stack.Children.Add(actions);
        Label("② " + WebStep);
        var webActions = new WrapPanel { Margin = new Thickness(0, 0, 0, 7) };
        stack.Children.Add(webActions);
        var address = new TextBox { MinHeight = 27, Margin = new Thickness(0, 0, 0, 8), MaxLength = 500 };
        System.Windows.Automation.AutomationProperties.SetName(address, "Dot 私聊地址");
        stack.Children.Add(address);
        Label("③ " + BindStep);
        var extensionId = new TextBox { MinHeight = 27, Margin = new Thickness(0, 0, 0, 8), MaxLength = 48 };
        System.Windows.Automation.AutomationProperties.SetName(extensionId, "Edge 扩展 ID");
        stack.Children.Add(extensionId);
        var controls = new WrapPanel { Margin = new Thickness(0, 0, 0, 7) };
        stack.Children.Add(controls);
        Label("④ " + TestStep);
        var status = Label(!steps.IsConfigured() ? "未配置本机接收端。" : "已有本机配置。打开绑定的私聊即可等待新回复。");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);

        string? currentHint = null;
        void Hint(string? message)
        {
            if (message == currentHint) return;
            currentHint = message;
            bubble?.Invoke(message);
        }
        window.Loaded += (_, _) => Hint(steps.IsConfigured() ? OpenHint : InstallHint);
        window.Closed += (_, _) => Hint(null);

        void CheckFields()
        {
            if (ParseRoom(address.Text) is not null && ValidExtensionId(extensionId.Text))
                Hint(SaveHint);
            else if (address.Text.Length > 0 && extensionId.Text.Length == 0 && ParseRoom(address.Text) is not null)
                Hint("网址填好了。再复制 Edge 扩展卡片上的 ID，贴到第二格。");
            else if (extensionId.Text.Length > 0 && address.Text.Length == 0 && ValidExtensionId(extensionId.Text))
                Hint("扩展 ID 填好了。还差一个：复制你的 Dot 私聊网址，贴到第一格。");
            else if (currentHint == SaveHint)
                Hint(FieldsHint);
        }
        address.TextChanged += (_, _) => CheckFields();
        extensionId.TextChanged += (_, _) => CheckFields();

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
                    status.Text = ex is InvalidOperationException ? ex.Message : "操作未完成，请检查本机权限。";
                    Hint(status.Text);
                }
            };
            area.Children.Add(button);
        }

        ActionButton(actions, "打开扩展文件夹", () =>
        {
            steps.OpenFolder();
            Hint("这个就是豆龙扩展文件夹。在 Edge 点「加载解压缩的扩展」，选它；出现权限确认时请亲自点允许。");
        }, "OpenBundledDotExtension");
        ActionButton(actions, "复制文件夹位置", () =>
        {
            steps.CopyPath();
            status.Text = "已复制扩展目录。";
            Hint("位置复制好啦。在 Edge 点「加载解压缩的扩展」，把它粘贴到文件夹选择器的地址栏，再点「选择文件夹」。");
        }, "CopyDotExtensionPath");
        ActionButton(webActions, "打开 Dot 网页版", () =>
        {
            steps.OpenWeb(DotWebEntry);
            status.Text = "已请求在 Edge 打开 Dot 网页版。";
            Hint(DotWebHint);
        }, "OpenDotWeb");
        ActionButton(controls, "配置本机接收", () =>
        {
            steps.Save(address.Text, extensionId.Text);
            status.Text = "本机接收已配置。请回到绑定的 Edge 私聊，刷新该网页一次再验证。";
            Hint(RefreshAfterBindingHint);
        }, "RegisterDotReceiver");
        ActionButton(controls, "解除本机配置", () =>
        {
            steps.Disconnect();
            status.Text = "本机接收已关闭。若想卸载扩展，可以在 Edge 里移除。";
            Hint(RemoveHint);
        }, "UnregisterDotReceiver");
        return window;
    }
}
