using System;
using MouseButtonEventArgs=System.Windows.Input.MouseButtonEventArgs;
using MouseEventArgs=System.Windows.Input.MouseEventArgs;
using MouseButtonState=System.Windows.Input.MouseButtonState;
using Forms=System.Windows.Forms;

namespace Doulong;

internal sealed partial class PetWindow
{
    private readonly PetClickGate _petClicks=new();

    private void PetPress(MouseButtonEventArgs e)
    {
        if(_chatPanel?.IsVisible==true || _menu.IsOpen || _sizeDialog is not null) return;
        var p=Forms.Cursor.Position;
        WakeNest(Environment.TickCount64);var doubleBox=Forms.SystemInformation.DoubleClickSize;
        long now=Environment.TickCount64;
        AbortBowlEating(now);
        if(TryPressInvitationYarn(now,p)){_petClicks.Clear();e.Handled=true;return;}
        if(_petClicks.Press(now,p.X,p.Y,Forms.SystemInformation.DoubleClickTime,doubleBox.Width,doubleBox.Height)){
            FinishDrag();
            e.Handled=true;
            UpdateYarnInvitationPreflight(now);
            OpenChatPanel();
            return;
        }
        if(_goalX is not null || _bridgeDestination is not null)EndRoam(now);
        _pet.CaptureMouse();
        e.Handled=true;
    }

    private void PetPointerMoved(MouseEventArgs e)
    {
        if(_dragging){DragAlongTaskbar(e);return;}
        if(!_petClicks.IsPressed)return;
        if(e.LeftButton!=MouseButtonState.Pressed){_petClicks.Clear();return;}
        var p=Forms.Cursor.Position;
        var box=Forms.SystemInformation.DragSize;
        int start=_petClicks.StartX;
        if(!_petClicks.DragStarted(p.X,p.Y,Math.Max(3,box.Width/2),Math.Max(3,box.Height/2)))return;
        if(StartDrag(start)){DragAlongTaskbar(e);e.Handled=true;}
    }

    private void PetRelease(MouseButtonEventArgs e)
    {
        if(_dragging){e.Handled=true;FinishDrag(true);return;}
        if(_yarnInvite.Pressed)
        {
            _yarnInvite.Release();
            if(_pet.IsMouseCaptured)_pet.ReleaseMouseCapture();
            e.Handled=true;return;
        }
        if(!_petClicks.IsPressed)return;
        var pos=Forms.Cursor.Position;
        var drag=Forms.SystemInformation.DragSize;
        _petClicks.Release(pos.X,pos.Y,Math.Max(3,drag.Width/2),Math.Max(3,drag.Height/2));
        if(_pet.IsMouseCaptured)_pet.ReleaseMouseCapture();
        e.Handled=true;
    }

    private void UpdatePetClick(long now)
    {
        if(!_petClicks.Pop(now))return;
        if(_menu.IsOpen || _dragging || _sizeDialog is not null || _chatPanel?.IsVisible==true)return;
        StartPetPlay(Game.Pat);
    }
}
