using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
namespace Doulong;
internal sealed partial class PetWindow {
    private int _chatterChance=ChatterPolicy.ChanceDefault;
    private static string ChatterChancePath=>Path.Combine(ChatterPath,"proactive-chance.txt");
    private void ConfigureChatterChance(){
        try{
            if(File.Exists(ChatterChancePath) && int.TryParse(File.ReadAllText(ChatterChancePath),NumberStyles.Integer,CultureInfo.InvariantCulture,out int p))
                _chatterChance=Math.Clamp(p,0,100);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        var choice=new MenuItem();
        void Header()=>choice.Header=$"主动搭话概率…（{_chatterChance}%）";
        Header();
        _menu.Items.Add(choice);
        choice.Click+=(_,_)=>{
            if(_chanceDialog is not null){_chanceDialog.Activate();return;}
            var ink=Tone(71,48,109);
            var done=BookButton("保存",true);done.IsDefault=true;
            var caption=new TextBlock{FontSize=21,FontWeight=FontWeights.SemiBold,Foreground=ink};
            var slider=new Slider{Minimum=0,Maximum=100,Value=_chatterChance,IsSnapToTickEnabled=true,
                TickFrequency=1,SmallChange=1,LargeChange=10,IsMoveToPointEnabled=true,Margin=new Thickness(0,12,0,12),
                AutoToolTipPlacement=System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft};
            System.Windows.Automation.AutomationProperties.SetName(slider,"主动搭话概率百分比");
            void Value()=>caption.Text=$"每分钟搭话概率：{(int)slider.Value}%";
            Value();slider.ValueChanged+=(_,_)=>Value();
            var tip=new TextBlock{Visibility=Visibility.Collapsed,TextWrapping=TextWrapping.Wrap,Foreground=ink};
            var panel=new StackPanel{Margin=new Thickness(18)};
            panel.Children.Add(caption);panel.Children.Add(slider);panel.Children.Add(tip);
            done.HorizontalAlignment=HorizontalAlignment.Right;done.Margin=new Thickness(0,18,0,0);panel.Children.Add(done);
            var win=new Window{Title="主动搭话概率",Width=365,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
                FontFamily=new System.Windows.Media.FontFamily("Microsoft YaHei UI"),Background=DoulongUiArt.Page,
                Owner=this,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=panel};
            StyleAdjustment(win,panel,caption,slider);
            _chanceDialog=win;win.Closed+=(_,_)=>_chanceDialog=null;
            done.Click+=(_,_)=>{
                int value=(int)slider.Value;string temp=ChatterChancePath+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{
                    Directory.CreateDirectory(ChatterPath);
                    try{File.WriteAllText(temp,value.ToString(CultureInfo.InvariantCulture));File.Move(temp,ChatterChancePath,true);}
                    finally{if(File.Exists(temp))File.Delete(temp);}
                    _chatterChance=value;Header();win.Close();
                }catch(Exception e) when(e is IOException or UnauthorizedAccessException){tip.Text="保存失败，原来的概率没有改动。";tip.Visibility=Visibility.Visible;}
            };
            win.Show();
        };
    }
}