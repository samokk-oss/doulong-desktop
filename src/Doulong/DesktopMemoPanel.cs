using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Doulong;

internal sealed partial class DesktopMemoPanel
{
    private sealed record Note(Guid Id, string Title, string Body, DateTimeOffset Updated);
    private sealed class Saved
    {
        public Dictionary<Guid, DateOnly> Done { get; set; } = new();
        public double? Left { get; set; }
        public double? Top { get; set; }
    }
    private readonly string memoPath, statePath;
    private readonly Action<bool> openNotebook;
    private readonly Func<DateOnly> localDay;
    private readonly Window window;
    private readonly StackPanel rows = new();
    private readonly TextBlock status;
    private readonly ScrollViewer scroll;
    private readonly DispatcherTimer timer;
    private Saved state = new();
    private List<Note> notes = new();
    private (long Length, DateTime Modified)? fingerprint;
    private DateOnly renderedDay;
    private bool loaded, drawing, stateReadable = true, preview;
    private bool notesReadable = true;
    private static readonly Brush Ink = ColorBrush("#5B3E78"), Muted = ColorBrush("#816A96"),
        Rule = ColorBrush("#DDCAF1"), Paper = ColorBrush("#FFFAEF"), Lavender = ColorBrush("#EEE2FA"),
        Pink = ColorBrush("#F6E1F4"), White = ColorBrush("#FFFEFC");
    private static Brush ColorBrush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
    public static void Attach(Window pet, string memoPath, Action<bool> openNotebook)
    {
        var panel = new DesktopMemoPanel(memoPath, openNotebook, () => DateOnly.FromDateTime(DateTime.Today));
        pet.Loaded += (_, _) => panel.Start();
        pet.Closed += (_, _) => { panel.timer.Stop(); panel.window.Close(); };
        if (pet.IsLoaded) panel.Start();
    }
    private DesktopMemoPanel(string memoPath, Action<bool> openNotebook, Func<DateOnly> localDay)
    {
        this.memoPath = memoPath;
        statePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(memoPath)!, "memo-desktop.v1.json");
        this.openNotebook = openNotebook;
        this.localDay = localDay;
        try
        {
            ReadFile<Saved>(statePath, 2_000_000, out var save);
            if (save != null) state = save;
            if (state.Done is null) { state = new(); stateReadable = false; }
        }
        catch (Exception ex) when (IoIssue(ex)) { stateReadable = false; }

