using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Doulong;

static void Check(bool condition, string description)
{
    if (!condition) throw new Exception(description);
}
var devices = new[] { new WorkArea(0, 0, 1920, 1040), new WorkArea(-1920, 80, 0, 1120), new WorkArea(1920, -280, 4480, 1120) };
int cases = 0;
foreach (var device in devices)
{
    foreach (int width in new[] { 96, 144, 192, 256, 400 })
    {
        foreach (int direction in new[] { -1, 1 })
        {
            for (int x = device.Left - 50; x < device.Right + 100; x += 37)
            {
                var point = RoamGeometry.Clamp(device, x, device.Bottom + 200, width, 208);
                int goal = RoamGeometry.TargetX(device, point.x, width, direction, 149);
                Check(goal >= device.Left && goal + width <= device.Right, "Target outside active screen");
                Check(point.y >= device.Top && point.y + 208 <= device.Bottom, "Clamped height exceeds screen");
                int current = point.x, iterations = 0;
                while (current != goal)
                {
                    current = RoamGeometry.Step(current, goal, 3);
                    Check(current >= device.Left && current + width <= device.Right, "Frame outside active screen");
                    Check(++iterations < 100, "Pet did not reach goal");
                }
                cases++;
            }
        }
    }
}
foreach(var (name, count) in new[]{("idle",6),("left",8),("right",8)})
{
    var files = Directory.GetFiles(Path.Combine(args[0],name),"*.png");
    Check(files.Length == count,"Wrong frame count: "+name);
    foreach(var path in files)
    {
        using var bitmap = new Bitmap(path);
        Check(bitmap.Width == 192 && bitmap.Height == 208, "Wrong sprite dimensions");
        Check(Image.IsAlphaPixelFormat(bitmap.PixelFormat), "Expected alpha-enabled image");
        bool visible = false, transparent = false;
        for(int y=0;y<bitmap.Height;y+=3)
            for(int x=0;x<bitmap.Width;x+=3)
            {
                byte a = bitmap.GetPixel(x,y).A;
                visible |= a>127;
                transparent |= a==0;
            }
        Check(visible && transparent, "Blank or opaque frame: "+path);
    }
}
Console.WriteLine($"{cases} motion cases passed; all 22 PNG animation frames decoded.");

int interestCases=0;
foreach(var screen in devices)
foreach(int w in new[]{96,144,192,256})
foreach(int seed in System.Linq.Enumerable.Range(0,35))
{
    int h=(w*208+191)/192, x=screen.Left+220, y=screen.Top+340;
    var active=new WorkArea(screen.Left+360,screen.Top+160,screen.Left+900,screen.Top+690);
    InterestPoint? chosen=InterestPlanner.Pick(screen,x,y,w,h,active,screen.Right-4,screen.Bottom-4,null,seed);
    Check(chosen.HasValue,"Expected nearby destination");
    var q=chosen.GetValueOrDefault();
    Check(q.X>=screen.Left && q.Y>=screen.Top && q.X+w<=screen.Right && q.Y+h<=screen.Bottom,"Interest outside work area");
    Check(q.Kind==InterestKind.WindowEdge,"A nearby foreground window edge should win");
    Check(InterestPlanner.ClearOfPointer(q.X,q.Y,w,h,screen.Right-4,screen.Bottom-4),"Target near pointer");
    var next=InterestPlanner.Pick(screen,x,y,w,h,active,screen.Right-4,screen.Bottom-4,q,seed);
    if(next is InterestPoint other) Check(other.X!=q.X || other.Y!=q.Y,"Repeated previous interest point");
    var fallback=InterestPlanner.Pick(screen,x,y,w,h,null,screen.Right-4,screen.Bottom-4,null,seed);
    Check(fallback.HasValue && fallback.GetValueOrDefault().Kind!=InterestKind.WindowEdge,"Invalid fallback");
    interestCases++;
}
Check(InterestPlanner.Pick(new WorkArea(0,0,120,120),0,0,200,200,null,0,0,null,1)==null,"Pet should not roam if it cannot fit");
Check(!InterestPlanner.ClearOfPointer(100,100,144,156,110,120),"Pointer inside pet should block motion");
Check(!InterestPlanner.ClearOfPointer(100,100,144,156,25,120),"Pointer buffer should block motion");
Console.WriteLine($"{interestCases} interest-point cases passed.");
Check(PetSize.Width(100)==144 && PetSize.Height(100)==156,"Default size should be unchanged");
Check(PetSize.Clamp(0)==50 && PetSize.Clamp(999)==200, "Slider bounds");
double previousWidth=0;
for(int percent=PetSize.Minimum; percent<=PetSize.Maximum;percent++)
{
    double w=PetSize.Width(percent), h=PetSize.Height(percent);
    Check(w>previousWidth && Math.Abs(h/w-208.0/192)<1e-10,"Slider must scale smoothly while preserving aspect ratio");
    previousWidth=w;
}
Console.WriteLine("All 151 slider sizes validated.");
for (int i=0;i<16;i++)
{
    double angle=i*Math.PI/8;
    Check(CursorGaze.SelectFrame(100*Math.Sin(angle),-100*Math.Cos(angle),null)==i,"Incorrect gaze sector "+i);
}
Check(CursorGaze.SelectFrame(0,0,null)==null,"Near-pointer dead zone should show idle");
var lookFrames=Directory.GetFiles(Path.Combine(args[0],"look"),"*.png");
Check(lookFrames.Length==16,"Expected 16 gaze frames");
foreach(var path in lookFrames)
{
    using var bitmap = new Bitmap(path);
    Check(bitmap.Width==192 && bitmap.Height==208 && Image.IsAlphaPixelFormat(bitmap.PixelFormat),"Bad gaze frame");
}
Console.WriteLine("All 16 gaze directions and original PNGs validated.");
int laneCases=0;
foreach (var screen in devices)
foreach (int h in new[]{78,156,208,312})
{
    var work = screen with { Bottom = screen.Bottom - 40 };
    var bar = new WorkArea(screen.Left, screen.Bottom - 40, screen.Right, screen.Bottom);
    Check(TaskbarLane.Top(screen, work, bar, 144, h) == bar.Top - h, "Taskbar top lane");
    Check(TaskbarLane.Top(screen, screen, bar, 144, h) == bar.Top - h, "Visible auto-hide tray temporarily occupies edge");
    var hidden = bar with {Top=screen.Bottom-2};
    Check(TaskbarLane.Top(screen, screen, hidden, 144, h) == screen.Bottom - h, "Auto-hidden tray fallback");
    var wrong = new WorkArea(screen.Left, screen.Top, screen.Left+38, screen.Bottom);
    Check(TaskbarLane.Top(screen, screen, wrong, 144, h) == screen.Bottom - h, "Side tray should not create horizontal obstacle");
    Check(TaskbarLane.Top(screen, work, null, 144, h) == work.Bottom - h, "Working area bottom fallback");
    Check(TaskbarLane.Top(screen, work, null, 144, 5000) == null, "Oversized pet should stop");
    laneCases += 6;
}
Console.WriteLine($"{laneCases} taskbar lane assertions passed.");


