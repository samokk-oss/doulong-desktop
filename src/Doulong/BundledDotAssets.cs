#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace Doulong;

internal static class BundledDotAssets
{
    private static readonly string[] Files = ["edge/manifest.json", "edge/local.js", "edge/watch.js", "edge/panel.html",
        "edge/panel.js", "host/DoulongCommunityBrowserHost.exe"];
    private static string? stable;

    internal static string Bundle
    {
        get
        {
            string bundled = Path.Combine(AppContext.BaseDirectory, "DotSubscription");
            if (Environment.GetEnvironmentVariable("DOULONG_SINGLE_EXE") != "1") return bundled;
            if (stable is not null) return stable;
            string manifest = Path.Combine(bundled, "edge", "manifest.json");
            using var spec = JsonDocument.Parse(File.ReadAllText(manifest));
            string? version = spec.RootElement.GetProperty("version").GetString();
            if (version is null || !System.Text.RegularExpressions.Regex.IsMatch(version, @"\A[0-9]+(?:\.[0-9]+){1,3}\z"))
                throw new IOException("随包扩展版本无效。");
            var dest = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DoulongDesktopCommunity", "BundledDot", version);
            EnsureDirectory(dest);
            foreach (string name in Files)
            {
                string input = Path.Combine(bundled, name), output = Path.Combine(dest, name);
                EnsureDirectory(Path.GetDirectoryName(output)!);
                RequireRegular(input);
                if (File.Exists(output))
                {
                    RequireRegular(output);
                    using var a = File.OpenRead(input);
                    using var b = File.OpenRead(output);
                    if (!SHA256.HashData(a).SequenceEqual(SHA256.HashData(b)))
                        throw new IOException("已有不同的扩展文件，没有覆盖。");
                    continue;
                }
                string temp = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try { File.Copy(input, temp); File.Move(temp, output); }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            stable = dest;
            return dest;
        }
    }

    private static void EnsureDirectory(string path)
    {
        for (var part = new DirectoryInfo(path); part is not null; part = part.Parent)
            if (part.Exists && (part.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("扩展安装目录不能是链接。");
        Directory.CreateDirectory(path);
    }

    private static void RequireRegular(string path)
    {
        if ((File.GetAttributes(path) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
            throw new IOException("扩展文件必须是普通文件。");
    }
}
