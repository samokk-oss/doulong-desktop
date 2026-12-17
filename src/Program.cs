using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Doulong;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {


        if(args.Length==1 && args[0]=="--check-interaction-art") { Environment.ExitCode=PetWindow.CheckPlayArt(); return; }
        if(args.Length==1 && args[0]=="--check-body-art") { Environment.ExitCode=PetWindow.CheckNewBodyArt(); return; }
        if(args.Length==1 && args[0]=="--check-carry-art") { Environment.ExitCode=PetWindow.CheckCarryArt(); return; }
        if(args.Length==1 && args[0]=="--check-thinking-art") { Environment.ExitCode=PetWindow.CheckThinkingArt(); return; }
        if(args.Length==1 && args[0]=="--check-lens"){Environment.ExitCode=PetWindow.CheckLensArt();return;}
        if(args.Length==1 && args[0]=="--check-notebook-store"){
            string folder=Path.Combine(Path.GetTempPath(),"Doulong-Notebook-Test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
            try{Environment.ExitCode=PetWindow.CheckBookReminderStore(folder);}finally{File.Delete(Path.Combine(folder,"reminder-smoke.json"));Directory.Delete(folder,false);}return;
        }
        if(args.Length==1&&args[0]=="--check-nest"){Environment.ExitCode=PetWindow.CheckNestLogic();return;}
        if(args.Length==1&&args[0]=="--check-chores"){Environment.ExitCode=PetWindow.CheckChores();return;}
        if(args.Length==1&&args[0]=="--check-care"){Environment.ExitCode=PetWindow.CheckCare();return;}
        if(args.Length==1 && args[0]=="--check-yarn-invite-art") { Environment.ExitCode=PetWindow.CheckYarnInviteArt(); return; }
        if(args.Length==1 && args[0]=="--check-bowl-art") { Environment.ExitCode=PetWindow.CheckBowlAssets(); return; }
        if(args.Length==1&&args[0]=="--check-region-thinking"){Environment.ExitCode=PetWindow.CheckRegionThinking();return;}
        if(args.Length==1&&args[0]=="--check-toolbar-care"){Environment.ExitCode=PetWindow.CheckToolbarCare();return;}
        if(args.Length==1&&args[0]=="--check-sad-activity"){Environment.ExitCode=PetWindow.CheckSadActivity();return;}
        if(args.Length==1&&args[0]=="--check-pond-scheduling"){Environment.ExitCode=PetWindow.CheckPondSchedule();return;}
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        app.Run(new PetWindow{StartWithManualGlance=args.Length==1&&args[0]=="--test-creative-glance", TestNotebookDelivery=args.Length==1&&args[0]=="--test-notebook-delivery",StartFarmProbe=args.Length==1&&args[0]=="--test-farm-visit"});
    }
}