int baselineCases=0;
foreach (var name in new[]{"idle","left","right","look"})
foreach (var path in Directory.GetFiles(Path.Combine(args[0],name),"*.png"))
{
    using var image = new Bitmap(path);
    int alphaBottom = 0;
    for (int y=image.Height - 1; y>=0 && alphaBottom==0; y--)
    {
        int solid=0;
        for (int x=0; x<image.Width; x++) if (image.GetPixel(x,y).A>=128 && ++solid>=4){alphaBottom=y+1;break;}
    }
    Check(alphaBottom is >= 170 and <= 208,"Original frame foot anchor outside expected range");
    for (int percent = 50;percent <= 200;percent++)
    {
        double h = PetSize.Height(percent);
        Check(Math.Abs(alphaBottom*h/image.Height + TaskbarLane.FootShift(image.Height,alphaBottom,h)-h)<1e-9,
            "Rendered foot should meet native window bottom at every size");
        baselineCases++;
    }
}
foreach(var bounds in devices)
foreach(int width in new[]{72,144,288})
{
    Check(TaskbarLane.DragX(bounds,bounds.Left-200,30,width)==bounds.Left,"No left escape during drag");
    Check(TaskbarLane.DragX(bounds,bounds.Right+200,30,width)==bounds.Right-width,"No right escape during drag");
    Check(TaskbarLane.DragX(bounds,bounds.Left+100,30,width)==bounds.Left+70,"Drag preserves click offset");
}
Console.WriteLine($"{baselineCases} foot-alignment cases and 27 drag assertions passed.");
var primary = new WorkArea(0, 0, 1920, 1080);
var leftHigher = new WorkArea(-1600, -160, 0, 740);
var rightLower = new WorkArea(1920, 300, 3840, 1380);
var stacked = new WorkArea(0, -900, 1920, 0);
Check(TaskbarLane.AreSideNeighbors(primary,leftHigher,-1),"Negative-coordinate side monitor");
Check(TaskbarLane.AreSideNeighbors(primary,rightLower,1),"Offset side monitor");
Check(!TaskbarLane.AreSideNeighbors(primary,leftHigher,1),"Wrong-side rejection");
Check(!TaskbarLane.AreSideNeighbors(primary,stacked,-1) &&
      !TaskbarLane.AreSideNeighbors(primary,stacked,1),"Vertical displays should not auto-transfer");
