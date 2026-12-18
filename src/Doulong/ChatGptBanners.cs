#nullable enable
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Doulong;

// Only this app's ordinary Windows toast banner is changed. Activation, the
// notifications master switch, Action Center, and in-app dialogs are untouched.
internal static class ChatGptBanners
{
    internal const string MenuTitle = "运行时隐藏 ChatGPT 通知横幅";
    private const string Sender = @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\OpenAI.Codex_2p2nqsd0c76g0!App";
    private const string Value = "ShowBanner";
    private static string Local => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DoulongDesktopCommunity", "Notifications");
    private static string LeasePath => Path.Combine(Local, "chatgpt-banner-lease.txt");
    private static string EnabledPath => Path.Combine(Local, "mute-chatgpt-banner.enabled");
    internal static bool Requested => File.Exists(EnabledPath);
    internal static bool Supported
    {
        get
        {
            try { using var key = Registry.CurrentUser.OpenSubKey(Sender); return key is not null; }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException) { return false; }
        }
    }

    private static void CheckPath()
    {
        for (var part = new DirectoryInfo(Local); part is not null; part = part.Parent)
            if (part.Exists && (part.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("通知设置目录不可用。");
        foreach (var file in new[] { LeasePath, EnabledPath })
            if (Path.Exists(file) && (File.GetAttributes(file) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                throw new IOException("通知设置文件不可用。");
    }

    internal static void SetRequested(bool on)
    {
        CheckPath();
        if (on)
        {
            if (!Supported) throw new InvalidOperationException("还没检测到 ChatGPT 桌面应用的通知设置。");
            Directory.CreateDirectory(Local);
            using var marker = new FileStream(EnabledPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read);
        }
        else File.Delete(EnabledPath);
    }

    internal static void LaunchForCurrentProcess()
    {
        if (!Supported || (!Requested && !File.Exists(LeasePath)) || Environment.ProcessPath is not string exe) return;
        CheckPath();
        using var self = Process.GetCurrentProcess();
        var info = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = AppContext.BaseDirectory };
        info.ArgumentList.Add("--chatgpt-banner-lease");
        info.ArgumentList.Add(self.Id.ToString(CultureInfo.InvariantCulture));
        info.ArgumentList.Add(self.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture));
        using var child = Process.Start(info);
        if (child is null) throw new InvalidOperationException("未能开启通知横幅开关。");
    }

    private static bool TrySnapshot(string original, out int? before)
    {
        before = original switch { "absent" => null, "0" => 0, "1" => 1, _ => -1 };
        return before != -1;
    }

    private static bool Restore(RegistryKey key)
    {
        CheckPath();
        if (!File.Exists(LeasePath)) return true;
        if (new FileInfo(LeasePath).Length > 6 || !TrySnapshot(File.ReadAllText(LeasePath), out var before)) return false;
        if (key.GetValue(Value) is int current && current == 0)
        {
            if (before is null) key.DeleteValue(Value, false);
            else key.SetValue(Value, before.Value, RegistryValueKind.DWord);
            key.Flush();
            Signal();
        }
        File.Delete(LeasePath);
        return true;
    }

    internal static int Guard(string pid, string ticks)
    {
        if (!int.TryParse(pid, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ||
            !long.TryParse(ticks, NumberStyles.None, CultureInfo.InvariantCulture, out long start)) return 3;
        try
        {
            using var self = Process.GetCurrentProcess();
            using var parent = Process.GetProcessById(id);
            if (parent.SessionId != self.SessionId || parent.StartTime.ToUniversalTime().Ticks != start ||
                !string.Equals(parent.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) return 4;
            // Same sender as the standalone edition; the shared mutex ensures the two can't claim it at once.
            using var gate = new Mutex(false, @"Local\Doulong-ChatGPT-Banner-Lease-1");
            bool acquired;
            try { acquired = gate.WaitOne(2500); } catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) return 6;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(Sender, true);
                if (key is null) return 5;
                CheckPath();
                if (!Restore(key)) return 7;
                if (parent.HasExited || !Requested) return 0;

                string snapshot;
                switch (key.GetValue(Value))
                {
                    case null: snapshot = "absent"; break;
                    case 0: return 0;
                    case 1: snapshot = "1"; break;
                    default: return 8;
                }
                Directory.CreateDirectory(Local);
                CheckPath();
                using (var fs = new FileStream(LeasePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fs.Write(System.Text.Encoding.ASCII.GetBytes(snapshot));
                    fs.Flush(true);
                }
                try
                {
                    key.SetValue(Value, 0, RegistryValueKind.DWord);
                    key.Flush();
                    Signal();
                    while (!parent.WaitForExit(350) && Requested)
                    {
                        // Respect a newer manual change to the banner setting.
                        if (!Equals(key.GetValue(Value), 0)) break;
                    }
                }
                finally { Restore(key); }
                return 0;
            }
            finally { gate.ReleaseMutex(); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException
            or ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { return 9; }
    }

    internal static MenuItem CreateMenu(bool supported, bool requested, Action<bool> set, Action onFailure)
    {
        var item = new MenuItem
        {
            Header = MenuTitle, IsCheckable = true, IsEnabled = supported, IsChecked = supported && requested,
            ToolTip = "只隐藏 ChatGPT 的 Windows 通知横幅，不关闭通知中心记录，也不隐藏应用内弹窗。退出豆龙后恢复。"
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(item, "ChatGptWindowsBannerSwitch");
        item.Click += (_, _) =>
        {
            try { set(item.IsChecked); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
                or System.Security.SecurityException or System.ComponentModel.Win32Exception)
            {
                item.IsChecked = !item.IsChecked;
                onFailure();
            }
        };
        return item;
    }

    internal static int Check()
    {
        if (!TrySnapshot("absent", out var n) || n is not null || !TrySnapshot("1", out var one) || one != 1 ||
            !TrySnapshot("0", out var zero) || zero != 0 || TrySnapshot("bad", out _) || TrySnapshot("2", out _)) return 21;
        int calls = 0;
        bool value = false;
        var menu = CreateMenu(true, false, on => { value = on; calls++; }, () => throw new InvalidOperationException());
        if (menu.IsChecked || !menu.IsCheckable || !menu.IsEnabled || !Equals(MenuTitle, menu.Header)) return 22;
        menu.IsChecked = true;
        menu.RaiseEvent(new System.Windows.RoutedEventArgs(MenuItem.ClickEvent));
        if (!value || calls != 1) return 23;
        menu.IsChecked = false;
        menu.RaiseEvent(new System.Windows.RoutedEventArgs(MenuItem.ClickEvent));
        if (value || calls != 2 || CreateMenu(false, true, _ => { }, () => { }).IsEnabled) return 24;
        return 0;
    }

    private static void Signal() => SendNotifyMessage(new IntPtr(0xffff), 0x001A, UIntPtr.Zero, "Notifications");
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SendNotifyMessage(IntPtr hwnd, uint msg, UIntPtr wp, string source);
}
