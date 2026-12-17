using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Doulong;

internal sealed record BookReminder(Guid Id,string Text,DateTimeOffset Due,bool Shared,bool Shown=false);
internal enum BookSnoozeResult { Saved, Missing, Failed }
internal sealed class BookReminders
{
    internal const int Limit=150;
    private readonly string _path;
    internal List<BookReminder> Rows {get;private set;}=new();
    internal bool Ready {get;private set;}=true;
    internal BookReminders(string path){
        _path=path;
        try{
            var f=new FileInfo(path);
            if(!f.Exists)return;
            if(f.Length>200000||(f.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
            var rows=JsonSerializer.Deserialize<List<BookReminder>>(File.ReadAllText(path));
            if(rows is null||rows.Count>Limit||rows.Any(x=>x is null||x.Id==Guid.Empty||string.IsNullOrWhiteSpace(x.Text)||x.Text.Length>180)||
                rows.Select(x=>x.Id).Distinct().Count()!=rows.Count)throw new IOException();
            Rows=rows;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){Ready=false;}
    }
    internal bool Save(List<BookReminder> rows){
        if(!Ready||rows.Count>Limit)return false;
        string? tmp=null;
        try{
            var dir=Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            if(File.Exists(_path)&&(File.GetAttributes(_path)&FileAttributes.ReparsePoint)!=0)return false;
            tmp=Path.Combine(dir.FullName,Guid.NewGuid().ToString("N")+".rem.tmp");
            using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                JsonSerializer.Serialize(file,rows);file.Flush(true);
            }
            File.Move(tmp,_path,true);Rows=rows;return true;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){return false;}
        finally{if(tmp is not null){try{File.Delete(tmp);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}}}
    }
    internal BookReminder[] Due(DateTimeOffset now)=>Rows.Where(r=>!r.Shown&&r.Due<=now).OrderBy(r=>r.Due).ToArray();
    internal BookSnoozeResult SnoozeShown(Guid id,DateTimeOffset now){
        if(!Ready)return BookSnoozeResult.Failed;
        var matched=Rows.Find(r=>r.Id==id&&r.Shown);
        if(matched is null)return BookSnoozeResult.Missing;
        var fresh=Guid.NewGuid();
        var next=Rows.Select(r=>r.Id==id?r with {Id=fresh,Due=now.AddMinutes(10),Shown=false}:r).ToList();
        return Save(next)?BookSnoozeResult.Saved:BookSnoozeResult.Failed;
    }
    internal static bool TryTime(DateTime date,string time,TimeZoneInfo zone,out DateTimeOffset due){
        due=default;
        if(!TimeSpan.TryParseExact(time.Trim(),new[]{@"h\:mm",@"hh\:mm"},CultureInfo.InvariantCulture,out var clock)||
            clock<TimeSpan.Zero||clock>=TimeSpan.FromDays(1))return false;
        var t=DateTime.SpecifyKind(date.Date+clock,DateTimeKind.Unspecified);
        if(zone.IsInvalidTime(t)||zone.IsAmbiguousTime(t))return false;
        due=new DateTimeOffset(t,zone.GetUtcOffset(t));return true;
    }
}

internal sealed partial class PetWindow
{
    internal bool TestNotebookDelivery {get;init;}
    private Window? _notebook;
    private Action? _refreshReminderSheet;
    private BookReminders? _bookReminders;
    private readonly DispatcherTimer _reminderPulse=new(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(2)};
    private readonly CancellationTokenSource _bookLife=new();
    private static string BookFolder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity");
    private static string ReminderOutbox=>Path.Combine(ChatterPath,"ReminderOutbox");
    private static readonly Brush BookCover=Tone(91,62,120),BookBookmark=Tone(228,210,250),BookRule=Tone(221,202,241),BookSepia=Tone(111,87,136);
    private static readonly CultureInfo BookCulture=CultureInfo.GetCultureInfo("zh-CN");

