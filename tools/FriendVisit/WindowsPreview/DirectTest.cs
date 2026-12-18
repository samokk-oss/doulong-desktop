using System;using System.Linq;using System.Threading;using System.Threading.Tasks;using System.Net;

namespace Doulong.FriendVisit;

internal static class DirectTest
{
    internal static async Task Run()
    {
        IPAddress ip(string s)=>IPAddress.Parse(s);
        var chosen=DirectLan.Sort([(ip("127.0.0.1"),true,true),(ip("169.254.5.4"),true,true),
            (ip("192.168.9.2"),true,false),(ip("10.8.0.2"),false,true),(ip("192.168.9.5"),true,true),
            (ip("::1"),true,true),(ip("192.168.9.5"),true,true)]);
        if(!chosen.SequenceEqual(new[]{ip("192.168.9.5"),ip("192.168.9.2"),ip("10.8.0.2")})||DirectLan.DefaultPort!=28787)
            throw new InvalidOperationException("LAN defaults");
        DirectWindow.VerifyLayout();
        using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(24));var ct=limit.Token;
        using var host=new DirectHost(IPAddress.Loopback,0);
        var invite=host.Invite(IPAddress.Loopback,host.LocalInvite.Port);
        if(!DirectInvite.TryParse(invite.ToString(),out var parsed)||parsed!=invite||
           DirectInvite.TryParse(invite+"x",out _)||DirectInvite.TryParse(invite.ToString().Replace("127.0.0.1","127.1"),out _))throw new InvalidOperationException("invite");
        using var leader=new DirectClient();using var friend=new DirectClient();
        using var other=new DirectClient();using var fourth=new DirectClient();using var fifth=new DirectClient();
        using(var wrong=new DirectClient()){
            try{await wrong.Connect(invite with{Pin=new string('0',64)},ct);throw new InvalidOperationException("pin");}
            catch(System.Security.Authentication.AuthenticationException){}
        }
        if((await leader.Connect(host.LocalInvite,ct)).Actor!=0)throw new InvalidOperationException("host");
        using(var wrong=new DirectClient()){
            if((await wrong.Connect(invite with{Key=new string('0',32)},ct)).Error!="not-found")throw new InvalidOperationException("auth");
        }
        var a=(await friend.Connect(invite,ct)).Actor;var b=(await other.Connect(invite,ct)).Actor;
        if(a!=1||b!=2||(await fourth.Connect(invite,ct)).Actor!=3||(await fifth.Connect(invite,ct)).Error!="room-full")
            throw new InvalidOperationException("capacity");
        var declined=await friend.Exchange(new("request",b),ct);
        if((await other.Exchange(new("decline",declined.Visit!.Id),ct)).Visit is not null||
            (await friend.Exchange(new("poll"),ct)).Visit is not null)throw new InvalidOperationException("decline");
        var asking=await friend.Exchange(new("request",b),ct);
        if(asking.Visit?.Phase!=VisitPhase.Asking||(await other.Exchange(new("poll"),ct)).Visit?.Phase!=VisitPhase.Invited)
            throw new InvalidOperationException("consent");
        using var visitor=new DeskVisitView(_=>{},(_,_)=>{},()=>new System.Windows.Rect(-15000,-15000,600,400),()=>-14700);
        if((await leader.Exchange(new("accept",asking.Visit.Id),ct)).Error!="visit")throw new InvalidOperationException("wrong player");
        var approved=await other.Exchange(new("accept",asking.Visit.Id),ct);
        visitor.Apply(approved.Visit);
        if(approved.Visit?.Phase!=VisitPhase.Hosting||!visitor.VisitorVisible)throw new InvalidOperationException("visitor overlay");
        var nowAway=await friend.Exchange(new("pose",1,950,"wave"),ct);
        using var sign=new DeskVisitView(_=>{},(_,_)=>{},()=>new System.Windows.Rect(-15000,-15000,600,400),()=>-14700);
        sign.Apply(nowAway.Visit);
        var moved=await other.Exchange(new("poll"),ct);
        if(!sign.SignVisible||moved.Seq!=1||moved.X!=950||!visitor.ApplyPose(a,moved.Seq,moved.X,moved.Action))throw new InvalidOperationException("movement");
        var home=await friend.Exchange(new("return",asking.Visit.Id),ct);sign.Apply(home.Visit);
        var empty=await other.Exchange(new("poll"),ct);visitor.Apply(empty.Visit);
        if(sign.SignVisible||visitor.VisitorVisible)throw new InvalidOperationException("return");
        var two=await friend.Exchange(new("request",b),ct);
        visitor.Apply((await other.Exchange(new("accept",two.Visit!.Id),ct)).Visit);
        friend.Dispose();
        for(int i=0;i<10&&visitor.VisitorVisible;i++){
            await Task.Delay(75,ct);
            visitor.Apply((await other.Exchange(new("poll"),ct)).Visit);
        }
        if(visitor.VisitorVisible)throw new InvalidOperationException("drop guest");
        leader.Dispose();
        try{
            for(int i=0;i<10;i++){await Task.Delay(75,ct);await other.Exchange(new("poll"),ct);}
            throw new InvalidOperationException("drop host");
        }catch(System.IO.IOException){}
    }
}