internal sealed partial class PetWindow : Window
{
    private readonly Image _pet = new() { Stretch = Stretch.Uniform };
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(32) };
    private readonly Dictionary<string, Frame[]> _strips = new(StringComparer.Ordinal);
    private readonly MenuItem _roamToggle = new() { Header = "自动巡游", IsCheckable = true, IsChecked = true, StaysOpenOnClick = false };
    private readonly MenuItem _gazeToggle = new() { Header="跟随鼠标视线", IsCheckable=true, IsChecked=true };
    private int? _gazeFrame;
    private string _state = "idle";
    private int _index;
    private long _frameUntil;
    private long _nextRoam = Environment.TickCount64 + 8000;
    private long _moveUntil;
    private int? _goalX;
    private Forms.Screen? _roamDestination;
    private int _roamDirection;
    private int _roamsUntilSwitch = 1;
    private Forms.Screen? _bridgeDestination;
    private int _bridgeEntryX;
    private int _lane;
    private WorkArea _laneScreen;
    private bool _laneProbeRecorded;
    private bool _dragging;
    private Forms.Screen? _dragScreen;
    private int _dragOffsetX;
    private long _nextAnchorCheck;
    private bool _anchorProbeRecorded;
    private readonly TranslateTransform _footShift = new();
    private Frame? _renderedFrame;
    private Window? _sizeDialog;
    private int _sizePercent = PetSize.Read();
    private readonly ContextMenu _menu = new();
    private IntPtr _handle;
    private readonly record struct Frame(BitmapSource Bitmap, int DurationMs, int AlphaBottom);

    internal PetWindow()
    {
        Title = "豆龙桌宠";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Width = PetSize.Width(_sizePercent);
        Height = PetSize.Height(_sizePercent);
        WindowStartupLocation = WindowStartupLocation.Manual;
        var imageHost = new Grid { ClipToBounds = true };
        imageHost.Children.Add(_pet);
        ConfigureMouseReaction(imageHost);
        ConfigureCare(imageHost);
        ConfigureFoodBowl();
        ConfigureYarnInvitation(imageHost);
        Content = imageHost;
        ConfigurePlayBody();
        _pet.SizeChanged += (_, _) => ApplyFootBaseline();
        ContextMenu = _menu;
        _pet.Focusable = false;
        foreach (var key in new[] { "idle", "left", "right", "look", "dizzy" }) _strips[key] = LoadStrip(key);
        SetState("idle", Environment.TickCount64);
        _roamToggle.Click += (_, _) =>
        {
            if (!_roamToggle.IsChecked) EndRoam(Environment.TickCount64);
            else _nextRoam = Environment.TickCount64 + 2500;
        };
        _menu.Items.Add(_roamToggle);
        _menu.Items.Add(_gazeToggle);
        _gazeToggle.Click += (_,_) => RefreshGaze();
        var sizes = new MenuItem { Header = "大小…" };
        sizes.Click += (_, _) => OpenSizeSlider();
        _menu.Items.Add(sizes); AddChatMenu();  AddPetPlay(imageHost); ConfigureNotebook();
        _menu.Items.Add(new Separator());
        var close = new MenuItem { Header = "退出豆龙" };
        close.Click += (_, _) => Close();
        _menu.Items.Add(close); RestylePetToolbar();
        _menu.Opened += (_,_)=>{_petClicks.Clear();EndRoam(Environment.TickCount64);};
        _pet.MouseLeftButtonDown += (_,e)=>{if(!HandleFarmSignClick(e))PetPress(e);};
        _pet.MouseMove += (_,e)=>{if(!HandleFarmSignMove(e))PetPointerMoved(e);};
        _pet.MouseLeftButtonUp += (_,e)=>{if(!HandleFarmSignRelease(e))PetRelease(e);};
        _pet.LostMouseCapture += (_,_)=>{EndFarmSignPress(false);_petClicks.LostPress();_yarnInvite.Release();FinishDrag();};
        SourceInitialized += (_, _) => _handle = new WindowInteropHelper(this).Handle;
        ContentRendered += (_, _) =>
        {
            if (_timer.IsEnabled) return;
            PlaceInitially();
            _timer.Start();
        };
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (_play is Game.Ball or Game.Caught || _nestPhase==NestPhase.Walking || BowlEatingActive || _inviteCrossing is not null) return;
            if (!_dragging && _goalX is not null) EndRoam(Environment.TickCount64);
            ClampToScreen();
        });
        Closed += (_, _) => _timer.Stop();
        _timer.Tick += (_, _) => Update();
    }

    private bool StartDrag(int initialX)
    {
        if(!TryGetPetRect(out var rect))return false;
        if(!_pet.IsMouseCaptured && !_pet.CaptureMouse())return false;
        if(_play!=Game.None)StopPetPlay(Environment.TickCount64);
        var screen=Forms.Screen.FromRectangle(rect);
        EndRoam(Environment.TickCount64);
        _dragging=true;
        _dragScreen=screen;
        _dragOffsetX=Math.Clamp(initialX-rect.Left,0,Math.Max(0,rect.Width-1));
        AnchorToTaskbar(screen);
        BeginCarry(Environment.TickCount64);
        return true;
    }

    private void DragAlongTaskbar(System.Windows.Input.MouseEventArgs e)
    {
        if (!_dragging || !TryGetPetRect(out var rect) || _dragScreen is null) return;
        if (e.LeftButton != MouseButtonState.Pressed) { FinishDrag(true); return; }
        var mouse = Forms.Cursor.Position;
        var pointerScreen = Forms.Screen.FromPoint(mouse);
        var screen = _dragScreen;
        bool switching = pointerScreen.DeviceName != screen.DeviceName &&
            TaskbarLane.PointerEntered(AsWorkArea(pointerScreen.Bounds), mouse.X, mouse.Y);
        if (switching && GetLane(pointerScreen, rect.Width, rect.Height) is not null)
        {
            screen = pointerScreen;
            _dragScreen = pointerScreen;
        }
        var work = AsWorkArea(screen.WorkingArea);
        int? y = GetLane(screen, rect.Width, rect.Height);
        if (y is not int lane) return;
        int x = TaskbarLane.DragX(work, mouse.X, _dragOffsetX, rect.Width);
        MoveNative(x, lane);
    }

    private void FinishDrag(bool dropped=false)
    {
        if (!_dragging) return;
        _dragging = false;
        var screen = _dragScreen;
        _dragScreen = null;
        if (_pet.IsMouseCaptured) _pet.ReleaseMouseCapture();
        EndRoam(Environment.TickCount64);
        if (screen is not null) AnchorToTaskbar(screen);
        ReleaseCarry(Environment.TickCount64);
        if(dropped&&screen is not null)QueueNestDrop(screen);
        _nextRoam = Environment.TickCount64 + 12000;
    }

    private bool TryGetPetRect(out System.Drawing.Rectangle rect)
    {
        rect = default;
        if (_handle == IntPtr.Zero || !GetWindowRect(_handle, out var r)) return false;
        rect = System.Drawing.Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        return rect.Width > 0 && rect.Height > 0;
    }

    private static int AlphaBottom(BitmapSource source)
    {
        BitmapSource rgba = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int stride = 4 * rgba.PixelWidth;
        var pixels = new byte[stride * rgba.PixelHeight];
        rgba.CopyPixels(pixels, stride, 0);
        for (int y = rgba.PixelHeight - 1; y >= 0; y--)
        {
            int solid = 0;
            for (int x = 0; x < rgba.PixelWidth; x++)
                if (pixels[y * stride + x * 4 + 3] >= 128 && ++solid >= 4) return y + 1;
        }
        throw new InvalidDataException("A pet frame has no visible pixels.");
    }

    private void SetRenderedFrame(Frame frame)
    {
        _renderedFrame = frame;
        _pet.Source = frame.Bitmap;
        ApplyFootBaseline();
    }

    private void ApplyFootBaseline()
    {
        if (_renderedFrame is Frame frame)
            _footShift.Y = TaskbarLane.FootShift(frame.Bitmap.PixelHeight, frame.AlphaBottom, _pet.ActualHeight) - CarryPlayback.Lift(_carryPose,_pet.ActualHeight);
    }


    private void OpenSizeSlider()
    {
        if (_sizeDialog is not null) { _sizeDialog.Activate(); return; }
        EndRoam(Environment.TickCount64);
        var slider = new Slider
        {
            Minimum=PetSize.Minimum, Maximum=PetSize.Maximum, Value=_sizePercent,
            TickFrequency=1, SmallChange=1, LargeChange=10, IsSnapToTickEnabled=true,
            IsMoveToPointEnabled=true, AutoToolTipPlacement=System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft,
            Margin=new Thickness(0,6,0,12)
        };
        System.Windows.Automation.AutomationProperties.SetName(slider,"豆龙大小百分比");
        var caption = new TextBlock { Text=$"豆龙大小：{_sizePercent}%", FontSize=15 };
        var buttons=new StackPanel { Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Right };
        var reset=BookButton("恢复 100%");
        var done=BookButton("完成",true);
        var content=new StackPanel { Margin=new Thickness(16) };
        content.Children.Add(caption); content.Children.Add(slider);
        buttons.Children.Add(reset); buttons.Children.Add(done); content.Children.Add(buttons);
        var dialog=new Window
        {
            Title="豆龙大小", Width=300, SizeToContent=SizeToContent.Height, Owner=this, Topmost=true,
            ShowInTaskbar=false, ResizeMode=ResizeMode.NoResize, WindowStyle=WindowStyle.ToolWindow,
            WindowStartupLocation=WindowStartupLocation.CenterOwner, Content=content, Background=PetPaper, Foreground=PetInk, FontFamily=PetFont
        };
        StyleAdjustment(dialog,content,caption,slider);
        _sizeDialog=dialog;
        int previous=_sizePercent;
        slider.ValueChanged += (_,e) =>
        {
            _sizePercent=PetSize.Clamp((int)Math.Round(e.NewValue));
            caption.Text=$"豆龙大小：{_sizePercent}%";
            Width=PetSize.Width(_sizePercent); Height=PetSize.Height(_sizePercent);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => ClampToScreen());
        };
        reset.Click += (_,_) => slider.Value=PetSize.Default;
        done.Click += (_,_) => dialog.Close();
        dialog.PreviewKeyDown += (_,e) => { if(e.Key==Key.Escape){e.Handled=true;dialog.Close();} };
        dialog.Loaded += (_,_) => slider.Focus();
        dialog.ContentRendered += (_,_) =>
        {
            var dh=new WindowInteropHelper(dialog).Handle;
            if(dh!=IntPtr.Zero && GetWindowRect(dh,out var r))
            {
                var dialogRect=System.Drawing.Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
                var point=RoamGeometry.Clamp(AreaFor(dialogRect),r.Left,r.Top,dialogRect.Width,dialogRect.Height);
                SetWindowPos(dh,IntPtr.Zero,point.x,point.y,0,0,0x0001|0x0004|0x0010);
            }
        };
        dialog.Closed += (_,_) =>
        {
            _sizeDialog=null;
            if(previous!=_sizePercent) PetSize.Save(_sizePercent);
            _nextRoam=Environment.TickCount64+5000;
        };
        dialog.Show();
    }

    private static Frame[] LoadStrip(string key)
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "Art", key);
        var frames = Directory.EnumerateFiles(dir, "*.png").OrderBy(p => p, StringComparer.Ordinal).Select(path =>
        {
            var bits = Path.GetFileNameWithoutExtension(path).Split('_');
            int milliseconds = bits.Length > 1 && int.TryParse(bits[^1], out int value) ? Math.Clamp(value, 45, 2500) : 110;
            using var file = File.OpenRead(path);
            var frame = BitmapFrame.Create(file, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            frame.Freeze();
            return new Frame(frame, milliseconds, AlphaBottom(frame));
        }).ToArray();
        if (frames.Length == 0) throw new InvalidDataException($"Missing animation frames: {key}");
        return frames;
    }

    private void SetState(string state, long now)
    {
        _state = state;
        _gazeFrame = null;
        _index = 0;
        ShowFrame(now);
    }

    private void ShowFrame(long now)
    {
        var original = _strips[_state];
        var f = original[_index];
        var sad=SadWalk(_state,now,out long nextSad);
        if (_state != "idle" || (_gazeFrame is null&&_careDraw<0))
            SetRenderedFrame(sad??f);
        _frameUntil = sad.HasValue ? nextSad : now + f.DurationMs;
    }

    private void RefreshGaze()
    {
        if (_state != "idle") return;
        int? next=null;
        if (_gazeToggle.IsChecked && !_dragging && !_menu.IsOpen && _sizeDialog is null &&
            _handle!=IntPtr.Zero && GetWindowRect(_handle,out var r))
        {
            var mouse=Forms.Cursor.Position;
            double focusX=r.Left+(r.Right-r.Left)*0.38;
            double focusY=r.Top+(r.Bottom-r.Top)*0.42;
            next=CursorGaze.SelectFrame(mouse.X-focusX,mouse.Y-focusY,_gazeFrame);
        }
        if(next==_gazeFrame) return;
        _gazeFrame=next;
        SetRenderedFrame(next is int i ? _strips["look"][i] : _strips["idle"][_index]);
    }

    private void Update()
    {
        long now = Environment.TickCount64;
        UpdateCareClock(now);
        UpdateYarnInvitationPreflight(now);
        if(UpdateFarmPresence(now)||UpdatePondPresence(now))return;
        if(UpdateCarry(now))return;
        if(UpdateNest(now))return;
        if(UpdateBowlEating(now))return;
        if (!_playingBody && !_yarnInvite.Active && _state is not ("dizzy" or "think") && now >= _frameUntil)
        {
            _index = (_index + 1) % _strips[_state].Length;
            ShowFrame(now);
        }
        if (_play==Game.None && !_dragging && _goalX is null && _inviteCrossing is null && now >= _nextAnchorCheck)
        {
            _nextAnchorCheck = now + 800;
            ClampToScreen();
        }
        UpdatePetClick(now);
        if (UpdatePetPlay(now)) return;
        if (UpdateYarnInvitation(now)) return;
        if (UpdateMouseReaction(now)) return;
        if (UpdateThinkingPose(now)) return;
        if(_state!="idle"||!ShowCarePose(now))RefreshGaze();
        if (!_roamToggle.IsChecked || _dragging || _menu.IsOpen || _sizeDialog is not null || _chatPanel?.IsVisible == true || Forms.Control.MouseButtons != Forms.MouseButtons.None)
        {
            if (_goalX is not null) EndRoam(now);
            return;
        }
        if (_handle == IntPtr.Zero || !GetWindowRect(_handle, out var current)) return;
        var rect = System.Drawing.Rectangle.FromLTRB(current.Left, current.Top, current.Right, current.Bottom);
        if (rect.Contains(Forms.Cursor.Position)) { if (_goalX is not null) EndRoam(now); return; }
        if (_bridgeDestination is not null)
        {
            AdvanceBridge(now, rect);
            return;
        }
        var screen = Forms.Screen.FromRectangle(rect);
        var area = AsWorkArea(screen.WorkingArea);
        var bounds = AsWorkArea(screen.Bounds);
        if (_goalX is null)
        {
            if (now < _nextRoam) return;
            var lane = GetLane(screen, rect.Width, rect.Height);
            if (lane is not int y) { EndRoam(now); return; }
            var x = RoamGeometry.Clamp(area, rect.X, rect.Y, rect.Width, rect.Height).x;
            if (!InterestPlanner.ClearOfPointer(x, y, rect.Width, rect.Height, Forms.Cursor.Position.X, Forms.Cursor.Position.Y))
            { EndRoam(now); return; }
            int direction = Random.Shared.Next(2) == 0 ? -1 : 1;
            int distance = Random.Shared.Next(85, 171);
            int exit = TaskbarLane.TransferEdgeX(area, rect.Width, direction, entering: false);
            _roamDestination = Math.Abs(x - exit) <= distance ? FindSideMonitor(screen, rect.Width, rect.Height, direction) : null;
            _roamDirection = direction;
            if (TaskbarLane.AutoSwitchDue(_roamsUntilSwitch, Forms.Screen.AllScreens.Length))
            {
                var fartherSide = FindSideMonitor(screen, rect.Width, rect.Height, -direction);
                _roamDestination ??= FindSideMonitor(screen, rect.Width, rect.Height, direction) ?? fartherSide;
                if (_roamDestination is not null)
                {
                    var targetBounds = AsWorkArea(_roamDestination.Bounds);
                    _roamDirection = targetBounds.Left < bounds.Left ? -1 : 1;
                    exit = TaskbarLane.TransferEdgeX(area, rect.Width, _roamDirection, entering: false);
                }
                else
                {
                    var alternate = Forms.Screen.AllScreens.FirstOrDefault(other =>
                        other.DeviceName != screen.DeviceName && GetLane(other, rect.Width, rect.Height) is not null);
                    if (alternate is not null)
                    {
                        _roamDestination = alternate;
                        _roamDirection = alternate.Bounds.Left < screen.Bounds.Left ? -1 : 1;
                        if (TransferRoam(now, rect.Width, rect.Height, null)) return;
                    }
                }
            }
            if (_roamDestination is null) _roamsUntilSwitch = Math.Max(0, _roamsUntilSwitch - 1);
            int target = _roamDestination is not null ? exit : RoamGeometry.TargetX(area, x, rect.Width, direction, distance);
            if (target == x && _roamDestination is null) { EndRoam(now); return; }
            MoveNative(x, y);
            _lane = y;
            _laneScreen = bounds;
            _goalX = target;
            _moveUntil = now + (_roamDestination is null ? 5500 : Math.Clamp(Math.Abs(target - x) * 10 + 2500, 5500, 60000));
            SetState((target == x ? _roamDirection < 0 : target < x) ? "left" : "right", now);
            return;
        }
        if (now >= _moveUntil || _laneScreen != bounds || rect.Y != _lane ||
            !RoamGeometry.CanFit(area, rect.Width, rect.Height) || _lane + rect.Height > area.Bottom)
        { EndRoam(now); return; }
        int goal = Math.Clamp(_goalX.Value, area.Left, area.Right - rect.Width);
        int next = RoamGeometry.Step(rect.X, goal, _roamDestination is not null && Math.Abs(rect.X-goal) > 200 ? 6 : 3);
        var cursor = Forms.Cursor.Position;
        if (!InterestPlanner.ClearOfPointer(next, _lane, rect.Width, rect.Height, cursor.X, cursor.Y))
        { EndRoam(now); return; }
        MoveNative(next, _lane);
        RecordLaneProbe(rect.X, rect.Y);
        if (next == goal)
        {
            if (!TransferRoam(now, rect.Width, rect.Height, screen)) EndRoam(now);
        }
    }

    private static Forms.Screen? FindSideMonitor(Forms.Screen screen, int width, int height, int direction)
    {
        var from = AsWorkArea(screen.Bounds);
        return Forms.Screen.AllScreens
            .Where(candidate => candidate.DeviceName != screen.DeviceName)
            .Where(candidate => TaskbarLane.AreSideNeighbors(from, AsWorkArea(candidate.Bounds), direction))
            .Where(candidate => GetLane(candidate, width, height) is not null)
            .OrderByDescending(candidate => Math.Min(from.Bottom, candidate.Bounds.Bottom) - Math.Max(from.Top, candidate.Bounds.Top))
            .FirstOrDefault();
    }

    private bool TransferRoam(long now, int width, int height, Forms.Screen? from)
    {
        var to = _roamDestination;
        _roamDestination = null;
        if (to is null || !Forms.Screen.AllScreens.Any(screen => screen.DeviceName == to.DeviceName) ||
            GetLane(to, width, height) is not int y) return false;
        var work = AsWorkArea(to.WorkingArea);
        int x = TaskbarLane.TransferEdgeX(work, width, _roamDirection, entering: true);
        var mouse = Forms.Cursor.Position;
        if (!InterestPlanner.ClearOfPointer(x, y, width, height, mouse.X, mouse.Y)) return false;
        if (from is not null && TaskbarLane.CanBridge(AsWorkArea(from.WorkingArea), work, _lane, y, _roamDirection))
        {
            _bridgeDestination = to;
            _bridgeEntryX = x;
            _moveUntil = now + 5500;
            return true;
        }
        MoveNative(x, y);
        return ContinueOnDestination(to, now, x, y, width);
    }

    private void AdvanceBridge(long now, System.Drawing.Rectangle rect)
    {
        var to = _bridgeDestination;
        if (to is null || now >= _moveUntil || rect.Y != _lane ||
            GetLane(to, rect.Width, rect.Height) != _lane)
        { EndRoam(now); return; }
        int x = RoamGeometry.Step(rect.X, _bridgeEntryX, 4);
        var mouse = Forms.Cursor.Position;
        if (!InterestPlanner.ClearOfPointer(x, _lane, rect.Width, rect.Height, mouse.X, mouse.Y))
        { EndRoam(now); return; }
        MoveNative(x, _lane);
        if (x == _bridgeEntryX && !ContinueOnDestination(to, now, x, _lane, rect.Width))
            EndRoam(now);
    }

    private bool ContinueOnDestination(Forms.Screen to, long now, int x, int y, int width)
    {
        _bridgeDestination = null;
        _roamsUntilSwitch = 4;
        string? proof = Environment.GetEnvironmentVariable("DOULONG_MONITOR_VERIFY");
        if (!string.IsNullOrWhiteSpace(proof) && TryGetPetRect(out var moved) &&
            Forms.Screen.FromRectangle(moved).DeviceName == to.DeviceName && moved.Y == y)
        {
            try { if (!File.Exists(proof)) File.WriteAllText(proof,
                $"pid={Environment.ProcessId}; detectedScreens={Forms.Screen.AllScreens.Length}; destination={to.DeviceName}; at={moved.X},{moved.Y},{moved.Width},{moved.Height}; footY={moved.Bottom}"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        var work = AsWorkArea(to.WorkingArea);
        int target = Math.Clamp(x + _roamDirection * 100, work.Left, work.Right - width);
        if (target == x) return false;
        _lane = y;
        _laneScreen = AsWorkArea(to.Bounds);
        _goalX = target;
        _moveUntil = now + 3000;
        string state = _roamDirection < 0 ? "left" : "right";
        if (_state != state) SetState(state, now);
        return true;
    }
    private void EndRoam(long now)
    {
        _goalX = null;
        _bridgeDestination = null;
        _roamDestination = null;
        _nextRoam = now + Random.Shared.Next(22000, 48001);
        if (_state != "idle") SetState("idle", now);
    }

    private void PlaceInitially()
    {
        if (!TryGetPetRect(out var rect)) return;
        var screen = Forms.Screen.FromPoint(Forms.Cursor.Position);
        AnchorToTaskbar(screen, screen.WorkingArea.Right - rect.Width - 22);
    }

    private void ClampToScreen()
    {
        if (!TryGetPetRect(out var rect)) return;
        AnchorToTaskbar(_dragScreen ?? Forms.Screen.FromRectangle(rect));
    }

    private static int? GetLane(Forms.Screen screen, int width, int height)
    {
        var bounds = AsWorkArea(screen.Bounds);
        return TaskbarLane.Top(bounds, AsWorkArea(screen.WorkingArea), FindBottomTaskbar(bounds), width, height);
    }

    private void AnchorToTaskbar(Forms.Screen screen, int? preferredX = null)
    {
        if (!TryGetPetRect(out var rect)) return;
        var area = AsWorkArea(screen.WorkingArea);
        if (GetLane(screen, rect.Width, rect.Height) is not int y) return;
        int x = Math.Clamp(preferredX ?? rect.X, area.Left, area.Right - rect.Width);
        if (x != rect.X || y != rect.Y) MoveNative(x, y);
        var path = Environment.GetEnvironmentVariable("DOULONG_ANCHOR_VERIFY");
        if (_anchorProbeRecorded || string.IsNullOrWhiteSpace(path) ||
            !TryGetPetRect(out var actual) || actual.X != x || actual.Y != y) return;
        try
        {
            File.WriteAllText(path, $"pid={Environment.ProcessId}; window={actual.X},{actual.Y},{actual.Width},{actual.Height}; footLane={y+rect.Height}; active={_state}");
            _anchorProbeRecorded = true;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }


    private static WorkArea AreaFor(System.Drawing.Rectangle rect)
    {
        var a = Forms.Screen.FromRectangle(rect).WorkingArea;
        return new WorkArea(a.Left, a.Top, a.Right, a.Bottom);
    }

    private static WorkArea AsWorkArea(System.Drawing.Rectangle r) => new(r.Left, r.Top, r.Right, r.Bottom);

    private static WorkArea? FindBottomTaskbar(WorkArea screen)
    {
        WorkArea? Read(IntPtr window)
        {
            if (window == IntPtr.Zero || !IsWindowVisible(window) || !GetWindowRect(window, out var r)) return null;
            var candidate = new WorkArea(r.Left, r.Top, r.Right, r.Bottom);
            return TaskbarLane.Top(screen, screen, candidate, 1, 1) != screen.Bottom - 1 ? candidate : null;
        }
        if (Read(FindWindow("Shell_TrayWnd", null)) is { } primary) return primary;
        for (IntPtr handle = IntPtr.Zero; (handle = FindWindowEx(IntPtr.Zero, handle, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero;)
            if (Read(handle) is { } secondary) return secondary;
        return null;
    }

    private void RecordLaneProbe(int oldX, int oldY)
    {
        var path = Environment.GetEnvironmentVariable("DOULONG_LANE_VERIFY");
        if (_laneProbeRecorded || string.IsNullOrWhiteSpace(path) ||
            !GetWindowRect(_handle, out var r) || r.Left == oldX || r.Top != oldY) return;
        _laneProbeRecorded = true;
        try { File.WriteAllText(path, $"pid={Environment.ProcessId}; previous={oldX},{oldY}; current={r.Left},{r.Top}; bottom={r.Bottom}; lane={_lane}; running={_state}"); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string className, string? title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string className, string? title);

    private void MoveNative(int x,int y)
    {
        SetWindowPos(_handle,IntPtr.Zero,x,y,0,0,0x0001 | 0x0004 | 0x0010);
        QueueBubblePosition();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { internal int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
}
