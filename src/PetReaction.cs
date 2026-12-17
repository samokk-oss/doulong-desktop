using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Forms = System.Windows.Forms;

namespace Doulong;

internal sealed partial class PetWindow
{
    private readonly MouseShake _mouseShake = new();
    private readonly Canvas _reactionLayer = new() { IsHitTestVisible=false, Visibility=Visibility.Collapsed };
    private readonly Polygon[] _stars = new Polygon[3];
    private long _dizzyStarted, _dizzyUntil;
    private int _lastReactionLeft=int.MinValue, _lastReactionTop=int.MinValue;

    private void ConfigureMouseReaction(Grid host)
    {
        host.Children.Add(_reactionLayer);
        var pale=new SolidColorBrush(Color.FromRgb(255,241,163)); pale.Freeze();
        var gold=new SolidColorBrush(Color.FromRgb(166,100,61)); gold.Freeze();
        for(int i=0;i<_stars.Length;i++)
        {
            var points=new PointCollection(10);
            for(int j=0;j<10;j++)
            {
                double angle=-Math.PI/2+j*Math.PI/5;
                double radius=j%2==0?7:3.0;
                points.Add(new Point(8+radius*Math.Cos(angle),8+radius*Math.Sin(angle)));
            }
            var star=new Polygon{ Points=points, Fill=pale, Stroke=gold, StrokeThickness=1.05,
                RenderTransformOrigin=new Point(0.5,0.5) };
            _stars[i]=star;
            _reactionLayer.Children.Add(star);
        }
    }

    // Uses only the already-observed local pointer position, retains at most 1.1 seconds in memory.
    private bool UpdateMouseReaction(long now)
    {
        bool blocked=_thinkingToken!=0 || !_gazeToggle.IsChecked || _dragging || _menu.IsOpen || _sizeDialog is not null ||
            _chatPanel?.IsVisible==true || Forms.Control.MouseButtons!=Forms.MouseButtons.None;
        if(_dizzyUntil!=0)
        {
            if(!blocked && now<_dizzyUntil)
            {
                PaintDizzy(now);
                return true;
            }
            _dizzyUntil=0;
            _reactionLayer.Visibility=Visibility.Collapsed;
            if(_state=="dizzy") SetState("idle",now);
        }
        if(blocked || _state!="idle" || !TryGetPetRect(out var rect))
        {
            _mouseShake.Clear();
            return false;
        }
        if(rect.Left!=_lastReactionLeft || rect.Top!=_lastReactionTop)
        {
            _mouseShake.Clear();
            _lastReactionLeft=rect.Left; _lastReactionTop=rect.Top;
        }
        var mouse=Forms.Cursor.Position;
        var radius=Math.Clamp(Math.Max(rect.Width,rect.Height)*1.18,125.0,255.0);
        if(!_mouseShake.Observe(now,mouse.X-(rect.Left+rect.Width*0.38),
            mouse.Y-(rect.Top+rect.Height*0.42),radius)) return false;

        EndRoam(now);
        SetState("dizzy",now);
        _dizzyStarted=now;
        CareClock.State=CareClock.State.Change(mood:-8);
        SaveCareIfChanged();
        _dizzyUntil=now+DizzyPlayback.Duration;
        _reactionLayer.Visibility=Visibility.Visible;
        PaintDizzy(now);
        return true;
    }

    private void PaintDizzy(long now)
    {
        long elapsed=now-_dizzyStarted;
        int frame=DizzyPlayback.FrameAt(elapsed);
        if(frame>=0 && frame!=_index)
        {
            _index=frame;
            SetRenderedFrame(_strips["dizzy"][frame]);
        }
        double ringHeight=_index==DizzyPlayback.LyingFrame?.22:_index==1||_index==3?.18:.15;
        double phase=elapsed/1000.0*5.4;
        double size=Math.Clamp(ActualWidth/144,0.55,1.6);
        double fade=Math.Min(1,Math.Max(0,(_dizzyUntil-now)/430.0));
        for(int i=0;i<_stars.Length;i++)
        {
            double angle=phase+i*2*Math.PI/_stars.Length;
            double x=ActualWidth*0.43+Math.Cos(angle)*ActualWidth*0.21;
            double y=ActualHeight*ringHeight+Math.Sin(angle)*ActualHeight*0.055;
            Canvas.SetLeft(_stars[i],x-8);
            Canvas.SetTop(_stars[i],y-8);
            _stars[i].Opacity=fade*(0.77+0.19*Math.Sin(angle));
            if(_stars[i].RenderTransform is not TransformGroup group)
            {
                group=new TransformGroup();
                group.Children.Add(new ScaleTransform(size,size));
                group.Children.Add(new RotateTransform());
                _stars[i].RenderTransform=group;
            }
            ((ScaleTransform)group.Children[0]).ScaleX=size;
            ((ScaleTransform)group.Children[0]).ScaleY=size;
            ((RotateTransform)group.Children[1]).Angle=angle*180/Math.PI*0.28;
        }
    }
}