    private void ConfigureNotebook(){
        _bookReminders=new BookReminders(Path.Combine(BookFolder,"reminders.v1.json"));
        var item=new MenuItem{Header="豆龙手帐"};
        var reminder=new MenuItem{Header="提醒事项…"};
        var memo=new MenuItem{Header="备忘录…"};
        reminder.Click+=(_,_)=>OpenNotebook(false);
        memo.Click+=(_,_)=>OpenNotebook(true);
        item.Items.Add(reminder);item.Items.Add(memo);_menu.Items.Add(item);
        _reminderPulse.Tick+=(_,_)=>FireBookReminders();
        ContentRendered+=(_,_)=>{
            _reminderPulse.Start();FireBookReminders();ClearOldReminderHandoffs();
            if(TestNotebookDelivery){
                var test=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(3)};
                test.Tick+=(_,_)=>{
                    test.Stop();
                    var fixture=new BookReminder(Guid.NewGuid(),"这是一条手帐试提醒，确认桌宠气泡和聊天能同时收到。",DateTimeOffset.UtcNow,true,true);
                    AppendPersistentBubble("到点啦！\n"+fixture.Text);_ = SendBookReminder(fixture);
                };
                test.Start();
            }
        };
        Closed+=(_,_)=>{_reminderPulse.Stop();_bookLife.Cancel();};
    }

    private void FireBookReminders(){
        if(_bookReminders is not {Ready:true} book)return;
        var due=book.Due(DateTimeOffset.Now);
        if(due.Length==0)return;
        var ids=due.Select(x=>x.Id).ToHashSet();
        if(!book.Save(book.Rows.Select(r=>ids.Contains(r.Id)?r with {Shown=true}:r).ToList()))return;
        foreach(var r in due){
            bool failureShown=false;
            AppendPersistentBubble("到点啦！\n"+r.Text,actionLabel:"10 分钟后再叫我",action:()=>{
                switch(book.SnoozeShown(r.Id,DateTimeOffset.Now)){
                    case BookSnoozeResult.Saved:
                        _refreshReminderSheet?.Invoke();return true;
                    case BookSnoozeResult.Missing:
                        return false;
                    default:
                        if(!failureShown){failureShown=true;AppendPersistentBubble("没能改到 10 分钟后，原提醒没变。可以再试一次。");}
                        return false;
                }
            });
            if(r.Shared)_=SendBookReminder(r);
        }
        _refreshReminderSheet?.Invoke();
    }

    private static void ClearOldReminderHandoffs(){
        try{
            var dir=new DirectoryInfo(ReminderOutbox);
            if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0)return;
            foreach(var file in dir.EnumerateFiles("*.json",SearchOption.TopDirectoryOnly))
                if(Guid.TryParseExact(Path.GetFileNameWithoutExtension(file.Name),"N",out _)&&
                    (file.Attributes&FileAttributes.ReparsePoint)==0&&DateTime.UtcNow-file.LastWriteTimeUtc>TimeSpan.FromMinutes(8))
                    File.Delete(file.FullName);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }

    private async Task SendBookReminder(BookReminder r){
        if(string.IsNullOrWhiteSpace(_chatAccess)||_syncToggle?.IsChecked!=true)return;
        string? file=null;
        try{
            ClearOldReminderHandoffs();
            var dir=Directory.CreateDirectory(ReminderOutbox);
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0)return;
            string key=r.Id.ToString("N");
            string proposed=Path.Combine(dir.FullName,key+".json");
            using(var output=new FileStream(proposed,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                file=proposed;
                JsonSerializer.Serialize(output,new {id=r.Id, message=r.Text, requestedUtc=DateTimeOffset.UtcNow, shared=true});
            }
            using var job=CancellationTokenSource.CreateLinkedTokenSource(_bookLife.Token);
            job.CancelAfter(TimeSpan.FromMinutes(5));
            using var sent=await ChatSubmit(_chatAccess!,r.Id,"@doulong/reminder/v1:"+key,job.Token);
            if(!sent.IsSuccessStatusCode)return;
            while(_syncToggle?.IsChecked==true){
                await Task.Delay(3000,job.Token);
                using var req=PetChatRequest(System.Net.Http.HttpMethod.Get,"desktop/v1/messages/"+r.Id.ToString("D"));
                using var response=await ChatHttp.SendAsync(req,job.Token);
                if(response.StatusCode is System.Net.HttpStatusCode.Gone or System.Net.HttpStatusCode.Forbidden)return;
                if(!response.IsSuccessStatusCode)continue;
                using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(job.Token));
                var root=json.RootElement;
                if(root.TryGetProperty("id",out var id)&&id.ValueKind==JsonValueKind.String&&id.TryGetGuid(out var found)&&found==r.Id&&
                    root.TryGetProperty("state",out var state)&&state.ValueEquals("replied")&&root.TryGetProperty("room_verified",out var ok)&&ok.ValueKind==JsonValueKind.True)return;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Net.Http.HttpRequestException or OperationCanceledException or JsonException){}
        finally{if(file is not null){try{File.Delete(file);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}}}
    }