Check(!TaskbarLane.AreSideNeighbors(primary,rightLower with {Left=1930},1),"Gap rejection");
Check(!TaskbarLane.PointerEntered(leftHigher,-2,300),"Crossing seam hysteresis");
Check(TaskbarLane.PointerEntered(leftHigher,-15,300),"Manual pointer entry to negative monitor");
Check(TaskbarLane.PointerEntered(stacked,800,-100),"Manual vertical monitor entry");
Check(TaskbarLane.TransferEdgeX(primary,144,-1,false)==0,"Exit going left");
Check(TaskbarLane.TransferEdgeX(leftHigher,144,-1,true)==-144,"Enter left screen fully inside");
Check(TaskbarLane.TransferEdgeX(primary,144,1,false)==1776,"Exit going right");
Check(TaskbarLane.TransferEdgeX(rightLower,144,1,true)==1920,"Enter right screen fully inside");
Console.WriteLine("12 multi-monitor geometry assertions passed.");
var levelRight = new WorkArea(1920,0,3840,1080);
Check(TaskbarLane.CanBridge(primary,levelRight,870,870,1),"Same-lane adjacent monitors allow continuous travel");
Check(!TaskbarLane.CanBridge(primary,rightLower,870,1050,1),"Offset lanes must use direct handoff");
Check(!TaskbarLane.CanBridge(primary,stacked,870,-160,-1),"Vertical monitors must use direct handoff");
Check(!TaskbarLane.CanBridge(primary,levelRight with {Left=1921},870,870,1),"A physical gap requires direct handoff");
Check(TaskbarLane.AutoSwitchDue(0,2),"Second monitor must be included in regular automatic route");
Check(!TaskbarLane.AutoSwitchDue(0,1),"One-screen setup should continue normal roaming");
Check(!TaskbarLane.AutoSwitchDue(1,2),"Do not hop on every outing");
Console.WriteLine("7 timed-switch and bridge geometry assertions passed.");
static bool Circle(MouseShake detector, long start, int milliseconds, double radius, int spin=1, double total=414)
{
    for(int i=0;i<=24;i++)
    {
        double angle=i*total*Math.PI/(24*180)*spin;
        if(detector.Observe(start+i*milliseconds/24,radius*Math.Cos(angle),radius*Math.Sin(angle),170)) return true;
    }
    return false;
}
Check(Circle(new MouseShake(),1000,900,55),"Quick clockwise swirl must trigger");
Check(Circle(new MouseShake(),1000,900,55,-1),"Quick counter-clockwise swirl must trigger");
Check(!Circle(new MouseShake(),1000,2600,55),"Slow swirl must not trigger");
Check(!Circle(new MouseShake(),1000,900,55,1,150),"Ordinary partial arc must not trigger");
Check(!Circle(new MouseShake(),1000,900,190),"Gestures outside near-pet area must not trigger");
var cooled=new MouseShake();
Check(Circle(cooled,1000,800,70),"First gesture triggers");
Check(!Circle(cooled,2500,800,70),"Cooldown blocks repeated dizziness");
Check(Circle(cooled,9000,800,70),"Cooldown eventually rearms");
var shake=new MouseShake();
bool fired=false;
for(int i=0;i<32;i++)
{
    double x=-70+35*(i%8 <= 4?i%8:8-i%8);
    fired|=shake.Observe(1000+i*31,x,31,170);
}
Check(fired,"Rapid repeated side-to-side reversals trigger");
var tiny=new MouseShake();
for(int i=0;i<65;i++) Check(!tiny.Observe(1000+i*27, 40+(-1+2*(i%2))*2,35,170),"Subpixel-like jitter must remain neutral");
var swipe=new MouseShake();
for(int i=0;i<23;i++) Check(!swipe.Observe(1000+i*36,-115+i*10,45,170),"Single straight swipe must remain neutral");
Check(Directory.GetFiles(Path.Combine(args[0],"dizzy"),"*.png").Length==6,"Original dazed frames deployed");
Console.WriteLine("98 motion detector and dizzy-art assertions passed.");

