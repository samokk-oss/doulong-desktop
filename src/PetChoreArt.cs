using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;
internal sealed partial class PetWindow {
    private static readonly Lazy<BitmapSource[]?> FarmChoreFrames=new(()=>LoadPetWorkAtlas("Doulong-Farm-Chores-Atlas.png"));
    private static readonly Lazy<BitmapSource[]?> PondChoreFrames=new(()=>LoadPetWorkAtlas("Doulong-Pond-Chores-Atlas.png"));
    private static BitmapSource[]? LoadPetWorkAtlas(string name)
    {
        try{
            string path=Path.Combine(AppContext.BaseDirectory,"Art","interactions",name);
            using var f=File.OpenRead(path);
            var sheet=BitmapDecoder.Create(f,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
            int w=sheet.PixelWidth/4,h=sheet.PixelHeight/3;
            if(w is <85 or >1300||h is <85 or >1300)return null;
            var cells=new BitmapSource[12];
            int left=w,top=h,right=0,bottom=0;
            for(int i=0;i<cells.Length;i++){
                var region=new Int32Rect(i%4*sheet.PixelWidth/4,i/4*sheet.PixelHeight/3,w,h);
                var cell=new CroppedBitmap(sheet,region);cells[i]=cell;
                var rgba=new FormatConvertedBitmap(cell,PixelFormats.Bgra32,null,0);
                var samples=new byte[w*h*4];rgba.CopyPixels(samples,w*4,0);
                int x0=w,y0=h,x1=0,y1=0,count=0;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    if(samples[(y*w+x)*4+3]<175)continue;
                    x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);count++;
                }
                if(count<w*h/25||y1-y0<h/4)return null;
                left=Math.Min(left,x0);top=Math.Min(top,y0);right=Math.Max(right,x1);bottom=Math.Max(bottom,y1);
            }
            left=Math.Max(0,left-8);top=Math.Max(0,top-7);right=Math.Min(w-1,right+8);bottom=Math.Min(h-1,bottom+7);
            for(int i=0;i<cells.Length;i++){
                var view=new CroppedBitmap(cells[i],new Int32Rect(left,top,right-left+1,bottom-top+1));view.Freeze();cells[i]=view;
            }
            return cells;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or ArgumentException){return null;}
    }
    private static int ChoreFrame(long elapsed,long a,long b,long c)
        =>elapsed<a?0:elapsed<b?1:elapsed<c?2:3;
    private static BitmapSource? FarmChorePose(string operation,long age){
        var art=FarmChoreFrames.Value;if(art is null||age is <0 or >=7000)return null;
        int slot=operation switch{
            "plant"=>ChoreFrame(age,470,1450,2880),
            "water"=>4+ChoreFrame(age,560,1400,4350),
            "harvest"=>8+ChoreFrame(age,500,1500,3400),
            _=>-1};
        return slot<0?null:art[slot];
    }
    private static BitmapSource? PondChorePose(string operation,long age)
    {
        var art=PondChoreFrames.Value;if(art is null||age<0)return null;
        int slot=operation switch{
            "cast" when age<2600=>ChoreFrame(age,440,980,1660),
            "cast"=>4+ChoreFrame(age-2600,320,840,1600),
            "reel"=>8+ChoreFrame(age,700,1420,2900),
            _=>-1};
        return slot<0?null:art[slot];
    }
    internal static int CheckChores(){
        var f=FarmChoreFrames.Value;var p=PondChoreFrames.Value;
        if(f is not {Length:12}||p is not {Length:12})return 81;
        if(FarmChorePose("plant",0)!=f[0]||FarmChorePose("plant",1600)!=f[2]||
           FarmChorePose("water",2000)!=f[6]||FarmChorePose("harvest",3800)!=f[11]||
           FarmChorePose("plant",7100)!=null)return 82;
        if(PondChorePose("cast",2000)!=p[3]||PondChorePose("cast",3350)!=p[5]||PondChorePose("reel",2000)!=p[10])return 83;
        return 0;
    }
}
