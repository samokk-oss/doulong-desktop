#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

namespace Doulong;

internal static class EdgeExtensionsNavigation
{
    internal const string Url = "edge://extensions/";
    private delegate bool EnumWindow(IntPtr window, IntPtr argument);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindow callback, IntPtr argument);
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")]
    private static extern bool ShowWindowAsync(IntPtr window, int command);
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder title, int count);

    internal static ProcessStartInfo MakeStartInfo(string edge)
    {
        var start = new ProcessStartInfo(edge) { UseShellExecute = false };
        start.ArgumentList.Add("--new-window");
        start.ArgumentList.Add(Url);
        return start;
    }

    private static string? InstalledEdge()
    {
        string relative = Path.Combine("Microsoft", "Edge", "Application", "msedge.exe");
        return new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles,
            Environment.SpecialFolder.LocalApplicationData }.Select(Environment.GetFolderPath)
            .Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => Path.Combine(p, relative))
            .FirstOrDefault(File.Exists);
    }

    internal static bool MatchesAddress(string? address) =>
        address is not null && Regex.IsMatch(address.Trim(), @"\A(?:edge://)?extensions/?\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static IntPtr FindExactPage(string edge)
    {
        var candidates = new System.Collections.Generic.List<IntPtr>();
        EnumWindows((handle, _) =>
        {
            if (!IsWindowVisible(handle)) return true;
            var title = new StringBuilder(256);
            GetWindowText(handle, title, title.Capacity);
            // Never query accessibility contents on arbitrary browsing windows.
            if (!Regex.IsMatch(title.ToString(), @"\A\s*(扩展|扩充功能|擴充功能|Extensions)(\s|$)",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return true;
            GetWindowThreadProcessId(handle, out uint pid);
            try
            {
                using var process = Process.GetProcessById((int)pid);
                if (string.Equals(process.MainModule?.FileName, edge, StringComparison.OrdinalIgnoreCase))
                    candidates.Add(handle);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception
                or NotSupportedException) { }
            return true;
        }, IntPtr.Zero);
        var address = new OrCondition(
            new PropertyCondition(AutomationElement.AutomationIdProperty, "addressEditBox"),
            new PropertyCondition(AutomationElement.NameProperty, "地址和搜索栏"),
            new PropertyCondition(AutomationElement.NameProperty, "Address and search bar"));
        foreach (var candidate in candidates)
        {
            try
            {
                var bar = AutomationElement.FromHandle(candidate)?.FindFirst(TreeScope.Descendants, address);
                if (bar is not null && bar.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern) &&
                    MatchesAddress(((ValuePattern)pattern).Current.Value)) return candidate;
            }
            catch (Exception ex) when (ex is InvalidOperationException or COMException) { }
        }
        return IntPtr.Zero;
    }

    internal static bool Open()
    {
        string? edge = InstalledEdge();
        if (edge is null) return false;
        var page = FindExactPage(edge);
        if (page == IntPtr.Zero)
        {
            using var process = Process.Start(MakeStartInfo(edge));
            if (process is null) return false;
            for (int i = 0; i < 12 && page == IntPtr.Zero; i++)
            {
                Thread.Sleep(200);
                page = FindExactPage(edge);
            }
        }
        if (page == IntPtr.Zero) return false;
        if (IsIconic(page)) ShowWindowAsync(page, 9);
        SetForegroundWindow(page);
        if (GetForegroundWindow() != page)
        {
            try { AutomationElement.FromHandle(page)?.SetFocus(); }
            catch (Exception ex) when (ex is InvalidOperationException or COMException) { }
        }
        Thread.Sleep(350);
        return GetForegroundWindow() == page && FindExactPage(edge) == page;
    }
}