int rounds=0;
foreach(int left in new[]{-1920,0,1920})
foreach(int track in new[]{540,1920})
foreach(int width in new[]{75,150,300})
foreach(double startFraction in new[]{0.0,.25,.5,.75,1.0})
foreach(bool kick in new[]{false,true})
{
    int right=left+track;
    double unit=Math.Clamp(width/150.0,.72,1.8);
    double x=left+(track-width)*startFraction;
    int direction=right-(x+width)>=x-left?1:-1;
    double ball=Math.Clamp((direction>0?x+width:x)+direction*44*unit,left+14*unit,right-14*unit);
    var game=new YarnMotion(ball,direction,unit);
    bool played=false;
    if(kick){
        Check(game.Kick(x+width*.5,unit),"Click during chase kicks the ball");
        Check(!game.Kick(x+width*.5,unit),"Kick has minimum click interval");
        Check(Math.Sign(game.Velocity)==direction,"Launch takes ball away from pet");
    }
    for(int i=0;i<1450 && game.State!=YarnMotion.Phase.Finished;i++){
        if(kick && i<220 && i%12==9)game.Kick(x+width*.5,unit);
        x=game.Step(.032,x,width,left,right,unit);
        Check(x>=left-.01 && x<=right-width+.01,"Pet stayed on taskbar");
        Check(game.X>=left+14*unit-.01 && game.X<=right-14*unit+.01,"Ball stayed on lane");
        if(game.State!=YarnMotion.Phase.Play)continue;
        played=true;
        Check(!game.Kick(x+width*.5,unit),"After capture the play animation owns the yarn");
        Check(game.PlayTime<2.35,"Animation is not prematurely cut");
    }
    Check(played && game.State==YarnMotion.Phase.Finished,$"Catch, full play, then finish: {track}, {width}, {startFraction}, {kick}");
    rounds++;
}
Console.WriteLine($"{rounds} yarn chase, kick, catch and finish scenarios passed.");


int pointerCases=0;
foreach(int screenLeft in new[]{-1600,0,1920})
foreach(int size in new[]{76,150,285})
foreach(int side in new[]{-1,1}){
    int height=(int)Math.Round(size*.99),floor=920;
    double u=Math.Clamp(size/150.0,.62,2.25),baseX=screenLeft+570;
    var arena=new YarnFlight.Arena(screenLeft,0,screenLeft+1550,floor,15*u);
    var ball=new YarnFlight(baseX,230,arena);
    Check(ball.State==YarnFlight.Phase.Follow,"New ball follows");
    ball.Follow(baseX+22,180,arena);Check(ball.X==baseX+22 && ball.Y==180 && !ball.CanCatch,"Follow center tracks pointer without capture");
    Check(ball.Press(1000,baseX+22,180) && ball.State==YarnFlight.Phase.Free,"First press drops");
    Check(!ball.Release(1020,baseX+22,180,arena,u),"Release of first click cannot bounce");
    double origin=ball.Y;
    ball.Step(.032,arena,u);Check(ball.Y>origin && ball.DY>0,"Dropped yarn falls under gravity");
    for(int i=0;i<170;i++)ball.Step(.032,arena,u);
    Check(Math.Abs(ball.Y-(floor-arena.Radius))<.75,"Grounded at taskbar");
    double hitX=ball.X,hitY=ball.Y;
    Check(ball.Press(1500,hitX,hitY),"Ball can be selected");
    Check(ball.Release(1560,hitX,hitY,arena,u) && ball.DY<0,"A click bounces instead of dragging");
    ball.Step(.032,arena,u);Check(ball.Y<hitY,"Tap bounce moves up onscreen");
    hitX=ball.X;hitY=ball.Y;
    ball.Press(2000,hitX,hitY);
    for(int i=1;i<=6;i++)ball.Track(2000+i*26,hitX+side*i*11*u,hitY-i*7*u,arena,u);
    Check(ball.State==YarnFlight.Phase.Held && Math.Abs(ball.X-(hitX+side*66*u))<.1,"Dragging tracks two axes and preserves grab offset");
    Check(!ball.Release(2182,hitX+side*77*u,hitY-49*u,arena,u),"Swipe release is not a tap");
    Check(Math.Sign(ball.DX)==side && ball.DY<0 && Math.Abs(ball.DX)>200*u,"Throw inherits both pointer velocity components");
    for(int i=0;i<230;i++){ball.Step(.032,arena,u);Check(ball.X>=arena.Left+arena.Radius-.1&&ball.X<=arena.Right-arena.Radius+.1&&ball.Y<=floor-arena.Radius+.1,"Flight stays on active monitor");}
    double px=baseX-size*.5;
    double goal=baseX+side*size*.28;
    double raised=floor-1.10*height;
    var held=new YarnFlight(goal,raised,arena);
    held.Press(500,goal,raised);held.Step(.06,arena,u);held.Step(.06,arena,u);held.Step(.06,arena,u);held.Step(.06,arena,u);
    held.Press(900,goal,held.Y);held.Track(1100,goal,raised,arena,u);
    Check(held.State==YarnFlight.Phase.Held,"Holding ball enables a real high target");
    var hunter=new YarnHunter();
    bool jumping=false,caught=false;
    for(int ticks=0;ticks<170;ticks++){
        int drift=side==1?-1:1;
        held.Track(1100+ticks*32,goal+drift*Math.Min(14,ticks)*u,raised,arena,u);
        held.Step(.032,arena,u);
        px=hunter.Step(.032,px,size,height,arena,held,true);
        jumping|=hunter.IsJumping;
        if(hunter.Touches(px,size,height,floor,held.X,held.Y,arena.Radius) && held.Catch(hunter.Facing)){caught=true;break;}
    }
    Check(jumping && caught && held.State==YarnFlight.Phase.Caught,"Moving held ball counts as caught only after a reachable jump");
    Check(!held.Release(9100,goal,raised,arena,u) && held.State==YarnFlight.Phase.Caught,"Releasing after catch cannot resurrect ball");
    Check(!held.Play(.8) && !held.Play(.8) && held.Play(.8),"Play sequence completes before removal");
    var unreachable=new YarnFlight(goal,arena.Top+arena.Radius,arena);
    var other=new YarnHunter();
    double p2=baseX-size*.5;bool tried=false;
    for(int k=0;k<100;k++){
        p2=other.Step(.032,p2,size,height,arena,unreachable,true);tried|=other.IsJumping;
        Check(!other.Touches(p2,size,height,floor,unreachable.X,unreachable.Y,arena.Radius),"High target remains uncaught, even on a jump");
    }
    Check(tried,"Pet attempts a jump at targets it can't reach");
    Check(YarnHunter.TouchesSegment(0,0,-80,0,80,0,15,15),"Quick drag crossing both paws still hits");
    Check(!YarnHunter.TouchesSegment(0,0,-80,-35,80,-35,15,15),"Quick drag near miss doesn't hit");
    pointerCases++;
}
Console.WriteLine($"{pointerCases} pointer/flight/jump integration model scenarios passed.");


