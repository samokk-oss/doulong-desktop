using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace Doulong;

internal sealed partial class PetWindow
{
    private const string CarryAtlas="Doulong-Carry-Frames.png";
    private Frame?[]? _carryArt;
    private long _carryStarted,_carryReleased;
    private int _carryPose=-1,_carryHeldPose;

    private void BeginCarry(long now)
    {
        _dizzyUntil=0;_reactionLayer.Visibility=System.Windows.Visibility.Collapsed;
        _mouseShake.Clear();
        _carryArt??=ReadBodyStrip(CarryAtlas,maxHeight:178);
        _carryReleased=0;_carryStarted=now;
        PaintCarry(0);
    }

    private void ReleaseCarry(long now)
    {
        if(_carryPose<0)return;
        _carryHeldPose=_carryPose;_carryReleased=now;
    }

    private void PaintCarry(int frame)
    {
        var appearance=SadCarry(frame)??_carryArt![frame]??_strips["look"][0];
        if(_carryPose==frame&&_renderedFrame is Frame shown&&ReferenceEquals(shown.Bitmap,appearance.Bitmap))return;
        _carryPose=frame;
        SetRenderedFrame(appearance);
    }

    private bool UpdateCarry(long now)
    {
        if(_dragging)
        {
            PaintCarry(CarryPlayback.WhileHeld(now-_carryStarted));
            return true;
        }
        if(_carryReleased==0)return false;
        int index=CarryPlayback.WhileReleased(now-_carryReleased,_carryHeldPose);
        if(index>=0){PaintCarry(index);return true;}
        _carryReleased=0;_carryPose=-1;
        SetState("idle",now);
        return false;
    }

    internal static int CheckCarryArt()
    {
        var strip=ReadBodyStrip(CarryAtlas,maxHeight:178);
        var distinct=new HashSet<string>();
        var bytes=new byte[192*208*4];
        foreach(var pose in strip){
            if(pose is not Frame f || f.AlphaBottom<197 || f.AlphaBottom>207 || !f.Bitmap.IsFrozen)return 54;
            f.Bitmap.CopyPixels(bytes,192*4,0);
            distinct.Add(Convert.ToHexString(SHA256.HashData(bytes)));
        }
        return distinct.Count==6?0:55;
    }
}
