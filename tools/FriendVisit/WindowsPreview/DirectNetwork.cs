using System;using System.Collections.Generic;using System.Linq;using System.Threading;using System.Threading.Tasks;using System.IO;
using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace Doulong.FriendVisit;

internal static class DirectLan
{
    internal const int DefaultPort=28787;
    internal static bool IsUsable(IPAddress ip)
    {
        if(ip.AddressFamily!=AddressFamily.InterNetwork)return false;
        var b=ip.GetAddressBytes();
        return b[0] is >0 and <224 and not 127 && !(b[0]==169&&b[1]==254);
    }
    internal static IPAddress[] Sort(IEnumerable<(IPAddress Ip,bool Physical,bool Gateway)> a)=>a
        .Where(x=>IsUsable(x.Ip))
        .OrderByDescending(x=>x.Physical).ThenByDescending(x=>x.Gateway)
        .ThenBy(x=>x.Ip.ToString(),StringComparer.Ordinal).Select(x=>x.Ip).Distinct().ToArray();
    internal static IPAddress[] Discover()
    {
        var a=new List<(IPAddress,bool,bool)>();
        try{
            foreach(var n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()){
                if(n.OperationalStatus!=System.Net.NetworkInformation.OperationalStatus.Up)continue;
                var type=n.NetworkInterfaceType;
                if(type is System.Net.NetworkInformation.NetworkInterfaceType.Loopback or System.Net.NetworkInformation.NetworkInterfaceType.Tunnel)continue;
                try{
                    var props=n.GetIPProperties();
                    bool gw=props.GatewayAddresses.Any(g=>IsUsable(g.Address));
                    bool physical=type is System.Net.NetworkInformation.NetworkInterfaceType.Ethernet or System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211;
                    var details=n.Description;
                    if(details.Contains("virtual",StringComparison.OrdinalIgnoreCase)||details.Contains("vpn",StringComparison.OrdinalIgnoreCase)||
                       details.Contains("TAP",StringComparison.OrdinalIgnoreCase)||details.Contains("Hyper-V",StringComparison.OrdinalIgnoreCase))physical=false;
                    foreach(var addr in props.UnicastAddresses)a.Add((addr.Address,physical,gw));
                }catch(System.Net.NetworkInformation.NetworkInformationException){}
            }
        }catch(System.Net.NetworkInformation.NetworkInformationException){}
        return Sort(a);
    }
}

internal sealed record DirectInvite(IPAddress Address,int Port,string Key,string Pin)
{
    public override string ToString()=>$"DL1-{Address}:{Port}-{Key}-{Pin}";
    internal static bool TryParse(string s,out DirectInvite? invite)
    {
        invite=null;
        if(s.Length>125)return false;
        var m=System.Text.RegularExpressions.Regex.Match(s,@"\ADL1-([0-9.]{7,15}):([0-9]{1,5})-([0-9A-F]{32})-([0-9A-F]{64})\z");
        if(!m.Success||!IPAddress.TryParse(m.Groups[1].Value,out var ip)||ip.AddressFamily!=AddressFamily.InterNetwork||
            ip.ToString()!=m.Groups[1].Value||ip.GetAddressBytes()[0] is 0 or >=224||
            !int.TryParse(m.Groups[2].Value,out var port)||port is <1024 or >65535)return false;
        invite=new(ip,port,m.Groups[3].Value,m.Groups[4].Value);return true;
    }
}
internal sealed record DirectCommand(string Op,int Id=0,int X=0,string? Action=null,string? Key=null);
internal sealed record DirectState(int Actor,int[] Members,VisitSnapshot? Visit,int Seq,int X,string Action,string? Error=null);

internal static class DirectWire
{
    internal static async Task<T> Read<T>(Stream s,CancellationToken ct)
    {
        var size=new byte[2];
        await s.ReadExactlyAsync(size,ct);
        var n=size[0]*256+size[1];
        if(n is <1 or >1024)throw new InvalidDataException();
        var data=new byte[n];
        await s.ReadExactlyAsync(data,ct);
        return JsonSerializer.Deserialize<T>(data,new JsonSerializerOptions{MaxDepth=6})??throw new InvalidDataException();
    }
    internal static async Task Write<T>(Stream s,T value,CancellationToken ct)
    {
        var data=JsonSerializer.SerializeToUtf8Bytes(value);
        if(data.Length is <1 or >1024)throw new InvalidDataException();
        var frame=new byte[data.Length+2];frame[0]=(byte)(data.Length>>8);frame[1]=(byte)data.Length;
        data.CopyTo(frame,2);await s.WriteAsync(frame,ct);
    }
}