int verticalCases=0;
foreach(int left in new[]{-1850,0,1920})
foreach(int size in new[]{76,150,280})
foreach(int direction in new[]{-1,1}){
    var a=new YarnFlight.Arena(left,0,left+1780,1050,Math.Clamp(size*.098,9,22));
    var b=new YarnFlight(left+894,a.Floor-size*1.04,a);
    double ground=left+894-size*.5-direction*size*.68;
    var h=new YarnHunter();
    for(int i=0;i<75 && !h.IsJumping;i++)ground=h.Step(.032,ground,size,size,a,b,true);
    Check(h.IsJumping && Math.Abs((ground+size*.5)-b.X)<=size*.125+.0001,"Take off only underneath the ball");
    double start=ground;
    var shown=new System.Collections.Generic.HashSet<int>();
    double maxLift=0;
    for(int i=0;i<24 && h.IsJumping;i++){
        shown.Add(h.Frame);
        maxLift=Math.Max(maxLift,h.Offset(size));
        b.Follow(b.X+direction*9,b.Y,a);
        ground=h.Step(.032,ground,size,size,a,b,true);
        Check(Math.Abs(ground-start)<1e-9,"Moving the ball cannot pull jump left or right");
    }
    Check(!h.IsJumping && h.Offset(size)==0 && shown.Count==6 && maxLift>size*.6,"Six frames, vertical arc, and anchored landing");
    verticalCases++;
}
Console.WriteLine($"{verticalCases} vertical take-off and no-sideways-drift cases passed.");


var nearYarn=new YarnFlight.Arena(0,0,1920,1050,14);
var wobble=new YarnFlight(970,929,nearYarn);
var still=new YarnHunter();
double sx=895;
for(int i=0;i<20;i++){
    wobble.Follow(970+((i%3)-1)*5,929,nearYarn);
    sx=still.Step(.032,sx,150,150,nearYarn,wobble,true);
    Check(sx==895,"Small pointer oscillation doesn't cause a last-second horizontal correction");
}
still.CatchAtCurrentHeight(150);
double lastDescent=still.Offset(150)+150; // a bound, independent of which airborne frame hit.
for(int i=0;i<30;i++){
    double landing=still.AdvanceCaughtLanding(.032);
    Check(landing<=lastDescent,"Catch never ascends or restarts a jump");
    lastDescent=landing;
}
Check(lastDescent==0 && !still.IsJumping,"Catch lands and no new hop starts");
var groundCatch=new YarnHunter();
groundCatch.CatchAtCurrentHeight(150);
Check(groundCatch.AdvanceCaughtLanding(.032)==0 && !groundCatch.IsJumping,"Ground catch has no artificial hop");
foreach(int dir in new[]{-1,1})
foreach(int width in new[]{75,150,285})
foreach(int offset in new[]{0,32}){
    var source=new WorkArea(0,0,1920,1080);
    var dest=dir>0?new WorkArea(1920,offset,3840,1080+offset):new WorkArea(-1920,offset,0,1080+offset);
    var path=YarnLaneCrossing.Between(source,dest,source,dest,930,930+offset,width,155);
    Check(path.HasValue,"Aligned adjacent taskbars allow a continuous crossing");
    var segment=path!.Value;
    double x=segment.FromX;int top=segment.FromTop;int ticks=0;
    bool done=false;
    while(!done && ticks++<200){
        var next=segment.Advance(x,.032,width);
        Check(Math.Abs(next.X-x)<=12 && Math.Abs(next.Top-top)<=9 && Math.Sign(next.X-x)==dir,"Screen seam is walked, never teleported");
        x=next.X;top=next.Top;done=next.Arrived;
    }
    Check(done && ticks>=5 && Math.Abs(x-segment.ToX)<.001 && top==segment.ToTop,"Finishes entirely inside destination");
    var topOnly=dest with {Top=-1080,Bottom=0};
    Check(!YarnLaneCrossing.Between(source,topOnly,source,topOnly,930,-120,width,155).HasValue,"No flash across disconnected or stacked taskbars");
}
Console.WriteLine("Catch landing, pointer jitter, and continuous screen crossing passed.");


