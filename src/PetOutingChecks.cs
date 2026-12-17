using System;
using System.IO;
using System.Collections.Generic;

namespace Doulong;

internal sealed partial class PetWindow
{
    private static int CheckInstantPondAndFarm()
    {
        var wall=DateTimeOffset.UtcNow;
        var path=Path.Combine(Path.GetTempPath(),"doulong-outing-test-"+Guid.NewGuid().ToString("N")+".json");
        try{
            var farm=new DoulongFarmCore(path);var pond=new DoulongPondCore(farm);
            if(!pond.Apply("cast",0,"goldfish",wall,out _)||pond.Coins!=13||pond.ActiveLine is not PondCast line)return 211;
            if(pond.Apply("cast",0,"goldfish",wall,out _)||pond.Apply("reel",0,line.Fish,wall,out _))return 212;
            var drop=PondFloatMotion(line,wall.AddMilliseconds(100));
            var swim=PondFloatMotion(line,wall.AddMilliseconds(600));
            var hit=PondFloatMotion(line,wall.AddMilliseconds(945));
            var settle=PondFloatMotion(line,wall.AddMilliseconds(1650));
            if(!(drop.Visible&&drop.Offset<0&&drop.Shadow==0&&swim.Shadow>.3&&swim.Swim<1&&
                 hit.Offset>7&&hit.Splash>.3&&hit.Swim==1&&settle.Shadow==0&&settle.Splash==0))return 213;
            if(!pond.Apply("reel",0,line.Fish,wall.AddMilliseconds(1580),out _)||pond.FishCount(line.Fish)!=1||pond.Coins!=13||
                pond.Apply("reel",0,line.Fish,wall.AddMilliseconds(1900),out _))return 214;
            if(!pond.Apply("cast",0,"goldfish",wall,out _,3900)||pond.ActiveLine is not PondCast delayed||
                PondFloatMotion(delayed,wall.AddMilliseconds(2000)).Visible||pond.Apply("reel",0,delayed.Fish,wall.AddMilliseconds(5300),out _)||
                !pond.Apply("reel",0,delayed.Fish,wall.AddMilliseconds(5480),out _)||pond.FishCount("goldfish")!=2||pond.Coins!=11)return 215;
            if(!pond.Apply("cast",0,"goldfish",wall,out _)||pond.ActiveLine is not PondCast miss||
                !pond.MissReel(0,miss,wall.AddSeconds(2),out _)||pond.FishCount("goldfish")!=2||pond.Coins!=9)return 216;
            // Clear a mature field, replant it and cover every other workable plot.
            if(!farm.Work(0,"carrot",wall.AddMinutes(-3),out _))return 217;
            var done=new HashSet<(string,int)>();
            while(NextFarmTask(farm,wall,done) is FarmAction task){
                if(done.Count>=15||!done.Add((task.Operation,task.Plot))||
                    !farm.Apply(task.Operation,task.Plot,task.Crop,wall,out _))return 218;
            }
            return done.Count==11&&Array.TrueForAll(farm.State.Plots,p=>p is {Watered:true})?0:219;
        }
        finally{if(File.Exists(path))File.Delete(path);}
    }
}
