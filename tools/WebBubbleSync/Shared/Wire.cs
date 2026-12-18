#nullable enable
using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Doulong.CommunityBubble;

internal sealed record Binding(string Room, string ExtensionOrigin)
{
    private static readonly string LocalFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongCommunityWebBubble");
    internal static Binding? Load()
    {
        try
        {
            var directory = new DirectoryInfo(LocalFolder);
            if (!directory.Exists || (directory.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            var info = new FileInfo(Path.Combine(LocalFolder, "binding.json"));
            if (!info.Exists || info.Length is < 1 or > 4096 || (info.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            var binding = JsonSerializer.Deserialize<Binding>(File.ReadAllText(info.FullName));
            return binding?.Room is { } id && Regex.IsMatch(id, @"\A[A-Za-z0-9_~-]{6,180}\z")
                && binding.ExtensionOrigin is { } origin && Regex.IsMatch(origin, @"\Achrome-extension://[a-p]{32}/\z") ? binding : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }
}
internal sealed record Notice(string Room, string Id, string Role, bool Completed, string Body, long Created);
internal sealed record Reply(string Status);

internal static class Wire
{
    internal const int Limit = 16384;
    internal static string PipeName => "Doulong.Community.WebBubble." + WindowsIdentity.GetCurrent().User!.Value;
    internal static bool Valid(Notice? n, Binding b)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return n is not null && n.Room == b.Room && n.Role == "assistant" && n.Completed &&
               n.Id is not null && Regex.IsMatch(n.Id, @"\A[A-Za-z0-9_~-]{1,128}\z", RegexOptions.CultureInvariant) &&
               n.Created >= now - 90_000 && n.Created <= now + 3_000 &&
               n.Body is not null && n.Body.Length <= 1800 && !string.IsNullOrWhiteSpace(n.Body) && !n.Body.Contains('\0');
    }
    internal static async Task<T?> ReadAsync<T>(Stream stream, CancellationToken token)
    {
        byte[] header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        int length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length < 1 || length > Limit) throw new InvalidDataException("Invalid native frame length.");
        byte[] bytes = new byte[length];
        await stream.ReadExactlyAsync(bytes, token);
        return JsonSerializer.Deserialize<T>(bytes);
    }
    internal static async Task WriteAsync<T>(Stream stream, T value, CancellationToken token)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        if (bytes.Length > Limit) throw new InvalidDataException("Native frame too large.");
        byte[] header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, bytes.Length);
        await stream.WriteAsync(header, token);
        await stream.WriteAsync(bytes, token);
        await stream.FlushAsync(token);
    }
}
