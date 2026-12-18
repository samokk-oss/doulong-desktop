using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Doulong;

internal sealed partial class DesktopMemoPanel
{
    public static int Verify(string folder)
    {
        Directory.CreateDirectory(folder);
        var path = System.IO.Path.Combine(folder,"synthetic-memos.json");
        DateOnly today = new(2026,12,18);
        var a = new Note(Guid.NewGuid(),"给薄荷浇水","窗边那一盆",DateTimeOffset.UtcNow);
        var b = new Note(Guid.NewGuid(),"整理旅行相册","留两张最喜欢的照片",DateTimeOffset.UtcNow.AddMinutes(-1));
        var c = new Note(Guid.NewGuid(),"看看鱼塘","",DateTimeOffset.UtcNow.AddMinutes(-2));
        File.WriteAllText(path,JsonSerializer.Serialize(new[]{a,b,c}));
        void Check(bool ok,string what) { if (!ok) throw new InvalidOperationException(what); }
        var p=new DesktopMemoPanel(path,_=>{},()=>today){preview=true};
        p.Refresh();
        Check(p.rows.Children.Count==3,"existing memos show on start");
        CheckBox Box(Guid id) => p.rows.Children.OfType<Border>().Select(x=>x.Child).OfType<CheckBox>().Single(x=>Equals(x.Tag,id));
        void Click(Guid id) { var cb=Box(id);cb.IsChecked=!(cb.IsChecked==true);cb.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }
        Click(a.Id); Click(b.Id); Click(b.Id);
        Check(p.rows.Children.Count==3&&Box(a.Id).IsChecked==true&&Box(b.Id).IsChecked==false,"same day and undo");
        var again=new DesktopMemoPanel(path,_=>{},()=>today){preview=true};
        again.Refresh();
        Check(again.rows.Children.Count==3&&again.state.Done.Count==1,"restart same day");
        var visual=(FrameworkElement)p.window.Content;
        visual.Measure(new Size(306,double.PositiveInfinity));
        visual.Arrange(new Rect(0,0,306,visual.DesiredSize.Height));
        visual.UpdateLayout();
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(612,(int)Math.Ceiling(visual.ActualHeight*2),192,192,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var image=File.Create(System.IO.Path.Combine(folder,"memo-panel-preview.png")))png.Save(image);
        today=today.AddDays(1);
        p.Refresh();
        Check(p.rows.Children.Count==2&&Box(b.Id).IsChecked==false,"local date rollover hides only completed");
        var next=new DesktopMemoPanel(path,_=>{},()=>today){preview=true};
        next.Refresh();
        Check(next.rows.Children.Count==2,"restart next day");
        Check(JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(path))!.Count==3,"source notes unchanged");
        File.WriteAllText(path,JsonSerializer.Serialize(new[]{c}));
        p.Refresh(force:true);
        Check(p.rows.Children.Count==1,"editor deletion refresh");
        File.WriteAllText(path,"[]");
        p.Refresh(force:true);
        Check(p.rows.Children.Count==0,"no desktop rows for empty list");
        p.window.Close(); again.window.Close(); next.window.Close();
        return 0;
    }
}
