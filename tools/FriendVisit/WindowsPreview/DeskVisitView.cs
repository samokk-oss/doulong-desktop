using System;using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Doulong.FriendVisit;

public enum VisitPhase { Asking, Invited, Away, Hosting }
public sealed record VisitSnapshot(int Id, int Peer, VisitPhase Phase);

/// <summary>Desktop-only projection: local position/visibility are supplied by the owner, not by the remote peer.</summary>
public sealed class DeskVisitView : IDisposable
{
    private readonly Action<bool> setLocalPetHidden;
    private readonly Action<string,int> command;
    private readonly Func<Rect> workArea;
    private readonly Func<double> originalX;
    private Window? sign, visitor;
    private Grid? guestArt;
    private VisitSnapshot? state;
    private int sequence = -1;
    private bool hidden, disposed;

    internal bool SignVisible => sign?.IsVisible == true;
    internal bool VisitorVisible => visitor?.IsVisible == true;
    internal double? VisitorX => visitor?.Left;
    internal Button? ReturnButton { get; private set; }
    internal Button? DismissButton { get; private set; }

    public DeskVisitView(Action<bool> hidePet, Action<string,int> command, Func<Rect> area, Func<double> originalX)
    {
        setLocalPetHidden = hidePet;
        this.command = command;
        workArea = area;
        this.originalX = originalX;
    }

    // The transport adapter must strictly parse protocol messages and dispatch on the WPF UI thread.
    // The pet is hidden only once the recipient has accepted and the sign can appear.
    public void Apply(VisitSnapshot? next)
    {
        if (disposed || state == next) return;
        if (next is not null && (next.Id <= 0 || next.Peer < 0 || !Enum.IsDefined(next.Phase))) return;
        state = next;
        CloseOverlays();
        if (next is not null && next.Phase == VisitPhase.Away)
        {
            sign = MakeSign(next.Id);
            var a=workArea();
            sign.Left=Fit(originalX(),a.Left,a.Right-sign.Width);
            sign.Top=Fit(a.Bottom-sign.Height,a.Top,a.Bottom);
            sign.Show();
            SetHidden(true);
        }
        else if (next is not null && next.Phase == VisitPhase.Hosting)
        {
            visitor = MakeVisitor(next.Id);
            LocateVisitor(650);
            visitor.Show();
        }
    }

    public bool ApplyPose(int actor, int seq, int x, string action)
    {
        if (disposed || state?.Phase != VisitPhase.Hosting || actor != state.Peer || x is < 0 or > 1000
            || seq < 0 || seq <= sequence || action is not ("idle" or "walk" or "wave") || guestArt is null) return false;
        sequence = seq; LocateVisitor(x);
        if (action == "wave")
        {
            var tilt = new RotateTransform(0);
            guestArt.RenderTransformOrigin = new Point(.52,.9);
            guestArt.RenderTransform = tilt;
            tilt.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimationUsingKeyFrames
            {
                Duration=TimeSpan.FromMilliseconds(650), FillBehavior=FillBehavior.Stop,
                KeyFrames={
                    new LinearDoubleKeyFrame(-8,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(170))),
                    new LinearDoubleKeyFrame(8,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(360))),
                    new LinearDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(650)))
                }
            });
        }
        return true;
    }
    private void LocateVisitor(int x)
    {
        if (visitor is null) return;
        var a=workArea();
        visitor.Left=a.Left+Math.Max(0,a.Width-visitor.Width)*x/1000d;
        visitor.Top=Fit(a.Bottom-visitor.Height,a.Top,a.Bottom);
    }
    private static double Fit(double x,double lo,double hi)=>Math.Clamp(double.IsFinite(x)?x:lo,lo,Math.Max(lo,hi));
    private static Window Surface(string title,double width,double height)=>new()
    {
        Title=title,Width=width,Height=height,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
        AllowsTransparency=true,Background=Brushes.Transparent,Topmost=true,ShowInTaskbar=false,
        ShowActivated=false, WindowStartupLocation=WindowStartupLocation.Manual, UseLayoutRounding=true
    };
    private static Brush ColorOf(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
    private static Image Art(string name)=>new()
    {
        Source=new BitmapImage(new Uri("pack://application:,,,/Art/"+name,UriKind.Absolute)),
        Stretch=Stretch.Uniform, IsHitTestVisible=false
    };
    private Window MakeSign(int id)
    {
        var w=Surface("豆龙去串门了",225,137);
        var g=new Grid();
        g.Children.Add(Art("WoodSign.png"));
        var labels=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,0,10)};
        labels.Children.Add(new TextBlock{Text="豆龙去串门了",FontSize=19,FontWeight=FontWeights.Bold,Foreground=ColorOf("#5E3127"),HorizontalAlignment=HorizontalAlignment.Center});
        ReturnButton=Chip("叫它回家",()=>command("return",id));
        labels.Children.Add(ReturnButton);
        g.Children.Add(labels);w.Content=g;
        return w;
    }
    private Window MakeVisitor(int id)
    {
        var w=Surface("来串门的豆龙",157,169);
        var p=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom};
        DismissButton=Chip("送它回家",()=>command("dismiss",id));
        p.Children.Add(DismissButton);
        guestArt=new Grid{Width=125,Height=115,IsHitTestVisible=false};
        guestArt.Children.Add(Art("Visitor.png"));p.Children.Add(guestArt);
        p.Children.Add(new TextBlock{Text="来串门的豆龙",Foreground=ColorOf("#48266A"),Background=ColorOf("#ECD8FA"),FontWeight=FontWeights.SemiBold,Padding=new Thickness(8,2,8,2),HorizontalAlignment=HorizontalAlignment.Center});
        w.Content=p;
        return w;
    }
    private static Button Chip(string label,Action onClick)
    {
        var b=new Button{Content=label,Padding=new Thickness(9,2,9,2),FontSize=11,HorizontalAlignment=HorizontalAlignment.Center,
            Foreground=ColorOf("#48266A"),Background=ColorOf("#FBEAF8"),BorderBrush=ColorOf("#B18BCC"),Margin=new Thickness(0,4,0,4)};
        AutomationProperties.SetName(b,label);
        b.Click+=(_,_)=>onClick();
        return b;
    }
    private void SetHidden(bool value){if(hidden!=value){hidden=value;setLocalPetHidden(value);}}
    private void CloseOverlays()
    {
        sign?.Close();sign=null;ReturnButton=null;
        visitor?.Close();visitor=null;DismissButton=null;guestArt=null;sequence=-1;
        SetHidden(false);
    }
    public void Dispose(){if(disposed)return;disposed=true;state=null;CloseOverlays();}
}
