using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Doulong;

internal sealed partial class PetWindow
{
    private Window? _chatPanel, _bubble;
    private readonly ChatSubmitGate _submitGate=new();
    private sealed class OfflineChatHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromException<HttpResponseMessage>(new HttpRequestException("Dot chat is not included in this source build."));
    }
    private static readonly HttpClient ChatHttp = new(new OfflineChatHandler());
    private readonly string? _chatAccess = null;
    private void AddChatMenu()
    {
        var item=new MenuItem { Header="和豆龙聊天…" };
        item.Click+=(_,_)=>OpenChatPanel();
        _menu.Items.Insert(0,item); 
    }
    private void OpenChatPanel()
    {
        if(_submitGate.IsBusy)return;
        if(_chatPanel is not null){EndRoam(Environment.TickCount64); _chatPanel.Show(); PinNearPet(_chatPanel,false); _chatPanel.Activate(); _chatInput?.Focus(); return;}
        EndRoam(Environment.TickCount64);
        bool paired=!string.IsNullOrWhiteSpace(_chatAccess);
        var input = CreatePetInput();
        _chatInput = input;
        var status = PetText(paired?"":"公开源码版未启用 Dot 联动。",12,PetMuted);
        var send = PetButton("发送",true);
        var camera=PetButton("📷",false);
        camera.ToolTip="拉框截图";camera.FontFamily=new FontFamily("Segoe UI Emoji, Microsoft YaHei UI");
        System.Windows.Automation.AutomationProperties.SetName(camera,"框选截图发送给豆龙");
        var tool = ComposePetChatWindow(input,status,send,paired,camera);
        camera.Visibility=Visibility.Collapsed;
        _chatPanel=tool;
        var lifetime=new CancellationTokenSource();

        void RefreshSend() { send.IsEnabled=paired && !_submitGate.IsBusy && !input.IsReadOnly && !string.IsNullOrWhiteSpace(input.Text); camera.IsEnabled=paired&&!_submitGate.IsBusy&&!input.IsReadOnly; }
        input.TextChanged+=(_,_)=>RefreshSend();
        tool.Loaded+=(_,_)=>input.Focus();
        tool.ContentRendered+=(_,_)=>PinNearPet(tool,false);
        tool.Closed+=(_,_)=>{lifetime.Cancel();_chatPanel=null;_chatInput=null;_nextRoam=Environment.TickCount64+4000;};
        bool composing=false;
        System.Windows.Input.TextCompositionManager.AddPreviewTextInputStartHandler(input,(_,_)=>composing=true);
        System.Windows.Input.TextCompositionManager.AddPreviewTextInputUpdateHandler(input,(_,_)=>composing=true);
        System.Windows.Input.TextCompositionManager.AddPreviewTextInputHandler(input,(_,_)=>composing=false);
        input.LostKeyboardFocus+=(_,_)=>composing=false;
        tool.PreviewKeyDown+=(_,e)=>{
            if(input.IsKeyboardFocusWithin && (composing || e.Key==System.Windows.Input.Key.ImeProcessed))return;
            if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;tool.Hide();return;}
            var mod=System.Windows.Input.Keyboard.Modifiers;
            if(input.IsKeyboardFocusWithin && e.Key==System.Windows.Input.Key.Return &&
               (mod==System.Windows.Input.ModifierKeys.None || mod==System.Windows.Input.ModifierKeys.Control)){
                e.Handled=true;
                if(!e.IsRepeat&&send.IsEnabled)send.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
        };
        RefreshSend();
        send.Click+=async (_,_)=>{
            if(!paired||!send.IsEnabled||_submitGate.IsBusy)return;
            string message=input.Text.Trim();
            if(message.Length==0)return;
            int lease=_submitGate.TryStart();if(lease==0)return;
            input.IsReadOnly=true;RefreshSend();
            if(tool.IsVisible)tool.Hide();
            FavorFastSync();
            int thinking=0;
            Guid id=Guid.NewGuid();
            bool accepted=false,mayHaveBeenSent=false,reopenDraft=false;
            void Accept()
            {
                if(accepted)return;
                accepted=true;
                if(_submitGate.Release(lease) && !lifetime.IsCancellationRequested){
                    input.Clear();status.Text="";input.IsReadOnly=false;RefreshSend();
                }
            }
            try
            {
                thinking=BeginReplyThinking();
                status.Text="正在提交…";
                try {
                    using var sent=await ChatSubmit(_chatAccess!,id,message,lifetime.Token);
                    if((int)sent.StatusCode is 400 or 401 or 403 or 413 or 423 or 429){
                        reopenDraft=true;status.Text="没能发送，已保留草稿。";return;
                    }
                    if(sent.IsSuccessStatusCode)Accept();
                    else mayHaveBeenSent=true;
                }catch(Exception e) when(!lifetime.IsCancellationRequested && (e is HttpRequestException or OperationCanceledException)){
                    // A lost acknowledgement must not cause a second POST.
                    mayHaveBeenSent=true;
                }
                if(mayHaveBeenSent)status.Text="正在确认是否已发送…";
                long started=Environment.TickCount64,confirmationDeadline=started+22000,replyDeadline=started+240000;
                int failures=0;
                while(Environment.TickCount64<(accepted?replyDeadline:confirmationDeadline)){
                    int delay=ReplyTiming.ReceiptDelay(Environment.TickCount64-started);
                    try{
                        using var req=PetChatRequest(HttpMethod.Get,"desktop/v1/messages/"+id.ToString("D"));
                        using var read=await ChatHttp.SendAsync(req,lifetime.Token);
                        if(read.StatusCode==HttpStatusCode.Gone){
                            if(!accepted)Accept();
                            status.Text="这条消息已过期，可在 ChatGPT 查看原对话。";return;
                        }
                        if(read.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden){
                            if(accepted)ShowChatBubble("暂时无法取回回复，可在 ChatGPT 查看。");else status.Text="未确认发送，已保留草稿。";return;
                        }
                        if(read.StatusCode==HttpStatusCode.TooManyRequests || read.StatusCode==HttpStatusCode.ServiceUnavailable){
                            double advised=read.Headers.RetryAfter?.Delta?.TotalMilliseconds ??
                                (read.Headers.RetryAfter?.Date-DateTimeOffset.UtcNow)?.TotalMilliseconds ?? ReplyTiming.SyncRetry(++failures);
                            delay=(int)Math.Clamp(advised,750,900000);
                        }else if(read.StatusCode!=HttpStatusCode.NotFound){
                            read.EnsureSuccessStatusCode();
                            using var json=JsonDocument.Parse(await read.Content.ReadAsStringAsync(lifetime.Token));
                            var data=json.RootElement;
                            if(data.TryGetProperty("id",out var match) && match.ValueKind==JsonValueKind.String &&
                               match.TryGetGuid(out var received) && received==id &&
                               data.TryGetProperty("state",out var state)&&state.ValueKind==JsonValueKind.String){
                                Accept();failures=0;
                                if(state.ValueEquals("replied") &&
                                   data.TryGetProperty("room_verified",out var verified) && verified.ValueKind==JsonValueKind.True &&
                                   data.TryGetProperty("reply",out var reply) && reply.ValueKind==JsonValueKind.String &&
                                   !string.IsNullOrWhiteSpace(reply.GetString())){
                                    EndReplyThinking(thinking);ShowChatBubble(reply.GetString()!);return;
                                }
                            }
                        }
                    }catch(Exception e) when(!lifetime.IsCancellationRequested && (e is HttpRequestException or OperationCanceledException or JsonException)){
                        delay=ReplyTiming.SyncRetry(++failures);
                    }
                    long remains=(accepted?replyDeadline:confirmationDeadline)-Environment.TickCount64;
                    if(remains>0)await Task.Delay((int)Math.Min(delay,remains),lifetime.Token);
                }
                if(accepted)ShowChatBubble("还没收到这条回复，可在 ChatGPT 查看原对话。");else status.Text="未确认发送，草稿还在。不确定是否已发出时，请先查看原对话。";
            }catch(OperationCanceledException) when(lifetime.IsCancellationRequested){}
            finally{
                EndReplyThinking(thinking);
                bool stillOwnedInput=_submitGate.Release(lease);
                if(stillOwnedInput&&!lifetime.IsCancellationRequested){
                    input.IsReadOnly=false;RefreshSend();
                    if(reopenDraft && ReferenceEquals(_chatPanel,tool) && !tool.IsVisible){
                        tool.Show();PinNearPet(tool,false);tool.Activate();input.Focus();
                    }else if(!accepted && mayHaveBeenSent){
                        ShowChatBubble("暂未确认是否发送成功。草稿还在，重发前可以先查看原对话。");
                    }
                }
            }
        };
        tool.Show();
    }
    private static Task<HttpResponseMessage> ChatSubmit(string key, Guid id, string message, CancellationToken ct)
        => Task.FromException<HttpResponseMessage>(new HttpRequestException("Dot chat is not included in this source build."));
    private HttpRequestMessage PetChatRequest(HttpMethod method,string path)
        => throw new HttpRequestException("Dot chat is not included in this source build.");
    private void ShowChatBubble(string value)=>AppendPersistentBubble(value);
    private void PinNearPet(Window window,bool above)
    {
        if(!above&&ReferenceEquals(window,_chatPanel)&&RestoreUiWindowPosition(window,"chat"))return;
        var hwnd=new WindowInteropHelper(window).Handle;
        if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var body)||!GetWindowRect(_handle,out var pet))return;
        var area=AreaFor(System.Drawing.Rectangle.FromLTRB(pet.Left,pet.Top,pet.Right,pet.Bottom));
        int w=body.Right-body.Left,h=body.Bottom-body.Top;
        int center=pet.Left+(pet.Right-pet.Left-w)/2;
        var preferred=(x:center,y:above?pet.Top-h-9:pet.Bottom+9);
        var flipped=(x:center,y:above?pet.Bottom+9:pet.Top-h-9);
        var p=RoamGeometry.Clamp(area,preferred.x,preferred.y,w,h);
        if(preferred.y<area.Top||preferred.y+h>area.Bottom)p=RoamGeometry.Clamp(area,flipped.x,flipped.y,w,h);
        if(above&&_chatPanel?.IsVisible==true)
        {
            var chatHandle=new WindowInteropHelper(_chatPanel).Handle;
            if(GetWindowRect(chatHandle,out var chat))
            {
                var candidates=new[]{p,(x:chat.Left-w-12,y:chat.Bottom-h),(x:chat.Right+12,y:chat.Bottom-h),(x:center,y:chat.Top-h-10)};
                int score=int.MaxValue;
                foreach(var candidate in candidates)
                {
                    var pos=RoamGeometry.Clamp(area,candidate.x,candidate.y,w,h);
                    int overlap=Math.Max(0,Math.Min(pos.x+w,chat.Right)-Math.Max(pos.x,chat.Left))*Math.Max(0,Math.Min(pos.y+h,chat.Bottom)-Math.Max(pos.y,chat.Top));
                    if(overlap<score){score=overlap;p=pos;}
                    if(score==0)break;
                }
            }
        }
        SetWindowPos(hwnd,IntPtr.Zero,p.x,p.y,0,0,0x0001|0x0004|0x0010);
    }
}