internal sealed class DirectHost : IDisposable
{
    private readonly object gate=new();
    private readonly CancellationTokenSource stop=new();
    private readonly TcpListener listener;
    private readonly X509Certificate2 certificate;
    private readonly SemaphoreSlim handshake=new(8,8);
    private readonly string hostKey=Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    private readonly string guestKey=Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    private readonly Dictionary<int,(int Seq,int X,string Action)> players=[];
    private readonly Dictionary<int,TcpClient> clients=[];
    private readonly Dictionary<int,Visit> visits=[];
    private sealed record Visit(int From,int To,long Until,bool Active);
    private readonly string pin;
    private readonly IPAddress bound;
    private int nextPlayer,nextVisit;
    private int disposed;
    private readonly long expires=Environment.TickCount64+600000;
    internal DirectHost(IPAddress bind,int port)
    {
        bound=bind;
        listener=new TcpListener(bind,port);
        using var ec=ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var req=new CertificateRequest("CN=Doulong local room",ec,HashAlgorithmName.SHA256);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature,true));
        using var generated=req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddDays(1));
        var pw=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var pfx=generated.Export(X509ContentType.Pkcs12,pw);
        try{certificate=X509CertificateLoader.LoadPkcs12(pfx,pw,X509KeyStorageFlags.UserKeySet);}
        finally{CryptographicOperations.ZeroMemory(pfx);}
        pin=certificate.GetCertHashString(HashAlgorithmName.SHA256);
        try{listener.Start(12);}catch{certificate.Dispose();throw;}
        _=Accept();
    }
    internal DirectInvite LocalInvite=>new(bound.Equals(IPAddress.Any)?IPAddress.Loopback:bound,((IPEndPoint)listener.LocalEndpoint).Port,hostKey,pin);
    internal DirectInvite Invite(IPAddress advertised,int externalPort)=>new(advertised,externalPort,guestKey,pin);
    private static bool Same(string? s,string key)
    {
        if(s is null||s.Length!=32)return false;
        return CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(s),System.Text.Encoding.ASCII.GetBytes(key));
    }
    private async Task Accept()
    {
        try{
            while(!stop.IsCancellationRequested){
                var tcp=await listener.AcceptTcpClientAsync(stop.Token);
                if(!handshake.Wait(0)){tcp.Dispose();continue;}
                _=Serve(tcp);
            }
        }catch(Exception e) when(e is OperationCanceledException or ObjectDisposedException or SocketException){}
    }
    private async Task Serve(TcpClient tcp)
    {
        var actor=-1;var permit=true;
        using var owned=tcp;
        try{
            tcp.NoDelay=true;
            using var ssl=new SslStream(tcp.GetStream());
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(6));
            await ssl.AuthenticateAsServerAsync(new SslServerAuthenticationOptions{ServerCertificate=certificate,EnabledSslProtocols=System.Security.Authentication.SslProtocols.Tls13|System.Security.Authentication.SslProtocols.Tls12},timeout.Token);
            var hello=await DirectWire.Read<DirectCommand>(ssl,timeout.Token);
            string? failure=null;
            lock(gate){
                if(stop.IsCancellationRequested)return;
                if(hello.Op=="join"&&Same(hello.Key,hostKey)&&IPAddress.IsLoopback(((IPEndPoint)tcp.Client.RemoteEndPoint!).Address)&&!players.ContainsKey(0))actor=0;
                else if(hello.Op!="join"||!Same(hello.Key,guestKey)||Environment.TickCount64>=expires||!players.ContainsKey(0))failure="not-found";
                else if(players.Count>=4||nextPlayer>=100000)failure="room-full";
                else actor=++nextPlayer;
                if(actor>=0){players.Add(actor,(-1,650,"idle"));clients.Add(actor,tcp);}
            }
            if(actor<0){await DirectWire.Write(ssl,new DirectState(-1,[],null,-1,650,"idle",failure),timeout.Token);return;}
            handshake.Release();permit=false;
            await DirectWire.Write(ssl,Apply(actor,new("poll")),timeout.Token);
            while(!stop.IsCancellationRequested){
                timeout.CancelAfter(TimeSpan.FromSeconds(8));
                var cmd=await DirectWire.Read<DirectCommand>(ssl,timeout.Token);
                if(cmd.Op=="leave")return;
                if(cmd.Key is not null)return;
                var state=Apply(actor,cmd);
                await DirectWire.Write(ssl,state,timeout.Token);
                await Task.Delay(30,timeout.Token);
            }
        }catch(Exception e) when(e is AuthenticationException or IOException or SocketException or JsonException or InvalidDataException or OperationCanceledException or ObjectDisposedException){}
        finally{
            if(permit)handshake.Release();
            if(actor>=0){
                lock(gate){
                    players.Remove(actor);clients.Remove(actor);
                    foreach(var id in visits.Where(x=>x.Value.From==actor||x.Value.To==actor).Select(x=>x.Key).ToArray())visits.Remove(id);
                }
                if(actor==0)Dispose();
            }
        }
    }
    private DirectState Apply(int actor,DirectCommand c)
    {
        lock(gate){
            var now=Environment.TickCount64;
            foreach(var id in visits.Where(x=>!x.Value.Active&&x.Value.Until<=now).Select(x=>x.Key).ToArray())visits.Remove(id);
            string? error=null;
            if(c.Op=="pose"&&c.Id>=0&&c.X is >=0 and <=1000&&c.Action is ("walk" or "wave" or "idle")&&players.TryGetValue(actor,out var old)&&c.Id>old.Seq)
                players[actor]=(c.Id,c.X,c.Action);
            else if(c.Op=="request"){
                if(c.Id==actor||!players.ContainsKey(c.Id)||visits.Values.Any(x=>x.From==actor||x.To==actor||x.From==c.Id||x.To==c.Id)||nextVisit>=100000)error="visit";
                else visits.Add(++nextVisit,new(actor,c.Id,now+25000,false));
            }
            else if(c.Op is "accept" or "decline" or "return" or "dismiss"){
                if(!visits.TryGetValue(c.Id,out var x))error="visit";
                else if(c.Op=="accept"&&!x.Active&&x.To==actor)visits[c.Id]=x with{Active=true};
                else if((c.Op=="decline"&&!x.Active&&x.To==actor)||(c.Op=="dismiss"&&x.Active&&x.To==actor)||(c.Op=="return"&&x.Active&&x.From==actor))visits.Remove(c.Id);
                else error="visit";
            }
            else if(c.Op!="poll"&&c.Op!="pose")error="unsupported";
            VisitSnapshot? v=null;
            foreach(var (id,row) in visits){
                if(row.From==actor)v=new(id,row.To,row.Active?VisitPhase.Away:VisitPhase.Asking);
                else if(row.To==actor)v=new(id,row.From,row.Active?VisitPhase.Hosting:VisitPhase.Invited);
                if(v is not null)break;
            }
            var pose=v?.Phase==VisitPhase.Hosting&&players.TryGetValue(v.Peer,out var p)?p:(Seq:-1,X:650,Action:"idle");
            return new(actor,players.Keys.Order().ToArray(),v,pose.Seq,pose.X,pose.Action,error);
        }
    }
    public void Dispose()
    {
        if(Interlocked.Exchange(ref disposed,1)!=0)return;
        stop.Cancel();listener.Stop();
        lock(gate){foreach(var tcp in clients.Values)tcp.Dispose();}
        certificate.Dispose();
    }
}

