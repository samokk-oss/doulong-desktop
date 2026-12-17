using System;
using System.Linq;

namespace Doulong;

internal sealed partial class PetWindow
{
    private const string SadWalkAtlas="Doulong-Sad-Walk-Frames.png";
    private const string SadCarryAtlas="Doulong-Sad-Carry-Frames.png";
    private const string SadThinkAtlas="Doulong-Sad-Think-Frames.png";
    // Align the drawn muzzle, not the changing paw/tail extremes.
    private static readonly int[] SadWalkRegistration={257,245,242,253,245,241};
    private const int SadWalkFrameMs=96;
    private long? _sadWalkStarted;
    private Frame?[]? _sadWalkLeft,_sadWalkRight,_sadCarry,_sadThink;

    internal static int CheckSadActivity()
    {
        var groups=new[]{LoadSadWalk(false),LoadSadWalk(true),
            LoadCompleteSadStrip(SadCarryAtlas,false,178),LoadCompleteSadStrip(SadThinkAtlas,false,192)};
        for(int i=0;i<groups.Length;i++){
            if(groups[i].Length!=6||groups[i].Any(x=>x is null))return 185+i;
            var hashes=new System.Collections.Generic.HashSet<string>();
            foreach(var f in groups[i]){
                byte[] bits=new byte[192*208*4];
                f!.Value.Bitmap.CopyPixels(bits,192*4,0);
                hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bits)));
                if(f.Value.AlphaBottom<175)return 189+i;
            }
            if(hashes.Count!=6)return 193+i;
        }
        for(int n=0;n<18;n++){
            var step=SadWalkPhase(1000+n*SadWalkFrameMs,1000);
            if(step.Index!=n%6||step.Next!=1000+(n+1)*SadWalkFrameMs)return 197;
            if(SadWalkPhase(step.Next-1,1000).Index!=n%6)return 198;
        }
        return 0;
    }

    private static (int Index,long Next) SadWalkPhase(long now,long started)
    {
        long age=Math.Max(0,now-started);
        return ((int)(age/SadWalkFrameMs%6),now+SadWalkFrameMs-age%SadWalkFrameMs);
    }

    private Frame? SadWalk(string pose,long now,out long next)
    {
        next=0;
        if(pose is not ("left" or "right")||CareClock.State.Mood>=30){
            _sadWalkStarted=null;
            return null;
        }
        var art=pose=="right"?(_sadWalkRight??=LoadSadWalk(true)):(_sadWalkLeft??=LoadSadWalk(false));
        if(art.Length==0){_sadWalkStarted=null;return null;}
        var step=SadWalkPhase(now,_sadWalkStarted??=now);
        next=step.Next;
        return SadSlot(art,step.Index);
    }

    private static Frame?[] LoadSadWalk(bool mirror)
    {
        var art=ReadBodyStrip(SadWalkAtlas,faceRight:mirror,registrationX:SadWalkRegistration,maxHeight:192);
        return art.Length==6&&art.All(f=>f is not null)?art:Array.Empty<Frame?>();
    }
    private Frame? SadCarry(int pose)=>
        CareClock.State.Mood>=30?null:SadSlot(_sadCarry??=LoadCompleteSadStrip(SadCarryAtlas,false,178),pose);

    private Frame? SadThink(int pose)=>
        CareClock.State.Mood>=30?null:SadSlot(_sadThink??=LoadCompleteSadStrip(SadThinkAtlas,false,192),pose);

    private static Frame? SadSlot(Frame?[] strip,int index)=>index>=0&&index<strip.Length?strip[index]:null;

    private static Frame?[] LoadCompleteSadStrip(string name,bool mirror,int maxHeight)
    {
        var art=ReadBodyStrip(name,faceRight:mirror,maxHeight:maxHeight);
        return art.Length==6&&art.All(f=>f is not null)?art:Array.Empty<Frame?>();
    }
}