int rolls=0;
foreach(int offset in new[]{-1920,0,1920})
foreach(int dir in new[]{-1,1})
foreach(double u in new[]{.62,1.0,1.9}){
    double floor=1050,radius=16*u,start=offset+960;
    var ar=new YarnFlight.Arena(offset,0,offset+1920,floor,radius);
    var b=new YarnFlight(start,floor-radius,ar);
    b.Press(1000,start,floor-radius);
    b.Press(1200,start,floor-radius);
    Check(b.Release(1250,start,floor-radius,ar,u,dir) && b.DY<0 && b.DX*dir>0,"Tap has a bounce and gentle roll in requested direction");
    double accumulated=0, last=b.X, previousAngle=b.Angle, lastGroundSpeed=Double.PositiveInfinity;
    int groundFrames=0;
    for(int i=0;i<150;i++){
        b.Step(.016,ar,u);
        double delta=b.Angle-previousAngle;
        while(delta>180)delta-=360;
        while(delta< -180)delta+=360;
        accumulated+=delta;
        if(b.Y>=floor-radius-.4 && Math.Abs(b.DY)<1 && Math.Abs(b.X-last)>.01){
            groundFrames++;
            Check(Math.Abs(b.DX)<=lastGroundSpeed+1e-8,"Ground rolling slows under friction");
            Check(Math.Sign(delta)==dir,"Ground rolling artwork spins in direction of travel");
            lastGroundSpeed=Math.Abs(b.DX);
        }
        previousAngle=b.Angle;last=b.X;
    }
    Check(groundFrames>=10 && (b.X-start)*dir>30*u && b.DX==0 && b.DY==0,"Rolls on the taskbar before a complete stop");
    Check(Math.Abs(accumulated-(b.X-start)/radius*180/Math.PI)<1e-6,"Angular rotation follows actual travel with no drift");
    rolls++;
}
Console.WriteLine($"{rolls} rolling, spin, friction, and stop scenarios passed.");


int lastDizzyFrame=-1, switches=0, lyingMs=0;
for(int tick=0;tick<DizzyPlayback.Duration;tick++){
    int pose=DizzyPlayback.FrameAt(tick);
    Check(pose>=lastDizzyFrame,"Dizzy reaction never loops or skips back");
    if(pose!=lastDizzyFrame){switches++;lastDizzyFrame=pose;}
    if(pose==DizzyPlayback.LyingFrame)lyingMs++;
}
Check(switches==6 && lyingMs==1100 && DizzyPlayback.FrameAt(DizzyPlayback.Duration)==-1,
   "Dizzy plays each frame once, keeps the lie, then returns to idle");
Console.WriteLine("Single-pass dizzy timing and 1100 ms prone hold passed.");


var clicks=new PetClickGate();
Check(!clicks.Press(2000,100,100,500,8,8),"First click never opens chat");
Check(clicks.Release(100,101,4,4) && !clicks.Pop(2500),"Single click waits through the double-click window");
Check(clicks.Pop(2501) && !clicks.Pop(2534),"Single click pats exactly once");
clicks.Press(3000,120,120,500,8,8);clicks.Release(120,120,4,4);
Check(clicks.Press(3370,123,118,500,8,8) && !clicks.Pop(3600),"Double click opens chat and cancels pending pat");
clicks.Press(4100,230,225,500,8,8);
Check(!clicks.DragStarted(232,226,4,4),"Tiny movement isn't a drag");
Check(clicks.DragStarted(247,225,4,4) && !clicks.Release(247,225,4,4) && !clicks.Pop(4750),"Drag release never pats");
clicks.Press(5100,100,100,400,8,8);clicks.LostPress();
Check(!clicks.Release(100,100,4,4) && !clicks.Pop(6000),"Capture loss doesn't create a click");
clicks.Press(6300,100,100,400,8,8);clicks.Release(100,100,4,4);clicks.LostPress();
Check(clicks.Pop(6710),"Intentional capture release doesn't erase a click");
Console.WriteLine("Single/double-click, drag, and capture tests passed.");