internal sealed class DirectClient : IDisposable
{
    private readonly TcpClient tcp=new(AddressFamily.InterNetwork);
    private SslStream? ssl;
    internal async Task<DirectState> Connect(DirectInvite invite,CancellationToken ct)
    {
        await tcp.ConnectAsync(invite.Address,invite.Port,ct);
        tcp.NoDelay=true;
        var pin=Convert.FromHexString(invite.Pin);
        ssl=new SslStream(tcp.GetStream(),false,(_,cert,_,_)=>cert is not null&&
            CryptographicOperations.FixedTimeEquals(cert.GetCertHash(HashAlgorithmName.SHA256),pin));
        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions{TargetHost="doulong.local",EnabledSslProtocols=System.Security.Authentication.SslProtocols.Tls12|System.Security.Authentication.SslProtocols.Tls13},ct);
        return await Exchange(new("join",Key:invite.Key),ct);
    }
    internal async Task<DirectState> Exchange(DirectCommand c,CancellationToken ct)
    {
        if(ssl is null)throw new InvalidOperationException();
        await DirectWire.Write(ssl,c,ct);
        var state=await DirectWire.Read<DirectState>(ssl,ct);
        if(state.Members is null||state.Members.Length>4||state.Members.Any(x=>x is <0 or >100000)||
            state.Members.Distinct().Count()!=state.Members.Length||state.Actor is <-1 or >100000||
            (state.Actor>=0&&!state.Members.Contains(state.Actor))||
            (state.Visit is { } v&&(v.Id is <1 or >100000||v.Peer==state.Actor||!state.Members.Contains(v.Peer)||!Enum.IsDefined(v.Phase)))||
            state.X is <0 or >1000||state.Seq< -1||state.Action is not ("walk" or "wave" or "idle"))
            throw new InvalidDataException();
        return state;
    }
    public void Dispose(){tcp.Dispose();ssl?.Dispose();}
}
