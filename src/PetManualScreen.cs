using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Gdi=System.Drawing;
using Forms=System.Windows.Forms;

namespace Doulong;

internal sealed partial class PetWindow
{
    private Window? _manualScreenPanel;
    private void ConfigureManualScreens(){
        var cleanup=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(40)};
        cleanup.Tick+=(_,_)=>CleanManualScreens();
        ContentRendered+=(_,_)=>{CleanManualScreens();cleanup.Start();};
        Closed+=(_,_)=>cleanup.Stop();
    }

    private static BitmapSource? ReadManualRegion(ManualRegion selection) => null;

    internal static Image CreateManualScreenPreview()=>new(){
        Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,MaxHeight=320,MinHeight=0,Visibility=Visibility.Collapsed
    };

    private void OpenManualScreenPanel(Window composer,TextBox input,TextBlock composerStatus,
        Func<bool>? checkAccess=null,Func<Task<ManualRegion?>>? select=null,Func<ManualRegion,BitmapSource?>? readRegion=null)
    {
        bool CanCapture()=>checkAccess?.Invoke()??ManualScreenPaired;
        if(!CanCapture()){composerStatus.Text="先开启对话同步，再发送截图。";return;}
        if(_submitGate.IsBusy)return;
        if(_manualScreenPanel is Window visible){visible.Activate();return;}
        var guidance=PetText("拖动框选要发的区域，预览后再确认。",13,PetMuted);
        var close=PetButton("×",false);AutomationProperties.SetName(close,"取消截图");
        var title=TitleRow("发送截图","",close);title.Background=Brushes.Transparent;
        var root=new StackPanel{Margin=new Thickness(15)};
        root.Children.Add(title);guidance.Margin=new Thickness(0,9,0,9);root.Children.Add(guidance);
        var preview=CreateManualScreenPreview();
        AutomationProperties.SetName(preview,"即将发送的真实截图预览");
        var picture=new Border{Child=preview,Background=PetWhite,BorderBrush=PetLine,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(10),Padding=new Thickness(5),Visibility=Visibility.Collapsed,ClipToBounds=true,
            Margin=new Thickness(0,0,0,8)};
        root.Children.Add(picture);
        var feedback=PetText("",12,PetMuted);feedback.Margin=new Thickness(0,0,0,7);
        AutomationProperties.SetLiveSetting(feedback,AutomationLiveSetting.Polite);
        root.Children.Add(feedback);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var cancel=PetButton("取消",false);var capture=PetButton("拉框截图",false);var confirm=PetButton("确认发送",true);
        capture.Margin=new Thickness(7,0,7,0);confirm.IsEnabled=false;
        buttons.Children.Add(cancel);buttons.Children.Add(capture);buttons.Children.Add(confirm);root.Children.Add(buttons);

        var pane=PetChrome("截图给豆龙",510,root);
        _manualScreenPanel=pane;
        UseDragHeader(pane,title,"manual-screenshot",()=>close.IsMouseOver);
        bool capturing=false,sending=false,ambiguous=false,completed=false;
        BitmapSource? selected=null;
        void Drop(){
            selected=null;preview.Source=null;preview.Visibility=Visibility.Collapsed;picture.Visibility=Visibility.Collapsed;
            confirm.IsEnabled=false;
        }
        void Cancel(){
            if(capturing||sending)return;
            pane.Close();
        }
        pane.Closing+=(_,e)=>{if(capturing||sending)e.Cancel=true;};
        pane.Closed+=(_,_)=>{
            Drop();
            if(ReferenceEquals(_manualScreenPanel,pane))_manualScreenPanel=null;
            if(!completed&&ReferenceEquals(_chatPanel,composer)){
                if(!composer.IsVisible)composer.Show();
                composer.Activate();input.Focus();
            }
        };
        composer.Closed+=(_,_)=>{if(ReferenceEquals(_manualScreenPanel,pane))Cancel();};
        pane.ContentRendered+=(_,_)=>{if(!RestoreUiWindowPosition(pane,"manual-screenshot"))PinNearPet(pane,true);};
        pane.SizeChanged+=(_,_)=>{if(pane.IsVisible&&!RestoreUiWindowPosition(pane,"manual-screenshot"))PinNearPet(pane,true);};
        pane.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Cancel();}};
        close.Click+=(_,_)=>Cancel();cancel.Click+=(_,_)=>Cancel();
        capture.Click+=async (_,_)=>{
            if(capturing||sending||ambiguous||_submitGate.IsBusy||!CanCapture())return;
            capturing=true;capture.IsEnabled=cancel.IsEnabled=close.IsEnabled=false;Drop();
            bool restore=composer.IsVisible;
            try{
                pane.Hide();if(restore)composer.Hide();
                var region=await (select??SelectManualRegion)();
                if(region is null){feedback.Text="";return;}
                if(!ValidManualRegion(region)){feedback.Text="框选区域太小或超出屏幕，请重试。";return;}
                // The selector closed its overlays before completion. Let Windows redraw the underlying desktop.
                await Task.Delay(160);
                if(!ReferenceEquals(_chatPanel,composer)||!CanCapture())return;
                selected=await Task.Run(()=>(readRegion??ReadManualRegion)(region));
            }finally{
                capturing=false;capture.IsEnabled=cancel.IsEnabled=close.IsEnabled=true;
                if(ReferenceEquals(_chatPanel,composer)){
                    if(restore&&!composer.IsVisible)composer.Show();
                    pane.Show();pane.Activate();
                }else if(ReferenceEquals(_manualScreenPanel,pane)){Cancel();}
            }
            if(selected is null){
                if(ReferenceEquals(_manualScreenPanel,pane))feedback.Text="没截到画面，可以重试。";
                return;
            }
            preview.Source=selected;preview.Visibility=picture.Visibility=Visibility.Visible;
            confirm.IsEnabled=true;capture.Content="重新框选";
            feedback.Text="确认这是你要发送的画面；输入框里的文字会一起发送。";
        };
        confirm.Click+=async (_,_)=>{
            if(sending||capturing||ambiguous||selected is not BitmapSource image)return;
            if(!ManualScreenPaired){feedback.Text="请先开启对话同步，预览不会自动发送。";return;}
            int lease=_submitGate.TryStart();if(lease==0)return;
            string question=input.Text.Trim();
            sending=true;input.IsReadOnly=true;capture.IsEnabled=confirm.IsEnabled=cancel.IsEnabled=close.IsEnabled=false;
            feedback.Text="正在提交…";FavorFastSync();
            ManualScreenResult result=ManualScreenResult.Rejected;
            try{result=await QueueManualScreenAsync(image,question);}
            finally{
                sending=false;_submitGate.Release(lease);input.IsReadOnly=false;
                capture.IsEnabled=confirm.IsEnabled=cancel.IsEnabled=close.IsEnabled=true;
            }
            if(result==ManualScreenResult.Accepted){
                completed=true;
                if(ReferenceEquals(_chatPanel,composer)&&input.Text.Trim()==question){input.Clear();composerStatus.Text="";composer.Hide();}
                pane.Close();
                return;
            }
            if(result==ManualScreenResult.Unknown){
                ambiguous=true;Drop();capture.IsEnabled=false;
                feedback.Text="没能确认是否提交。文字还在，重发前请先查看当前对话。";
            }else feedback.Text="没能提交。截图还在预览里，文字没有清除。";
        };
        pane.Show();
    }
}