    private static TextBlock BookText(string text,double size,Brush brush,bool strong=false){
        var t=PetText(text,size,brush);if(strong)t.FontWeight=FontWeights.SemiBold;return t;
    }
    private static Button BookButton(string label,bool primary=false){
        var b=new Button{Content=label,Template=CandyTemplate("Candy"),FontFamily=PetFont,FontSize=13,
            FontWeight=FontWeights.SemiBold,MinHeight=35,MinWidth=34,Padding=new Thickness(14,5,14,4),Cursor=Cursors.Hand};
        PaintCandy(b,primary);
        b.Margin=new Thickness(0,0,7,0);AutomationProperties.SetName(b,label);return b;
    }
    private void OpenNotebook(bool memoFirst){
        if(_notebook is not null){
            if(_notebook.Tag is Action<bool> show)show(memoFirst);
            _notebook.Activate();return;
        }
        var shell=new Grid{Background=CandyBrush("Sky"),Margin=new Thickness(0)};
        shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(64)});
        shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        var top=new Grid{Margin=new Thickness(21,7,14,7),Background=Brushes.Transparent};
        top.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(49)});
        top.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        top.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var avatar=new Image{Source=_strips["idle"][0].Bitmap,Width=39,Height=39,Stretch=Stretch.Uniform};
        var chip=new Border{Background=Brushes.White,Width=46,Height=46,CornerRadius=new CornerRadius(23),Child=avatar};
        top.Children.Add(chip);
        var headings=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(7,0,0,0)};
        headings.Children.Add(BookText("豆龙手帐  ✦",22,BookCover,true));

        Grid.SetColumn(headings,1);top.Children.Add(headings);
        var close=BookButton("×");close.Width=34;close.Height=34;close.MinWidth=34;close.FontSize=19;close.Padding=new Thickness(0);close.Margin=new Thickness(0);close.VerticalAlignment=VerticalAlignment.Center;AutomationProperties.SetName(close,"合上手帐");
        Grid.SetColumn(close,2);top.Children.Add(close);shell.Children.Add(top);
        var spread=new Grid{Background=Tone(251,246,255),Margin=new Thickness(9,0,9,9)};
        spread.RowDefinitions.Add(new RowDefinition{Height=new GridLength(49)});
        spread.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        var spine=new Border{Width=5,Background=BookBookmark,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(7,0,0,0),IsHitTestVisible=false};
        Grid.SetRowSpan(spine,2);spread.Children.Add(spine);
        var tabs=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(24,10,8,4)};
        var rem=BookButton("提醒事项");var memo=BookButton("备忘录");
        tabs.Children.Add(rem);tabs.Children.Add(memo);spread.Children.Add(tabs);
        var body=new ContentControl{Margin=new Thickness(23,6,15,12),HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};
        Grid.SetRow(body,1);spread.Children.Add(body);Grid.SetRow(spread,1);shell.Children.Add(spread);
        var jacket=new Border{Background=CandyBrush("Sky"),BorderBrush=Tone(181,148,218),BorderThickness=new Thickness(3),CornerRadius=new CornerRadius(13),Child=shell};
        var window=new Window{Owner=this,Title="豆龙手帐",Width=776,Height=592,MinWidth=692,MinHeight=525,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            ShowInTaskbar=false,Topmost=true,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.CanResize,Content=jacket,FontFamily=PetFont,
            UseLayoutRounding=true,Background=BookCover};
        System.Windows.Shell.WindowChrome.SetWindowChrome(window,new System.Windows.Shell.WindowChrome{
            CaptionHeight=0,UseAeroCaptionButtons=false,GlassFrameThickness=new Thickness(0),
            ResizeBorderThickness=new Thickness(6),CornerRadius=new CornerRadius(13)
        });
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(close,true);
        UseDragHeader(window,top,"notebook",()=>close.IsMouseOver);
        FrameworkElement? reminderSheet=null,memoSheet=null;
        void Show(bool wantMemo){
            body.Content=wantMemo?(memoSheet??=BuildMemoPage()):(reminderSheet??=BuildReminderPage());
            PaintCandy(memo,wantMemo);
            PaintCandy(rem,!wantMemo);
        }
        window.Tag=(Action<bool>)Show;
        rem.Click+=(_,_)=>Show(false);memo.Click+=(_,_)=>Show(true);close.Click+=(_,_)=>window.Close();
        window.Closing+=(_,e)=>{if(memoSheet is not null&&!MemoCanClose())e.Cancel=true;};
        window.Closed+=(_,_)=>{_notebook=null;_refreshReminderSheet=null;};
        window.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){window.Close();e.Handled=true;}};
        _notebook=window;Show(memoFirst);window.Show();
    }

    private FrameworkElement BuildReminderPage(){
        var book=_bookReminders!;
        var grid=new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(338)});
        var pad=new Border{Background=Brushes.White,BorderBrush=BookRule,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(18),Padding=new Thickness(13,10,13,9),Margin=new Thickness(0,0,12,0)};
        var left=new Grid();
        left.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        left.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        var listHeader=BookText("待办清单",16,BookCover,true);listHeader.Margin=new Thickness(0,0,0,8);left.Children.Add(listHeader);
        var list=new ListBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
        AutomationProperties.SetName(list,"提醒清单");Grid.SetRow(list,1);left.Children.Add(list);pad.Child=left;grid.Children.Add(pad);
        var form=new StackPanel{Margin=new Thickness(8,4,3,0)};
        var editor=new ScrollViewer{Content=form,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        var card=new Border{Child=editor,Background=Brushes.White,BorderBrush=BookRule,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(18),Padding=new Thickness(9)};
        Grid.SetColumn(card,1);grid.Children.Add(card);
        var heading=BookText("写下一件事",17,BookCover,true);form.Children.Add(heading);
        void Label(string caption){var t=BookText(caption,12,BookSepia,true);t.Margin=new Thickness(0,10,0,4);form.Children.Add(t);}
        TextBox Field(string name,int max){
            var t=new TextBox{Template=CandyTemplate("Field"),FontSize=14,FontFamily=PetFont,Foreground=BookCover,Background=Tone(255,253,245),BorderBrush=BookRule,
                BorderThickness=new Thickness(1),Padding=new Thickness(8,5,8,5),MaxLength=max};
            AutomationProperties.SetName(t,name);return t;
        }
        Label("要做什么");
        var title=Field("要做什么",180);title.AcceptsReturn=true;title.Height=55;title.TextWrapping=TextWrapping.Wrap;title.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;form.Children.Add(title);
        Label("什么时候提醒");
        var pair=new StackPanel{Orientation=Orientation.Horizontal};form.Children.Add(pair);
        var day=new DatePicker{Width=148,BorderBrush=BookRule,Background=Brushes.White,FontSize=14,Language=System.Windows.Markup.XmlLanguage.GetLanguage("zh-CN"),Foreground=BookCover};
        AutomationProperties.SetName(day,"提醒日期");pair.Children.Add(day);
        var time=Field("时间，使用 24 小时制",5);time.Width=72;time.Margin=new Thickness(7,0,0,0);pair.Children.Add(time);
        var quick=new WrapPanel{Margin=new Thickness(0,7,0,0)};form.Children.Add(quick);
        var in10=BookButton("10分钟");var in30=BookButton("30分钟");var tomorrow=BookButton("明早9点");quick.Children.Add(in10);quick.Children.Add(in30);quick.Children.Add(tomorrow);
        var share=new CheckBox{Content="也发到豆龙对话",IsEnabled=!string.IsNullOrWhiteSpace(_chatAccess),Foreground=BookCover,
            Margin=new Thickness(1,14,0,5)};form.Children.Add(share);
        var status=BookText("",12,BookSepia);status.Margin=new Thickness(0,5,0,8);
        AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);form.Children.Add(status);
        var buttons=new WrapPanel();var add=BookButton("记下来",true);var clear=BookButton("新建");var del=BookButton("删除");buttons.Children.Add(add);buttons.Children.Add(clear);buttons.Children.Add(del);form.Children.Add(buttons);
        Guid? edit=null;bool rebuilding=false;
        void Time(DateTime dt){day.SelectedDate=dt.Date;time.Text=dt.ToString("HH:mm",CultureInfo.InvariantCulture);}
        void Reset(){
            list.SelectedItem=null;edit=null;title.Clear();Time(DateTime.Now.AddMinutes(10));share.IsChecked=share.IsEnabled;
            heading.Text="写下一件事";add.Content="记下来";del.IsEnabled=false;
        }
        void Refresh(){
            var preserve=edit;
            rebuilding=true;list.Items.Clear();
            if(book.Rows.Count==0){
                var empty = new StackPanel { Margin=new Thickness(0,36,0,0), HorizontalAlignment=HorizontalAlignment.Center };
                empty.Children.Add(new Image { Source=_strips["idle"][0].Bitmap, Width=90, Height=90, Margin=new Thickness(0,0,0,12) });
                empty.Children.Add(BookText("还没有提醒，右边写一条吧。",13,BookSepia));
                list.Items.Add(new ListBoxItem{Content=empty,IsEnabled=false});
            }else{
                foreach(var r in book.Rows.OrderBy(x=>x.Shown).ThenBy(x=>x.Shown?-x.Due.UtcTicks:x.Due.UtcTicks)){
                    var row=new StackPanel{Margin=new Thickness(6,3,5,4)};
                    var local=r.Due.ToLocalTime();string when=local.ToString("M月d日 HH:mm",BookCulture);
                    row.Children.Add(BookText(when+(r.Shown?"  ·  已提醒":r.Shared?"  ·  同步到对话":""),11,BookSepia));
                    row.Children.Add(BookText(r.Text,14,BookCover,true));
                    var entry=new ListBoxItem{Tag=r.Id,Content=row};list.Items.Add(entry);
                    if(preserve==r.Id)list.SelectedItem=entry;
                }
            }
            rebuilding=false;
        }
        _refreshReminderSheet=Refresh;
        list.SelectionChanged+=(_,_)=>{
            if(rebuilding || list.SelectedItem is not ListBoxItem{Tag:Guid i})return;
            var r=book.Rows.FirstOrDefault(x=>x.Id==i);if(r is null)return;
            edit=i;title.Text=r.Text;Time(r.Due.LocalDateTime);share.IsChecked=r.Shared;heading.Text=r.Shown?"已提醒的事项":"修改提醒";add.Content=r.Shown?"另存为新提醒":"保存修改";del.IsEnabled=book.Ready;
        };
        in10.Click+=(_,_)=>Time(DateTime.Now.AddMinutes(10));
        in30.Click+=(_,_)=>Time(DateTime.Now.AddMinutes(30));
        tomorrow.Click+=(_,_)=>Time(DateTime.Today.AddDays(1).AddHours(9));
        clear.Click+=(_,_)=>{Reset();title.Focus();};
        day.DateValidationError+=(_,e)=>{e.ThrowException=false;status.Text="请从日历选择有效日期。";};
        add.Click+=(_,_)=>{
            string task=title.Text.Trim();
            if(task.Length==0){status.Text="先写下要做什么。";title.Focus();return;}
            if(!DateTime.TryParse(day.Text,BookCulture,DateTimeStyles.None,out var entered) || !BookReminders.TryTime(entered,time.Text,TimeZoneInfo.Local,out var due)){
                status.Text="请选日期并输入 24 小时制时间，例如 16:30。";return;
            }
            if(due<=DateTimeOffset.Now){status.Text="请选择一个还没到的时间。";return;}
            var old=book.Rows.FirstOrDefault(x=>x.Id==edit);
            var id=old is {Shown:false}?old.Id:Guid.NewGuid();
            var rows=book.Rows.Where(x=>x.Id!=id).ToList();
            rows.Add(new BookReminder(id,task,due,share.IsEnabled&&share.IsChecked==true));
            if(!book.Save(rows)){status.Text=rows.Count>BookReminders.Limit?"手帐暂时写满了，先清理一些旧提醒。":"没有保存成功，原提醒未改。";return;}
            Reset();Refresh();status.Text="记好啦，到点来叫你。";
        };
        del.Click+=(_,_)=>{
            if(edit is not Guid id)return;
            if(MessageBox.Show(_notebook!,"划掉这条提醒？","豆龙手帐",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            if(!book.Save(book.Rows.Where(r=>r.Id!=id).ToList())){status.Text="删除失败，提醒仍然保留。";return;}
            Reset();Refresh();status.Text="已经划掉了。";
        };
        Reset();Refresh();
        if(!book.Ready){status.Text="提醒文件打不开。为了保留旧数据，本次不覆盖。";add.IsEnabled=false;clear.IsEnabled=false;}
        return grid;
    }

    internal static int CheckBookReminderStore(string folder){
        var file=Path.Combine(folder,"reminder-smoke.json");
        var store=new BookReminders(file);
        var now=DateTimeOffset.UtcNow;
        var first=new BookReminder(Guid.NewGuid(),"植物浇水",now.AddSeconds(-1),false);
        var second=new BookReminder(Guid.NewGuid(),"收拾书桌",now.AddMinutes(30),true);
        if(!store.Save(new(){first,second}))return 80;
        var read=new BookReminders(file);if(!read.Ready||read.Rows.Count!=2||read.Due(now).Single().Id!=first.Id)return 81;
        if(!read.Save(read.Rows.Select(r=>r.Id==first.Id?r with {Shown=true}:r).ToList())||new BookReminders(file).Due(now).Length!=0)return 82;
        var third=new BookReminder(Guid.NewGuid(),"并行试提醒",now.AddSeconds(-2),true,true);
        if(!read.Save(read.Rows.Append(third).ToList()))return 85;
        if(read.SnoozeShown(first.Id,now)!=BookSnoozeResult.Saved||read.SnoozeShown(first.Id,now)!=BookSnoozeResult.Missing)return 86;
        if(read.Rows.Single(r=>r.Text==first.Text) is not {Shown:false,Shared:false} later||later.Id==first.Id||later.Due!=now.AddMinutes(10))return 87;
        if(read.SnoozeShown(second.Id,now)!=BookSnoozeResult.Missing||read.SnoozeShown(third.Id,now)!=BookSnoozeResult.Saved)return 88;
        var reopened=new BookReminders(file);
        if(reopened.Rows.Count!=3||reopened.Rows.Single(r=>r.Id==second.Id)!=second||reopened.Due(now.AddMinutes(10).AddTicks(-1)).Length!=0)return 89;
        var again=reopened.Due(now.AddMinutes(10));
        if(again.Length!=2||again.Single(r=>r.Text==third.Text) is not {Shown:false,Shared:true} pending||pending.Id==third.Id)return 91;
        if(!BookReminders.TryTime(new DateTime(2026,12,14),"9:05",TimeZoneInfo.Utc,out var due)||due.Hour!=9||due.Minute!=5||
            !BookReminders.TryTime(new DateTime(2026,12,14),"19:30",TimeZoneInfo.Utc,out _)||BookReminders.TryTime(now.Date,"24:00",TimeZoneInfo.Utc,out _))return 83;
        File.WriteAllText(file,"{");
        if(new BookReminders(file).Ready)return 84;
        File.Delete(file);
        return 0;
    }
}