        window = new Window
        {
            Title = "豆龙备忘录", Width = 306, SizeToContent = SizeToContent.Height,
            AllowsTransparency = true, WindowStyle = WindowStyle.None, Background = Brushes.Transparent,
            ShowInTaskbar = false, ShowActivated = false, Topmost = true, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.Manual, UseLayoutRounding = true, SnapsToDevicePixels = true,
            FontFamily = new FontFamily("Microsoft YaHei UI")
        };
        var surface = new Border
        {
            Margin = new Thickness(9), CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(1.5),
            BorderBrush = Rule, Background = Paper,
            Effect = new DropShadowEffect { Color = Color.FromRgb(109, 80, 146), BlurRadius = 15, ShadowDepth = 2, Opacity = .22 }
        };
        window.Content = surface;
        var layout = new StackPanel { Margin = new Thickness(11, 10, 11, 10) };
        surface.Child = layout;
        var header = new Grid { Cursor = Cursors.SizeAll, Background = Brushes.Transparent };
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = Label("豆龙备忘录", 17, Ink);
        title.FontWeight = FontWeights.SemiBold;
        title.Margin = new Thickness(5, 3, 0, 7);
        header.Children.Add(title);
        var open = new Button { Content = "手账 ↗", Padding = new Thickness(10, 4, 10, 4), FocusVisualStyle = null,
            Foreground = Ink, Background = Lavender, BorderBrush = Rule, FontSize = 12, Cursor = Cursors.Hand,
            Template = RoundedButton() };
        Grid.SetColumn(open, 1); header.Children.Add(open);
        AutomationProperties.SetName(open, "打开手账备忘录");
        open.Click += (_, _) => this.openNotebook(true);
        header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState != MouseButtonState.Pressed || preview) return;
            try { window.DragMove(); Clamp(); SavePosition(); } catch (InvalidOperationException) { }
        };
        layout.Children.Add(header);
        layout.Children.Add(new Border { Height = 1, Background = Rule, Margin = new Thickness(2, 5, 2, 5) });
        scroll = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, CanContentScroll = false, MaxHeight = 308 };
        scroll.Resources[typeof(ScrollBar)] = CandyScrollBar();
        layout.Children.Add(scroll);
        status = Label("", 11, Muted);
        status.TextWrapping = TextWrapping.Wrap;
        status.Margin = new Thickness(4, 5, 4, 0);
        status.Visibility = Visibility.Collapsed;
        layout.Children.Add(status);
        var work = SystemParameters.WorkArea;
        window.Left = state.Left ?? work.Right - window.Width - 18;
        window.Top = state.Top ?? work.Top + 32;
        window.SizeChanged += (_, _) => { if (window.IsVisible) Clamp(); };
        timer = new DispatcherTimer(DispatcherPriority.Background, window.Dispatcher) { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) => Refresh();
    }

    private static TextBlock Label(string text, double size, Brush foreground) =>
        new() { Text = text, FontSize = size, Foreground = foreground, VerticalAlignment = VerticalAlignment.Center };

    private static ControlTemplate RoundedButton()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
        var body = new FrameworkElementFactory(typeof(ContentPresenter));
        body.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        body.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        body.SetBinding(FrameworkElement.MarginProperty, new System.Windows.Data.Binding("Padding"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
        border.AppendChild(body);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Control.BackgroundProperty, Pink));
        template.Triggers.Add(hover);
        var focus = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focus.Setters.Add(new Setter(Control.BorderBrushProperty, Ink));
        template.Triggers.Add(focus);
        return template;
    }
    private static Style CandyScrollBar()
    {
        const string templateMarkup = """
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         TargetType="{x:Type ScrollBar}">
          <Border Background="#EEE2FA" CornerRadius="4">
            <Track x:Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical"
                   Minimum="{TemplateBinding Minimum}" Maximum="{TemplateBinding Maximum}"
                   ViewportSize="{TemplateBinding ViewportSize}"
                   Value="{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}">
              <Track.DecreaseRepeatButton>
                <RepeatButton Opacity="0" Focusable="False" Command="ScrollBar.PageUpCommand"/>
              </Track.DecreaseRepeatButton>
              <Track.Thumb>
                <Thumb MinHeight="18">
                  <Thumb.Template>
                    <ControlTemplate TargetType="{x:Type Thumb}">
                      <Border Background="#B89AD9" BorderBrush="#DDCAF1" BorderThickness="1" CornerRadius="4"/>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
              <Track.IncreaseRepeatButton>
                <RepeatButton Opacity="0" Focusable="False" Command="ScrollBar.PageDownCommand"/>
              </Track.IncreaseRepeatButton>
            </Track>
          </Border>
        </ControlTemplate>
        """;
        var style = new Style(typeof(ScrollBar));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, 8d));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(4,2,0,2)));
        style.Setters.Add(new Setter(Control.TemplateProperty, System.Windows.Markup.XamlReader.Parse(templateMarkup)));
        return style;
    }

    private void Start()
    {
        if (timer.IsEnabled) return;
        Refresh(force: true);
        timer.Start();
    }
    private void Clamp()
    {
        var work = SystemParameters.WorkArea;
        double h = Math.Max(44, window.ActualHeight);
        // Keep the header reachable. The virtual bounds preserve positions on a second monitor.
        double x = SystemParameters.VirtualScreenLeft, y = SystemParameters.VirtualScreenTop;
        double w = SystemParameters.VirtualScreenWidth, fullH = SystemParameters.VirtualScreenHeight;
        double right = w > 0 ? x + w : work.Right, bottom = fullH > 0 ? y + fullH : work.Bottom;
        window.Left = Math.Clamp(double.IsFinite(window.Left) ? window.Left : work.Right - window.Width,
            x, Math.Max(x, right - window.Width));
        window.Top = Math.Clamp(double.IsFinite(window.Top) ? window.Top : work.Top + 32,
            y, Math.Max(y, bottom - h));
    }
    private void SavePosition()
    {
        if (!stateReadable) return;
        var next = new Saved { Done = state.Done, Left = window.Left, Top = window.Top };
        if (TrySave(next)) state = next;
    }
    private static bool IoIssue(Exception e) => e is IOException or UnauthorizedAccessException or JsonException;
    private static void ReadFile<T>(string path, long limit, out T? value)
    {
        value = default;
        var info = new FileInfo(path);
        if (!info.Exists) return;
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 || info.Length > limit) throw new IOException();
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (file.Length > limit) throw new IOException();
        value = JsonSerializer.Deserialize<T>(file) ?? throw new JsonException();
    }
    private bool TrySave(Saved next)
    {
        if (!stateReadable) return false;
        string temp = statePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(statePath)!);
            if (File.Exists(statePath) && (File.GetAttributes(statePath) & FileAttributes.ReparsePoint) != 0) return false;
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, next);
                file.Flush(flushToDisk: true);
            }
            File.Move(temp, statePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (IoIssue(ex)) { return false; }
        finally { try { File.Delete(temp); } catch (Exception ex) when (IoIssue(ex)) { } }
    }
    private void Refresh(bool force = false)
    {
        var day = localDay();
        try
        {
            var file = new FileInfo(memoPath);
            (long, DateTime)? stamp = file.Exists ? (file.Length, file.LastWriteTimeUtc) : null;
            if (force || !loaded || !notesReadable || stamp != fingerprint)
            {
                ReadFile<List<Note>>(memoPath, 32_000_000, out var list);
                if (list != null && list.Any(n => n is null || n.Id == Guid.Empty || n.Title is null || n.Body is null))
                    throw new JsonException();
                notes = list ?? new();
                loaded = true;
                notesReadable = true;
                fingerprint = stamp;
                force = true;
            }
        }
        catch (Exception ex) when (IoIssue(ex))
        {
            notesReadable = false;
            // Retain last good rows instead of pretending a transient write deleted them.
            if (!loaded) return;
        }
        if (force || renderedDay != day) Draw(day);
    }
    private void Draw(DateOnly day)
    {
        renderedDay = day;
        drawing = true;
        try
        {
            var offset = scroll.VerticalOffset;
            rows.Children.Clear();
            foreach (var n in notes.OrderByDescending(n => n.Updated))
            {
                bool completed = state.Done.TryGetValue(n.Id, out var completedOn);
                if (completed && completedOn < day) continue;
                rows.Children.Add(BuildRow(n, completed));
            }
            scroll.ScrollToVerticalOffset(offset);
            if (preview) return;
            if (rows.Children.Count == 0)
            {
                if (window.IsVisible) window.Hide();
            }
            else if (!window.IsVisible)
            {
                Clamp();
                window.Show();
            }
        }
        finally { drawing = false; }
    }
    private FrameworkElement BuildRow(Note note, bool done)
    {
        string title = string.IsNullOrWhiteSpace(note.Title) ? "未命名备忘" : note.Title.Trim();
        var row = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(8,7,9,7),
            Background = done ? Lavender : White, BorderBrush = Rule, BorderThickness = new Thickness(1),
            Margin = new Thickness(1,3,1,3) };
        var check = new CheckBox { Tag = note.Id, IsChecked = done, IsEnabled = stateReadable,
            Foreground = Ink, Cursor = Cursors.Hand, VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, FocusVisualStyle = null,
            Template = CheckTemplate(),
            ToolTip = stateReadable ? "点一下标记完成，再点一下取消" : "暂时不能更新完成状态" };
        AutomationProperties.SetName(check, title);
        var copy = new StackPanel();
        var label = Label(title, 13, done ? Muted : Ink);
        label.FontWeight = FontWeights.Medium;
        label.TextWrapping = TextWrapping.Wrap;
        label.MaxHeight = 38;
        if (done) label.TextDecorations = TextDecorations.Strikethrough;
        copy.Children.Add(label);
        string body = note.Body.Trim();
        if (body.Length > 0 && !StringComparer.Ordinal.Equals(body, title))
        {
            var excerpt = Label(body.Replace("\r", "").Replace('\n', ' '), 11, Muted);
            excerpt.TextTrimming = TextTrimming.CharacterEllipsis;
            excerpt.Margin = new Thickness(0, 3, 0, 0);
            copy.Children.Add(excerpt);
        }
        if (done) copy.Opacity = .80;
        check.Content = copy;
        check.Click += (_, _) => Toggle(note.Id, check.IsChecked == true);
        row.Child = check;
        return row;
    }
    private void Toggle(Guid id, bool turnOn)
    {
        if (drawing) return;
        var day = localDay();
        if (state.Done.TryGetValue(id, out var yesterday) && yesterday < day)
        {
            Draw(day); return;
        }
        var next = new Saved { Done = new(state.Done), Left = state.Left, Top = state.Top };
        if (turnOn) next.Done[id] = day; else next.Done.Remove(id);
        bool ok = TrySave(next);
        if (ok) state = next;
        status.Text = ok ? "" : "完成状态没能保存，再试一次吧。";
        status.Visibility = ok ? Visibility.Collapsed : Visibility.Visible;
        Draw(day);
        var replacement = rows.Children.OfType<Border>().Select(r => r.Child).OfType<CheckBox>()
            .FirstOrDefault(c => Equals(c.Tag,id));
        if (window.IsActive && replacement is not null) replacement.Focus();
    }
    private static ControlTemplate CheckTemplate()
    {
        var wrap = new FrameworkElementFactory(typeof(DockPanel));
        var box = new FrameworkElementFactory(typeof(Border), "TickBox");
        box.SetValue(DockPanel.DockProperty, Dock.Left);
        box.SetValue(FrameworkElement.WidthProperty, 22d);
        box.SetValue(FrameworkElement.HeightProperty, 22d);
        box.SetValue(FrameworkElement.MarginProperty, new Thickness(0,0,8,0));
        box.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        box.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
        box.SetValue(Border.BorderThicknessProperty, new Thickness(1.3));
        box.SetValue(Border.BorderBrushProperty, ColorBrush("#BAA2D7"));
        box.SetValue(Border.BackgroundProperty, White);
        var tick = new FrameworkElementFactory(typeof(TextBlock), "TickMark");
        tick.SetValue(TextBlock.TextProperty, "✓"); tick.SetValue(TextBlock.FontSizeProperty, 15d);
        tick.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        tick.SetValue(TextBlock.ForegroundProperty, Ink);
        tick.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        tick.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        tick.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        box.AppendChild(tick);
        wrap.AppendChild(box);
        var contents = new FrameworkElementFactory(typeof(ContentPresenter));
        contents.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        wrap.AppendChild(contents);
        var template = new ControlTemplate(typeof(CheckBox)) { VisualTree = wrap };
        var checkedState = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        checkedState.Setters.Add(new Setter(Border.BackgroundProperty, Pink, "TickBox"));
        checkedState.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "TickMark"));
        template.Triggers.Add(checkedState);
        var focus = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focus.Setters.Add(new Setter(Border.BorderBrushProperty, Ink, "TickBox"));
        template.Triggers.Add(focus);
        return template;
    }
}
