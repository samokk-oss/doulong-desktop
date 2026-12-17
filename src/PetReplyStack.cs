using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;
using ShapePath=System.Windows.Shapes.Path;

namespace Doulong;

internal sealed partial class PetWindow
{
    private StackPanel? _replyCards;
    private ShapePath? _replyTail;
    private Canvas? _replyTailArea;
    private ScrollViewer? _replyScroll;
    private bool _repinScheduled,_scrollToNewest;
    private int _bubbleProbeWrites;
    private readonly ReplyDragState _bubbleDrag=new();

    private void AppendPersistentBubble(string value,BitmapSource? image=null,string? actionLabel=null,Func<bool>? action=null)
    {
        if(string.IsNullOrWhiteSpace(value)&&image is null)return;
        bool first=_bubble is null;
        if(first){
            var cards=new StackPanel();
            var scroll=new ScrollViewer{Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Background=Brushes.Transparent,
                MaxHeight=520,CanContentScroll=false,UseLayoutRounding=true,SnapsToDevicePixels=true};
            var tray=new DockPanel{LastChildFill=true,Background=Brushes.Transparent};
            _replyTail=new ShapePath{Fill=Tone(251,220,235),Stroke=Tone(177,143,210),StrokeThickness=1.65,StrokeLineJoin=PenLineJoin.Round,IsHitTestVisible=false};
            _replyTailArea=new Canvas{Height=19,Margin=new Thickness(0,-8,0,0),IsHitTestVisible=false};
            _replyTailArea.Children.Add(_replyTail);
            DockPanel.SetDock(_replyTailArea,Dock.Bottom);Panel.SetZIndex(_replyTailArea,1);
            tray.Children.Add(_replyTailArea);tray.Children.Add(scroll);
            var host=new Window{Owner=this,Title="豆龙的回复",Width=327,SizeToContent=SizeToContent.Height,
                ShowInTaskbar=false,ShowActivated=false,Topmost=true,AllowsTransparency=true,Background=Brushes.Transparent,
                WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,UseLayoutRounding=true,SnapsToDevicePixels=true,Content=tray,Left=-10000,Top=-10000};
            _bubble=host;_replyCards=cards;_replyScroll=scroll;
            host.ContentRendered+=(_,_)=>QueueBubblePosition();
            host.LocationChanged+=(_,_)=>{if(_bubbleDrag.Manual||_bubbleDrag.Moving)PointReplyTail(host);};
            host.SizeChanged+=(_,_)=>QueueBubblePosition();
            host.Closing+=(_,e)=>{if(_visibleReplies.Count>0)e.Cancel=true;};
            host.Closed+=(_,_)=>{
                if(!ReferenceEquals(_bubble,host))return;
                _bubble=null;_replyScroll=null;_replyCards=null;_replyTail=null;_replyTailArea=null;_scrollToNewest=false;
                _visibleReplies.Clear();_archiveErrors.Clear();_bubbleDrag.Manual=false;
            };
        }
        var entry=new ReplyInboxEntry(value,image,DateTimeOffset.Now);
        var (card,close)=ComposePetReplyCard(value,image);
        _visibleReplies.Add((card,entry));
        if(card.Child is StackPanel cardBody && cardBody.Children[0] is Grid heading && _bubble is Window hostForDrag)
            WireReplyDrag(heading,close,hostForDrag,_bubbleDrag,QueueBubblePosition);
        AutomationProperties.SetName(close,"收起这条回复到收件夹");
        close.ToolTip="收起到收件夹";
        close.Click+=(_,_)=>ArchiveVisibleReply(card);

        if(action is not null && !string.IsNullOrWhiteSpace(actionLabel) && card.Child is StackPanel body){
            var actionButton=PetButton(actionLabel,true);
            actionButton.HorizontalAlignment=HorizontalAlignment.Left;
            actionButton.Margin=new Thickness(0,9,0,0);
            var actionStatus=PetText("",12,PetMuted);
            actionStatus.Margin=new Thickness(0,5,0,0);
            actionStatus.Visibility=Visibility.Collapsed;
            AutomationProperties.SetLiveSetting(actionStatus,AutomationLiveSetting.Polite);
            bool actionRunning=false,actionSucceeded=false;
            actionButton.Click+=(_,_)=>{
                if(actionRunning||actionSucceeded)return;
                actionRunning=true;
                try{
                    if(action()){
                        actionSucceeded=true;
                        actionButton.IsEnabled=false;
                        DismissVisibleReply(card);
                        return;
                    }
                }catch(Exception ex) when(ex is not OutOfMemoryException and not StackOverflowException and not AccessViolationException){
                    // Keep the reminder and allow a retry; never expose exception data in the bubble.
                }finally{actionRunning=false;}
                actionStatus.Text="没能保存，请重试。";
                actionStatus.Visibility=Visibility.Visible;
                QueueBubblePosition();
            };
            body.Children.Add(actionButton);body.Children.Add(actionStatus);
        }
        _replyCards!.Children.Add(card);
        _scrollToNewest=true;
        if(first)_bubble!.Show();
        QueueBubblePosition();
    }

