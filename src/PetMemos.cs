using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Doulong;
internal sealed partial class PetWindow {
    private Func<bool>? _memoCanClose;
    private bool MemoCanClose()=>_memoCanClose?.Invoke()??true;
    private sealed record MemoEntry(Guid Id,string Title,string Body,DateTimeOffset Updated);
    private static string MemoFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","memos.v1.json");
    private static void PersistMemoList(List<MemoEntry> entries){
        string file=MemoFile;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                JsonSerializer.Serialize(stream,entries);
                stream.Flush(true);
            }
            File.Move(tmp,file,true);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    private FrameworkElement BuildMemoPage(){
        _memoCanClose=null;
        List<MemoEntry> entries;
        try{
            var file=new FileInfo(MemoFile);
            if(file.Exists&&(file.Length>32_000_000||(file.Attributes&FileAttributes.ReparsePoint)!=0))throw new IOException();
            entries=file.Exists?JsonSerializer.Deserialize<List<MemoEntry>>(File.ReadAllText(file.FullName))??throw new JsonException():new();
            if(entries.Any(e=>e is null||e.Title is null||e.Body is null))throw new JsonException();
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){
            return new TextBlock{Text="备忘录暂时打不开，原有笔记没有改动。",Margin=new Thickness(20),TextWrapping=TextWrapping.Wrap};
        }
        var dark=Tone(91,62,120);var dim=Tone(103,78,137);var line=BookRule;
        var white=Brushes.White;
        var cols=new Grid{Margin=new Thickness(8),UseLayoutRounding=true};
        cols.ColumnDefinitions.Add(new(){Width=new GridLength(195)});
        cols.ColumnDefinitions.Add(new(){Width=new GridLength(12)});
        cols.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
        
        Border Card(UIElement body)=>new(){Background=white,BorderBrush=line,BorderThickness=new Thickness(1.5),CornerRadius=new CornerRadius(16),Padding=new Thickness(10),Child=body};
        Button Btn(string text,bool strong=false)=>BookButton(text,strong);
        TextBox Box(int max)=>new(){Template=CandyTemplate("Field"),FontSize=14,Foreground=dark,Background=white,BorderBrush=line,Padding=new Thickness(7),MaxLength=max};
        var rail=new DockPanel();var search=Box(120);
        var add=Btn("＋ 新建笔记",true);var searchLabel=new TextBlock{Text="搜索笔记",Foreground=dim,Margin=new Thickness(0,6,0,3)};
        foreach(var h in new UIElement[]{add,searchLabel,search}){DockPanel.SetDock(h,Dock.Top);rail.Children.Add(h);}
        var list=new ListBox{BorderThickness=new Thickness(0),Background=white,Foreground=dark,Margin=new Thickness(0,6,0,0)};
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
        rail.Children.Add(list);cols.Children.Add(Card(rail));
        var right=new DockPanel();var tools=new WrapPanel{Margin=new Thickness(0,10,0,0)};var save=Btn("保存笔记",true);var del=Btn("删除");
        var status=new TextBlock{Foreground=dim,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,2)};
        tools.Children.Add(save);tools.Children.Add(del);
        DockPanel.SetDock(status,Dock.Bottom);right.Children.Add(status);
        DockPanel.SetDock(tools,Dock.Bottom);right.Children.Add(tools);
        var title=Box(100);title.FontSize=16;title.FontWeight=FontWeights.SemiBold;
        var label=new TextBlock{Text="标题",Foreground=dim,Margin=new Thickness(0,0,0,4)};
        var bodyLabel=new TextBlock{Text="正文",Foreground=dim,Margin=new Thickness(0,9,0,4)};
        foreach(var h in new UIElement[]{label,title,bodyLabel}){DockPanel.SetDock(h,Dock.Top);right.Children.Add(h);}
        var body=Box(12000);body.AcceptsReturn=true;body.TextWrapping=TextWrapping.Wrap;body.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        right.Children.Add(body);var rightCard=Card(right);Grid.SetColumn(rightCard,2);cols.Children.Add(rightCard);
        Guid? current=null;string oldTitle="",oldBody="";bool syncing=false;
        bool Dirty()=>title.Text!=oldTitle||body.Text!=oldBody;
        bool LoseDraft()=>!Dirty()||MessageBox.Show("这条笔记还没保存。要放弃更改吗？","未保存的笔记",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;
        void Edit(MemoEntry? item){
            current=item?.Id;oldTitle=item?.Title??"";oldBody=item?.Body??"";title.Text=oldTitle;body.Text=oldBody;
            del.IsEnabled=current.HasValue;status.Text=item is null?"":$"上次保存：{item.Updated.ToLocalTime():MM-dd HH:mm}";
        }
        void Refresh(){
            syncing=true;
            try{
                list.Items.Clear();string term=search.Text.Trim();
                foreach(var item in entries.Where(e=>term.Length==0||e.Title.Contains(term,StringComparison.OrdinalIgnoreCase)||e.Body.Contains(term,StringComparison.OrdinalIgnoreCase)).OrderByDescending(e=>e.Updated)){
                    var row=new ListBoxItem{Tag=item.Id,Padding=new Thickness(7,6,7,6),ToolTip=item.Title,Content=new TextBlock{Text=item.Title,TextTrimming=TextTrimming.CharacterEllipsis}};
                    list.Items.Add(row);if(item.Id==current)row.IsSelected=true;
                }
                if(list.Items.Count==0)list.Items.Add(new ListBoxItem{Content=term.Length==0?"还没有笔记":"没有符合的笔记",IsEnabled=false});
            }finally{syncing=false;}
        }
        bool Commit(List<MemoEntry> next){
            try{PersistMemoList(next);entries=next;return true;}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){status.Text="写入失败，原有笔记没改动；可稍后重试。";return false;}
        }
        void Save(){
            string name=title.Text.Trim(),content=body.Text;
            if(name.Length==0&&string.IsNullOrWhiteSpace(content)){status.Text="先写点内容再保存。";return;}
            if(name.Length==0){name=content.Trim().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)[0];if(name.Length>32)name=name[..32];}
            if(!current.HasValue&&entries.Count>=250){status.Text="最多能存 250 条笔记，请先删掉不需要的笔记。";return;}
            var item=new MemoEntry(current??Guid.NewGuid(),name,content,DateTimeOffset.Now);
            var next=entries.Where(n=>n.Id!=item.Id).Append(item).ToList();
            if(Commit(next)){Edit(item);status.Text="已保存在这台电脑上。";Refresh();}
        }
        search.TextChanged+=(_,_)=>Refresh();
        list.SelectionChanged+=(_,_)=>{
            if(syncing||list.SelectedItem is not ListBoxItem row||row.Tag is not Guid id||id==current)return;
            if(!LoseDraft()){Refresh();return;}Edit(entries.FirstOrDefault(n=>n.Id==id));
        };
        add.Click+=(_,_)=>{if(!LoseDraft())return;Edit(null);Refresh();title.Focus();};
        save.Click+=(_,_)=>Save();
        del.Click+=(_,_)=>{
            if(current is not Guid id||MessageBox.Show("确定删除这条笔记？","删除备忘录",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            if(Commit(entries.Where(n=>n.Id!=id).ToList())){Edit(null);Refresh();status.Text="已经删除。";}
        };
        cols.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.S&&(Keyboard.Modifiers&ModifierKeys.Control)!=0){e.Handled=true;Save();}};
        _memoCanClose=LoseDraft;
        Edit(entries.OrderByDescending(n=>n.Updated).FirstOrDefault());Refresh();return cols;
    }
}
