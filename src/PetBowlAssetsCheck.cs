using System;
using System.Linq;
namespace Doulong;
internal sealed partial class PetWindow{
    internal static int CheckBowlAssets(){
        if(KitchenImage("Doulong-Food-Bowl.png") is not {PixelWidth:>=100} art||!CheckFoodBowlBounds())return 131;
        if(AlphaBottom(art)<art.PixelHeight/2)return 132;
        if(PondFloatArt() is not {PixelWidth:>1,PixelHeight:>1} floatImage||floatImage.PixelHeight<floatImage.PixelWidth*1.6)return 135;
        var castAt=DateTimeOffset.UtcNow;
        var cast=new PondCast("goldfish",castAt,castAt.AddMilliseconds(DoulongPondCore.HookAnimationMs));
        var waiting=PondFloatMotion(cast,castAt.AddMilliseconds(410));
        var tug=PondFloatMotion(cast,castAt.AddMilliseconds(980));
        if(PondFloatMotion(null,castAt).Visible||Math.Abs(waiting.Offset)>1.6||waiting.Splash!=0||tug.Offset<12||tug.Splash<.85)return 136;
        if(KitchenMenu.Any(k=>k.Price<=0)||KitchenDefault!=(3,7,1)||KitchenMenu[2].Fullness!=33||KitchenMenu[2].Mood!=8||!KitchenMenu[0].IsLiquid||KitchenMenu.Skip(1).Any(x=>x.IsLiquid))return 137;
        if(ReadDishSprites().Any(frame=>frame is null))return 138;
        for(int i=1;i<KitchenMenu.Length;i++){
            var cheap=KitchenMenu[i-1];var better=KitchenMenu[i];
            if(better.Price<=cheap.Price||better.Fullness*cheap.Price<=cheap.Fullness*better.Price||
                better.Mood*cheap.Price<=cheap.Mood*better.Price)return 198;
        }
        var invite=new YarnInvitationGate();
        invite.Start(100);
        const long later=9000100;
        if(!invite.TargetReady(later)||!invite.Press(later,true)||
            invite.Poll(later+574,true,true)||!invite.Poll(later+575,false,true)||invite.Active)return 139;
        var poses=ReadBodyStrip("Doulong-Eat-Frames.png",maxHeight:187);
        if(!ReadBodyStrip("Doulong-Yarn-Walk-Frames.png").All(x=>x is not null)||!ReadBodyStrip("Doulong-Yarn-Walk-Frames.png",true).All(x=>x is not null))return 134;
        return poses.Length==6&&poses.All(x=>x is not null)?0:133;
    }
}