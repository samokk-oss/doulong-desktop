using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Doulong.FriendVisit;
using Screen = System.Windows.Forms.Screen;

namespace Doulong;

internal sealed partial class PetWindow
{
    private DirectWindow? _friendVisitPanel;
    private bool _friendVisitAway;
    private Visibility _friendVisitPreviousVisibility;
    private bool _friendVisitPreviousHitTest;

    private MenuItem BuildFriendVisitMenu()
    {
        var item=new MenuItem{Header="好友串门…"};
        AutomationProperties.SetAutomationId(item,"DoulongFriendVisit");
        item.Click+=(_,_)=>OpenFriendVisitPanel();
        return item;
    }
    private void OpenFriendVisitPanel()
    {
        if(_friendVisitPanel is { } current){current.Show();return;}
        _friendVisitPanel=new DirectWindow(Application.Current,SetFriendVisitAway,FriendVisitWorkArea,()=>Left,
            CanFriendVisit,()=>_friendVisitPanel=null);
        _friendVisitPanel.Show();
    }
    private bool CanFriendVisit() => _friendVisitAway || (!ActivityAway && !NestActive && !BowlEatingActive &&
        !IsDailyActivityPlaying && _desktopToyActive is null && !_farmVisitPending && !_pondVisitPending &&
        !_dragging && !_playingBody && !_yarnInvite.Active && _play==Game.None && !GameQuietActive && _state!="dizzy");
    private System.Windows.Rect FriendVisitWorkArea()
    {
        if(!TryGetPetRect(out var pet)||PresentationSource.FromVisual(this)?.CompositionTarget is not { } target)
            return SystemParameters.WorkArea;
        var bounds=Screen.FromRectangle(pet).WorkingArea;
        var inverse=target.TransformFromDevice;
        return new System.Windows.Rect(inverse.Transform(new Point(bounds.Left,bounds.Top)),inverse.Transform(new Point(bounds.Right,bounds.Bottom)));
    }
    private void SetFriendVisitAway(bool away)
    {
        if(_friendVisitAway==away)return;
        _friendVisitAway=away;
        var now=Environment.TickCount64;
        if(away){
            if(!_shopSmoke){EndRoam(now);_petClicks.Clear();}
            _friendVisitPreviousVisibility=_pet.Visibility;
            _friendVisitPreviousHitTest=_pet.IsHitTestVisible;
            _pet.Visibility=Visibility.Hidden;
            _pet.IsHitTestVisible=false;
        }else{
            _pet.Visibility=_friendVisitPreviousVisibility;
            _pet.IsHitTestVisible=_friendVisitPreviousHitTest;
            if(!_shopSmoke){SetState("idle",now);_nextRoam=now+10000;QueueBubblePosition();}
        }
    }
    private static void AppendSettingsTail(MenuItem settings,System.Collections.Generic.IEnumerable<MenuItem> dot,MenuItem? exit)
    {
        foreach(var entry in dot)settings.Items.Add(entry);
        if(exit is null)return;
        if(settings.Items.Count>0 && settings.Items[settings.Items.Count-1] is not Separator)
            settings.Items.Add(new Separator());
        settings.Items.Add(exit);
    }
    internal static int CheckFriendVisitPanel()
    {
        var testMenu=new MenuItem();
        var other=new MenuItem{Header="外观"};
        testMenu.Items.Add(other);
        var exit=new MenuItem{Header="退出豆龙"};
        var dot=DotSubscriptionSetup.SettingsEntries(()=>{},()=>{});
        AppendSettingsTail(testMenu,dot,exit);
        if(testMenu.Items.Count!=5||!ReferenceEquals(testMenu.Items[0],other)||
            testMenu.Items[1] is not MenuItem{Header:"Dot 接入说明"}||
            testMenu.Items[2] is not MenuItem{Header:"订阅 Dot 消息"}||
            testMenu.Items[3] is not Separator||!ReferenceEquals(testMenu.Items[4],exit))
            return 75;
        var pet=new PetWindow(shopSmoke:true);
        if(pet.BuildFriendVisitMenu().Header as string!="好友串门…")return 71;
        pet.SetFriendVisitAway(true);
        if(!pet.ActivityAway||pet._pet.Visibility!=Visibility.Hidden||pet._pet.IsHitTestVisible||
            pet.ManualTravelConflict()!="豆龙去好友桌面串门了，等它回来再出发吧。")return 72;
        pet.SetFriendVisitAway(false);
        if(pet._friendVisitAway||pet._pet.Visibility==Visibility.Hidden||!pet._pet.IsHitTestVisible)return 73;
        return 0;
    }

}
