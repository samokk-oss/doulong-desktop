using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using Doulong.CommunityBubble;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        var binding = Binding.Load();
        if (binding is null || args.Length < 1 || args[0] != binding.ExtensionOrigin) return;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(7));
        var token = timeout.Token;
        using var input = Console.OpenStandardInput();
        using var output = Console.OpenStandardOutput();
        try
        {
            var notice = await Wire.ReadAsync<Notice>(input, token);
            if (notice is { Id: "probe", Role: "extension", Body: "", Created: 0, Completed: false,
                StatusSignal: "binding-check", ImagePng: null, HasImage: false, Attachments: null })
            {
                await Wire.WriteAsync(output, new Reply(notice.Room == binding.Room ? "binding-match" : "rejected"), token);
                return;
            }
            if (!Wire.Valid(notice, binding))
            {
                await Wire.WriteAsync(output, new Reply("rejected"), token);
                return;
            }
            using var pipe = new NamedPipeClientStream(".", Wire.PipeName, PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await pipe.ConnectAsync(1000, token);
            await Wire.WriteAsync(pipe, notice, token);
            await Wire.WriteAsync(output, await Wire.ReadAsync<Reply>(pipe, token) ?? new Reply("offline"), token);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException
            or InvalidOperationException or OperationCanceledException or TimeoutException)
        {
            try
            {
                using var brief = new CancellationTokenSource(500);
                await Wire.WriteAsync(output, new Reply("offline"), brief.Token);
            }
            catch (Exception report) when (report is IOException or InvalidOperationException or OperationCanceledException) { }
        }
    }
}