Check(CarryPlayback.WhileHeld(0)==0 && CarryPlayback.WhileHeld(105)==1,"Dragging starts with the two lift frames");
int[] expectedSway={2,3,4,3,2,3,4,3};
for(int i=0;i<expectedSway.Length;i++)
  Check(CarryPlayback.WhileHeld(220+159*i)==expectedSway[i],"Held pet sways without returning to lift or walk");
Check(CarryPlayback.WhileReleased(0,4)==4 && CarryPlayback.WhileReleased(68,4)==5 &&
      CarryPlayback.WhileReleased(CarryPlayback.ReleaseMs,4)==-1,"Release moves from suspended to landing to idle");
foreach(int percent in new[]{50,75,100,125,150,200}){
    double h=PetSize.Height(percent);
    Check(CarryPlayback.Lift(2,h)>CarryPlayback.Lift(0,h) &&
          CarryPlayback.Lift(5,h)<CarryPlayback.Lift(2,h) && CarryPlayback.Lift(-1,h)==0,"Lift respects pet size; idle is on the rail");
}
Console.WriteLine("Six-pose pickup, carried sway and landing timing passed.");


Check(ReplyTiming.ReceiptDelay(0)==750 && ReplyTiming.ReceiptDelay(11999)==750 &&
      ReplyTiming.ReceiptDelay(18000)==1450 && ReplyTiming.ReceiptDelay(70000)==2500,
      "Fast active receipt polling slows down for long waits");
Check(ReplyTiming.ActivePollMs<ReplyTiming.IdlePollMs && ReplyTiming.IdlePollMs<4000,
      "Bubble fetching adapts to chat activity without permanently requesting at active speed");
Check(ReplyTiming.SyncRetry(1)<ReplyTiming.SyncRetry(2) &&
      ReplyTiming.SyncRetry(2)<ReplyTiming.SyncRetry(3) && ReplyTiming.SyncRetry(10)==15000,
      "Transient sync retries recover promptly with a capped backoff");
Console.WriteLine("Adaptive polling and retry timing passed.");


for(int i=0;i<3;i++){
  Check(ThinkingPlayback.Dot(85+142*i,i)>0 &&
        ThinkingPlayback.Dot(208+142*i,i)==1 && ThinkingPlayback.Dot(920+142*i,i)==0,
        "Each thought dot fades in then out");
}
Check(ThinkingPlayback.Dot(171,0)>ThinkingPlayback.Dot(171,1) &&
      ThinkingPlayback.Dot(171,1)>ThinkingPlayback.Dot(171,2),"Thought dots appear left to right");
Check(ThinkingPlayback.Frame(0)==0 && ThinkingPlayback.Frame(280)==1 &&
      ThinkingPlayback.Frame(750)==2 && ThinkingPlayback.Frame(2100)>=2,"Thinking uses separate intro and pose loop, no return to idle");
Check(ThinkingPlayback.TipX(122,327)==122 && ThinkingPlayback.TipX(-70,327)==24 &&
      ThinkingPlayback.TipX(380,327)==303,"Reply tail aims at the pet and stays inside the card");
Console.WriteLine("Thinking dots, frame order and speech-tail alignment passed.");


var submit=new ChatSubmitGate();
var thoughts=new PendingThoughts();
int sendA=submit.TryStart(),waitA=thoughts.Start();
Check(sendA!=0 && submit.IsBusy && submit.TryStart()==0,"Second send is held only while first confirmation is unknown");
Check(submit.Release(sendA) && !submit.IsBusy && thoughts.Any,"Composer unlocks on acceptance even while thinking");
int sendB=submit.TryStart(),waitB=thoughts.Start();
Check(sendB!=0 && waitA!=waitB && !submit.Release(sendA) && submit.IsBusy,"Finishing an old request cannot release a new submission");
Check(submit.Release(sendB),"New submission releases on its own receipt");
Check(!thoughts.FinishAndWasLast(waitB) && thoughts.Any,"Out-of-order reply leaves the thought bubble for previous wait");
Check(!thoughts.FinishAndWasLast(waitB) && thoughts.Any,"Repeated completion doesn't change the remaining request");
Check(thoughts.FinishAndWasLast(waitA) && !thoughts.Any,"Only last pending reply stops the thought bubble");
Console.WriteLine("Parallel background waits, out-of-order completion, and composer unlock passed.");


