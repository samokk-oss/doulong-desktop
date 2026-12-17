using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Doulong;

internal sealed partial class PetWindow
{
    private readonly List<(Border Card,ReplyInboxEntry Entry)> _visibleReplies=new();
    private readonly Dictionary<Border,TextBlock> _archiveErrors=new();
    private ReplyInboxStore _replyStore=ReplyInboxStore.Local();
    private Window? _replyInbox;
    private StackPanel? _inboxRows;
    private TextBlock? _inboxCount;
    private readonly ReplyDragState _inboxDrag=new();
    private int _inboxPage;
    private string _inboxNotice="";

    private void AddReplyInboxMenu(MenuItem root)
    {
        var inbox=new MenuItem{Header="收件夹…"};
        inbox.Click+=(_,_)=>OpenReplyInbox();
        var fold=new MenuItem{Header="收起全部回复"};
        fold.Click+=(_,_)=>ArchiveAllVisibleReplies();
        root.Items.Add(inbox);
        var reset=new MenuItem{Header="恢复回复窗口位置"};
        reset.Click+=(_,_)=>{
            _bubbleDrag.Manual=false;_inboxDrag.Manual=false;
            QueueBubblePosition();
            if(_replyInbox is Window w)PlaceReplyInbox(w);
        };
        root.Items.Add(fold);
        root.Items.Add(reset);
    }