    private void PointReplyTail(Window stack)
    {
        if(_replyTail is not ShapePath tail || _replyTailArea is not Canvas area || !TryGetPetRect(out var pet))return;
        var hwnd=new WindowInteropHelper(stack).Handle;
        if(hwnd==IntPtr.Zero || !GetWindowRect(hwnd,out var b))return;
        double scale=VisualTreeHelper.GetDpi(stack).DpiScaleX;
        double width=stack.ActualWidth;
        double cardWidth=_replyScroll?.ViewportWidth is double viewport && viewport>0 && double.IsFinite(viewport) ? Math.Min(width,viewport) : width;
        if(!ReplyTailGeometry.TryCreate(width,cardWidth,(pet.Left+pet.Width*.39-b.Left)/scale,out var g))return;
        bool above=pet.Top+pet.Height*.49>=(b.Top+b.Bottom)*.5;
        var desiredDock=above?Dock.Bottom:Dock.Top;
        if(DockPanel.GetDock(area)!=desiredDock){
            DockPanel.SetDock(area,desiredDock);
            area.Margin=above?new Thickness(0,-8,0,0):new Thickness(0,0,0,-8);
        }
        double root=above?2:17, end=above?17:2, d=end-root;
        var shape=new StreamGeometry();
        using(var t=shape.Open()){
            t.BeginFigure(new Point(g.Left,root),true,false);
            t.BezierTo(new Point(g.Left,root+d*.28),new Point(g.Tip,root+d*.72),new Point(g.Tip,end),true,false);
            t.BezierTo(new Point(g.Tip,root+d*.72),new Point(g.Right,root+d*.28),new Point(g.Right,root),true,false);
        }
        shape.Freeze();tail.Data=shape;
    }
    private void QueueBubblePosition()
    {
        if(_bubble is null || _repinScheduled)return;
        _repinScheduled=true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render,()=>{
            _repinScheduled=false;
            if(_bubble is not {IsVisible:true} stack || _replyScroll is not ScrollViewer scroll)return;
            if(!_bubbleDrag.Moving){
                double? available=null;
                if(_bubbleDrag.Manual && ReplyWindowScreen(stack) is System.Windows.Forms.Screen screen)
                    available=screen.WorkingArea.Height/VisualTreeHelper.GetDpi(stack).DpiScaleY-32;
                else if(TryGetPetRect(out var pet)){
                    var desktop=AreaFor(pet);
                    available=(pet.Top-desktop.Top-24)/VisualTreeHelper.GetDpi(this).DpiScaleY;
                }
                if(available is double height){
                    var maximum=Math.Clamp(height,110,520);
                    if(Math.Abs(scroll.MaxHeight-maximum)>.5)scroll.MaxHeight=maximum;
                }
                if(_bubbleDrag.Manual)ClampManualReplyWindow(stack);
                else PinNearPet(stack,true);
            }
            PointReplyTail(stack);
            if(_scrollToNewest){
                _scrollToNewest=false;scroll.ScrollToEnd();
                var path=Environment.GetEnvironmentVariable("DOULONG_BUBBLE_VERIFY");
                if(_bubbleProbeWrites<3 && !string.IsNullOrWhiteSpace(path)){
                    try{
                        File.AppendAllText(path,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+" "+(_replyCards?.Children.Count??0)+Environment.NewLine);
                        _bubbleProbeWrites++;
                    }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
                }
            }
        });
    }
}
