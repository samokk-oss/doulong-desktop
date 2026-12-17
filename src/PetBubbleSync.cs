using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Doulong;

internal sealed partial class PetWindow
{
    private readonly DispatcherTimer _syncClock=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(ReplyTiming.IdlePollMs)};
    private readonly CancellationTokenSource _syncLife=new();
    private long? _bubbleCursor;
    private bool _syncBusy;
    private MenuItem? _syncToggle;
    private long _nextSyncAttempt,_fastUntil;
    private int _syncFailures,_syncGeneration;
    private static string SyncPausePath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","ChatPair","bubble-sync-paused");

    private void AddBubbleSync()
    {
        bool paired=!string.IsNullOrWhiteSpace(_chatAccess);
        bool paused=File.Exists(SyncPausePath);
        var toggle=new MenuItem {Header="同步对话到气泡",IsCheckable=true,IsChecked=paired&&!paused,IsEnabled=paired};
        _syncToggle=toggle;_menu.Items.Insert(1,toggle);
        toggle.Click+=(_,_)=>{
            _syncGeneration++;_bubbleCursor=null;_nextSyncAttempt=0;_syncFailures=0;
            try{
                if(toggle.IsChecked)File.Delete(SyncPausePath);
                else File.WriteAllText(SyncPausePath,"paused");
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
            if(toggle.IsChecked){FavorFastSync();_syncClock.Start();FetchBubbleNotices();}
            else _syncClock.Stop(); // Pausing reception never closes what is already on screen.
        };
        _syncClock.Tick+=(_,_)=>FetchBubbleNotices();
        ContentRendered+=(_,_)=>{if(toggle.IsChecked&&!_syncClock.IsEnabled){_syncClock.Start();FetchBubbleNotices();}};
        Closed+=(_,_)=>{_syncClock.Stop();_syncLife.Cancel();};
    }

    private void FavorFastSync()
    {
        _fastUntil=Environment.TickCount64+ReplyTiming.FastWindowMs;
        if(_syncClock.Interval.TotalMilliseconds!=ReplyTiming.ActivePollMs)
            _syncClock.Interval=TimeSpan.FromMilliseconds(ReplyTiming.ActivePollMs);
    }

    private async void FetchBubbleNotices()
    {
        long now=Environment.TickCount64;
        if(_syncBusy || _syncToggle?.IsChecked!=true || now<_nextSyncAttempt)return;
        int interval=now<_fastUntil?ReplyTiming.ActivePollMs:ReplyTiming.IdlePollMs;
        if(_syncClock.Interval.TotalMilliseconds!=interval)_syncClock.Interval=TimeSpan.FromMilliseconds(interval);
        _syncBusy=true;
        int generation=_syncGeneration;
        try{
            string uri="desktop/v1/bubbles"+(_bubbleCursor is long last?"?after="+last.ToString(System.Globalization.CultureInfo.InvariantCulture):"");
            using var req=PetChatRequest(HttpMethod.Get,uri);
            using var reply=await ChatHttp.SendAsync(req,_syncLife.Token);
            if(reply.StatusCode==HttpStatusCode.TooManyRequests || reply.StatusCode==HttpStatusCode.ServiceUnavailable){
                double advised=reply.Headers.RetryAfter?.Delta?.TotalMilliseconds ??
                     (reply.Headers.RetryAfter?.Date-DateTimeOffset.UtcNow)?.TotalMilliseconds ?? 15000;
                _nextSyncAttempt=Environment.TickCount64+(long)Math.Clamp(advised,2500,900000);return;
            }
            reply.EnsureSuccessStatusCode();
            using var doc=JsonDocument.Parse(await reply.Content.ReadAsStringAsync(_syncLife.Token));
            if(_syncToggle?.IsChecked!=true || generation!=_syncGeneration || _syncLife.IsCancellationRequested)return;
            var root=doc.RootElement;
            if(!root.TryGetProperty("cursor",out var cursor)||!cursor.TryGetInt64(out long next)||next<0)return;
            if(_bubbleCursor is not null && root.TryGetProperty("items",out var items) && items.ValueKind==JsonValueKind.Array){
                foreach(var it in items.EnumerateArray()){
                    if(it.TryGetProperty("text",out var text) && text.ValueKind==JsonValueKind.String &&
                        text.GetString() is {Length:>0 and <=1800} value){
                        AppendPersistentBubble(value);FavorFastSync();
                    }
                }
            }
            _bubbleCursor=next;_syncFailures=0;_nextSyncAttempt=0;
        }catch(Exception ex) when(ex is HttpRequestException or OperationCanceledException or JsonException){
            if(generation==_syncGeneration && !_syncLife.IsCancellationRequested)
                _nextSyncAttempt=Environment.TickCount64+ReplyTiming.SyncRetry(++_syncFailures);
        }finally{_syncBusy=false;}
    }
}