    private bool ArchiveVisibleReply(Border card,bool refresh=true)
    {
        int index=_visibleReplies.FindIndex(item=>ReferenceEquals(item.Card,card));
        if(index<0)return false;
        if(!_replyStore.TryWrite(_visibleReplies[index].Entry,out var error)){
            if(!_archiveErrors.TryGetValue(card,out var status)&&card.Child is StackPanel body){
                status=PetText("",12,PetPurple);status.Margin=new Thickness(0,6,0,0);body.Children.Add(status);
                AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);
                _archiveErrors.Add(card,status);
            }
            if(status is not null)status.Text=error;
            QueueBubblePosition();
            return false;
        }
        DismissVisibleReply(card);
        if(refresh){
            _inboxPage=0;
            _inboxNotice="";
            RefreshReplyInbox();
        }
        return true;
    }

    private void DismissVisibleReply(Border card)
    {
        int index=_visibleReplies.FindIndex(item=>ReferenceEquals(item.Card,card));
        if(index<0)return;
        _archiveErrors.Remove(card);
        _visibleReplies.RemoveAt(index);
        _replyCards?.Children.Remove(card);
        if(_visibleReplies.Count==0)_bubble?.Close();
        else QueueBubblePosition();
    }

    private void ArchiveAllVisibleReplies()
    {
        int failed=0;
        foreach(var (card,_) in _visibleReplies.ToArray())
            if(!ArchiveVisibleReply(card,false))failed++;
        _inboxPage=0;
        _inboxNotice=failed==0?"":"有 "+failed+" 条没有收起，仍留在气泡中。";
        RefreshReplyInbox();
    }

    private void OpenReplyInbox()
    {
        if(_replyInbox is not null){_replyInbox.Activate();return;}
        EndRoam(Environment.TickCount64);
        _inboxPage=0;
        _inboxNotice="";
        var root=new StackPanel{Margin=new Thickness(15)};
        var close=PetButton("×",false);
        AutomationProperties.SetName(close,"关闭收件夹");
        var heading=TitleRow("收件夹","",close);
        root.Children.Add(heading);
        var count=PetText("",12,PetMuted);
        count.Margin=new Thickness(4,8,0,3);
        root.Children.Add(count);
        var fold=PetButton("收起全部回复",false);
        fold.HorizontalAlignment=HorizontalAlignment.Left;
        fold.Margin=new Thickness(4,3,0,4);
        fold.Click+=(_,_)=>ArchiveAllVisibleReplies();
        root.Children.Add(fold);
        var rows=new StackPanel();
        var scroll=new ScrollViewer{Content=rows,MaxHeight=380,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        AutomationProperties.SetName(scroll,"已收起的回复");
        root.Children.Add(scroll);
        var host=PetChrome("豆龙收件夹",370,root);
        _replyInbox=host;_inboxRows=rows;_inboxCount=count;
        WireReplyDrag(heading,close,host,_inboxDrag,()=>PlaceReplyInbox(host));
        close.Click+=(_,_)=>host.Close();
        host.Closed+=(_,_)=>{_replyInbox=null;_inboxRows=null;_inboxCount=null;_inboxDrag.Manual=false;};
        host.ContentRendered+=(_,_)=>PlaceReplyInbox(host);
        host.SizeChanged+=(_,_)=>{if(host.IsVisible) PlaceReplyInbox(host);};
        RefreshReplyInbox();
        host.Show();
        PlaceReplyInbox(host);
    }

    private void PlaceReplyInbox(Window host)
    {
        if(_inboxDrag.Moving)return;
        if(_inboxDrag.Manual){
            if(ReplyWindowScreen(host) is System.Windows.Forms.Screen screen &&
                _inboxRows?.Parent is ScrollViewer scroll){
                double h=Math.Clamp(screen.WorkingArea.Height/System.Windows.Media.VisualTreeHelper.GetDpi(host).DpiScaleY-175,100,380);
                if(Math.Abs(scroll.MaxHeight-h)>.5)scroll.MaxHeight=h;
            }
            ClampManualReplyWindow(host);
        }
        else PinNearPet(host,true);
    }

    private void RefreshReplyInbox()
    {
        if(_inboxRows is not StackPanel rows || _inboxCount is not TextBlock count)return;
        rows.Children.Clear();
        if(!_replyStore.TryList(out var files)){count.Text="暂时无法读取收件夹，记录没有删除。";return;}
        count.Text="已收起 "+files.Length+" 条 · 仅在本机加密保存"+(_inboxNotice.Length==0?"":"\n"+_inboxNotice);
        if(files.Length==0){
            var empty=PetText("收起的回复和图片会放在这里。",14,PetMuted);
            empty.Margin=new Thickness(7,11,7,9);
            rows.Children.Add(empty);
            return;
        }
        const int pageSize=12;
        _inboxPage=Math.Clamp(_inboxPage,0,(files.Length-1)/pageSize);
        for(int i=_inboxPage*pageSize;i<Math.Min(files.Length,(_inboxPage+1)*pageSize);i++){
            var id=files[i];
            var item=_replyStore.Read(id);
            var (card,close)=ComposePetReplyCard(item?.Text??"这条记录无法读取，没有被删除。",item?.Image);
            close.ToolTip="删除这条记录";
            AutomationProperties.SetName(close,"删除这条收件夹记录");
            close.Click+=(_,_)=>{
                if(_replyInbox is not Window inbox ||
                    MessageBox.Show(inbox,"确定删除收件夹里的这条回复和图片？这不会删除 ChatGPT 对话中的原消息。",
                        "删除本机记录",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                _inboxNotice=_replyStore.Delete(id)?"":"删除失败，记录未更改。";
                RefreshReplyInbox();
            };
            if(item is not null&&card.Child is StackPanel body){
                var when=PetText(item.When.ToString("MM-dd HH:mm"),11,PetMuted);
                when.Margin=new Thickness(0,5,0,0);
                body.Children.Add(when);
            }
            rows.Children.Add(card);
        }
        var nav=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(7)};
        void AddPage(string label,int increment,bool enabled){
            var button=PetButton(label,false);button.IsEnabled=enabled;button.Margin=new Thickness(0,0,6,0);
            button.Click+=(_,_)=>{_inboxPage+=increment;_inboxNotice="";RefreshReplyInbox();
                if(rows.Parent is ScrollViewer scroll)scroll.ScrollToTop();};
            nav.Children.Add(button);
        }
        if(files.Length>pageSize){
            AddPage("较新的回复",-1,_inboxPage>0);
            AddPage("更早的回复",1,(_inboxPage+1)*pageSize<files.Length);
            rows.Children.Add(nav);
        }
    }
}