byte[] safePng=new byte[64];
new byte[]{137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82,0,0,2,0,0,0,2,0}.CopyTo(safePng,0);
Check(ReplyImageEnvelope.ValidPng(safePng),"Valid bounded PNG header is accepted");
Check(!ReplyImageEnvelope.ValidPng(new byte[64]),"Non-image payload rejected");
safePng[16]=1;
Check(!ReplyImageEnvelope.ValidPng(safePng),"Oversized decode dimensions rejected before decoder");
var waitSet=new PendingThoughts();
int failed=waitSet.Start(),stillWaiting=waitSet.Start();
Check(!waitSet.FinishAndWasLast(failed) && waitSet.Any,"Failed request cannot close shared thought bubble for another request");
Check(waitSet.FinishAndWasLast(stillWaiting) && !waitSet.Any,"Last timeout or verified reply ends waiting");
Check(!waitSet.FinishAndWasLast(stillWaiting),"Duplicate cleanup is harmless");
Console.WriteLine("Bounded image intake and last-request thought closure passed.");


var wall=new DateTimeOffset(2026,12,14,15,30,0,TimeSpan.FromHours(8));
Check(ChatterPolicy.PeriodSeconds==60 && ChatterPolicy.ChanceDefault==10,"One minute, default ten percent");
foreach(int p in new[]{0,1,10,50,99,100}){
    int hits=0; for(int d=0;d<100;d++)if(ChatterPolicy.Draw(wall,"unity",p,d)!=null)hits++;
    Check(hits==p,"Exact probability boundaries");
}
Check(ChatterPolicy.Draw(wall,"coding",100,99)=="@doulong/proactive/v1:coding","Unchanged token");
Check(ChatterPolicy.Draw(wall,null,100,0)==null && ChatterPolicy.Draw(wall.AddHours(8),"window",100,0)==null,"Ineligible scene and quiet hours");
Console.WriteLine("Minute interval and exact odds passed.");


Check(LensGeometry.Map(.25,.75,1920,25,1600,900,out var lensPoint)&&lensPoint.X==2320&&Math.Abs(lensPoint.Y-699)<=1,"Lens aligns with secondary screen client coordinates");
Check(!LensGeometry.Map(1.1,.5,0,0,880,620,out _)&&!LensGeometry.Map(.3,double.NaN,0,0,880,620,out _),"Reject invalid data and out-of-window points");
Check(LensGeometry.Fade(250)==1&&LensGeometry.Fade(6000)<.3&&LensGeometry.Fade(6200)==0,"Transparent magnifier expires");
Check(LensGeometry.ChooseGlance(true,true,1)&&!LensGeometry.ChooseGlance(true,true,0)&&
      !LensGeometry.ChooseGlance(true,false,1)&&!LensGeometry.ChooseGlance(false,true,1),"Even random split only between authorized choices; otherwise just chat");
Console.WriteLine("Interest lens targeting, expiration and chatter selection passed.");

foreach(var app in new[]{"notepad","chrome","msedge","winword","mspaint","explorer","Slack","code","unlistedlocalapp"})
    Check(ChatterPolicy.Scene(app,true)=="window","Opted-in foreground apps use one generic event label");
foreach(var app in new[]{"logonui","CredentialUIBroker","consent","LockApp","KeePass","Doulong","1Password"})
    Check(ChatterPolicy.Scene(app,true) is null,"OS protection, secure utility and pet never enter capture");
Check(ChatterPolicy.Scene("chrome",false) is null && ChatterPolicy.Scene("Unity",false)=="unity" &&
      ChatterPolicy.Scene("Blender",true)=="art","Opt-out immediately restores narrow mode");
Check(!ChatterPolicy.CanGlance("window",false,true)&&!ChatterPolicy.CanGlance("window",true,false)&&
       ChatterPolicy.CanGlance("window",true,true)&&!ChatterPolicy.CanGlance("coding",true,true),"Wider image route requires both opt-ins");
Console.WriteLine("Broader foreground consent and protected-surface checks passed.");
Check(ChatterPolicy.Draw(new DateTimeOffset(2026,12,14,13,0,0,TimeSpan.FromHours(8)),"screen",100,99)=="@doulong/proactive/v1:screen","Authorized screen classification uses existing minute draw");
Check(LensGeometry.Map(.5,.5,-3840,0,3840,2160,out var monitorPoint)&&monitorPoint.X==-1920&&monitorPoint.Y==1080,"Negative monitor coordinates map into source monitor");
Check(LensGeometry.Map(.5,.5,4000,-500,5120,3200,out var wideMonitorPoint)&&wideMonitorPoint.X==6560&&wideMonitorPoint.Y==1100,"Large monitor maps without using window coordinates");
Console.WriteLine("Synthetic monitor token and positions passed (no capture).");
