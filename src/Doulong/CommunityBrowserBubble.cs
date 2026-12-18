using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Doulong.CommunityBubble;

namespace Doulong;

internal static class CommunityBrowserBubble
{
    internal static void Attach(Window window, Action<string> display)
    {
        var life = new CancellationTokenSource();
        var started = false;
        window.Closed += (_, _) => life.Cancel();
        window.Loaded += (_, _) =>
        {
            if (started || Binding.Load() is null || life.IsCancellationRequested) return;
            started = true;
            _ = Task.Run(() => ListenAsync(window, display, life.Token));
        };
    }

    private static async Task ListenAsync(Window window, Action<string> show, CancellationToken life)
    {
        var seen = new Dictionary<string, long>(StringComparer.Ordinal);
        while (!life.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(Wire.PipeName, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(life);
                using var request = CancellationTokenSource.CreateLinkedTokenSource(life);
                request.CancelAfter(TimeSpan.FromSeconds(5));
                var notice = await Wire.ReadAsync<Notice>(pipe, request.Token);
                var binding = Binding.Load();
                var status = binding is null ? "paused" : !Wire.Valid(notice, binding)
                    ? "rejected" : await window.Dispatcher.InvokeAsync(() =>
                    {
                        if (Binding.Load() != binding) return "paused";
                        if (!Wire.Valid(notice, binding)) return "rejected";
                        long now = Environment.TickCount64;
                        if (seen.Count > 64)
                            foreach (var entry in new List<KeyValuePair<string, long>>(seen))
                                if (now - entry.Value > 180_000) seen.Remove(entry.Key);
                        if (seen.ContainsKey(notice!.Id)) return "duplicate";
                        if (seen.Count >= 1024) return "busy";
                        show(notice.Body);
                        seen[notice.Id] = now;
                        return "displayed";
                    }, System.Windows.Threading.DispatcherPriority.Background, request.Token).Task;
                await Wire.WriteAsync(pipe, new Reply(status), request.Token);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException
                or InvalidOperationException or OperationCanceledException)
            {
                if (life.IsCancellationRequested) break;
                try { await Task.Delay(150, life); } catch (OperationCanceledException) { break; }
            }
        }
    }
}
