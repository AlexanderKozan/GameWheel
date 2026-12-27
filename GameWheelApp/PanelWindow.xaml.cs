using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using GameWheel.Core;
using GameWheel.Windows;

namespace GameWheelApp;

public partial class PanelWindow : Window
{
    private readonly DispatcherTimer watch = new() { Interval = TimeSpan.FromMilliseconds(75) };
    private readonly Target target;
    private readonly OverlayMode mode;
    private readonly Diagnostics log;
    private readonly bool preview;
    private readonly PanelEvent origin;
    private readonly Action<PanelEvent, Tile?> completed;
    private nint handle;
    private bool finished;
    private bool ready;
    private readonly LayoutSettings settings;
    private readonly PanelViewModel viewModel;
    private readonly Stopwatch choiceTime = new();
    private Placement? placement;

    public PanelWindow(Profile profile, bool german, Target target, OverlayMode mode,
        Diagnostics log, PanelEvent origin, LayoutSettings settings, Action<PanelEvent, Tile?> completed)
    {
        this.target = target;
        this.mode = mode;
        this.log = log;
        this.origin = origin;
        preview = origin == PanelEvent.PreviewRequested;
        this.completed = completed;
        this.settings = settings;
        InitializeComponent();
        // Active overlays are independent foreground windows. Keep them
        // reachable through the taskbar and Windows accessibility tools.
        ShowInTaskbar = mode == OverlayMode.Active;
        DataContext = viewModel = new PanelViewModel(profile, german, Finish, preview, settings);
        viewModel.Navigated += () => DrawCommands(afterNavigation: true);
        SetAppearance();
        DrawCommands();
        watch.Tick += (_, _) =>
        {
            if (!OwnsFocus) Finish(null, PanelEvent.FocusLost);
        };
    }

    private const double Mid = 320;
    private double Inner => settings.WheelReach switch { Scale.Small => 78, Scale.Large => 112, _ => 94 };

    private void SetAppearance()
    {
        if (settings.HighContrast)
        {
            Resources["Surface"] = Brushes.Black;
            Resources["Ink"] = Brushes.Black;
            Resources["Normal"] = Brushes.White;
            Resources["Accent"] = Brushes.Yellow;
            Resources["Hover"] = Brushes.Cyan;
        }
        else if (settings.Background != OpacityLevel.Solid)
        {
            foreach (string name in new[] { "Surface", "Normal", "Accent" })
            {
                var brush = ((Brush)Resources[name]).Clone();
                brush.Opacity = settings.Background == OpacityLevel.Light ? 0.85 : 0.7;
                Resources[name] = brush;
            }
        }
        if (settings.Layout != CommandLayout.Wheel) return;
        GridPanel.Visibility = Visibility.Collapsed;
        Wheel.Visibility = Visibility.Visible;
        Surface.Width = Surface.Height = 2 * Mid;
        double radius = Inner - 5;
        Center.Width = Center.Height = 2 * radius;
        Center.Clip = new EllipseGeometry(new Point(radius, radius), radius, radius);
        Canvas.SetLeft(Center, Mid - radius);
        Canvas.SetTop(Center, Mid - radius);
        CancelText.MaxWidth = radius * 1.72;
    }

    private void DrawCommands(bool afterNavigation = false)
    {
        var commands = viewModel.Tiles;
        Tiles.Children.Clear();
        Sectors.Children.Clear();
        Tiles.Columns = commands.Length == 4 ? 2 : Math.Min(commands.Length, 3);
        for (int i = 0; i < commands.Length; i++)
        {
            var tile = commands[i];
            var button = new Button { Command = tile.Select };
            // A double click on a group must not activate a newly revealed command.
            if (afterNavigation)
                button.PreviewMouseLeftButtonDown += (_, e) => e.Handled = e.ClickCount > 1;
            AutomationProperties.SetName(button, $"{tile.Entry.Label} {tile.Entry.Hint}");
            if (tile.Entry.Kind == EntryKind.Back) button.Background = (Brush)Resources["Accent"];
            var caption = new ContentPresenter { Content = tile, ContentTemplate = (DataTemplate)Resources["Caption"] };
            if (settings.Layout == CommandLayout.Grid)
            {
                button.Content = caption;
                button.Margin = new Thickness(6);
                Tiles.Children.Add(button);
            }
            else
            {
                double sweep = Math.Tau / commands.Length;
                AddSector(button, caption, i * sweep, sweep / 2 - 0.014);
            }
        }
    }

    // A clipped button makes the entire wedge clickable. A hover never executes a command.
    private static Point Polar(double angle, double radius) =>
        new(Mid + Math.Sin(angle) * radius, Mid - Math.Cos(angle) * radius);

    private void AddSector(Button button, ContentPresenter caption, double angle, double half)
    {
        const double outer = Mid - 6;
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(Polar(angle - half, Inner), true, true);
            path.LineTo(Polar(angle - half, outer), true, false);
            path.ArcTo(Polar(angle + half, outer), new Size(outer, outer), 0, false, SweepDirection.Clockwise, true, false);
            path.LineTo(Polar(angle + half, Inner), true, false);
            path.ArcTo(Polar(angle - half, Inner), new Size(Inner, Inner), 0, false, SweepDirection.Counterclockwise, true, false);
        }
        shape.Freeze();
        button.Clip = shape;
        button.Width = button.Height = 2 * Mid;
        // ButtonBase captures the mouse on press. Reject a release outside its curved clip.
        button.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (shape.FillContains(e.GetPosition(button))) return;
            button.ReleaseMouseCapture();
            e.Handled = true;
        };
        var center = Polar(angle, 206);
        caption.Width = 158;
        caption.Height = 132;
        Canvas.SetLeft(caption, center.X - caption.Width / 2);
        Canvas.SetTop(caption, center.Y - caption.Height / 2);
        var canvas = new Canvas { Width = 2 * Mid, Height = 2 * Mid };
        canvas.Children.Add(caption);
        button.Content = canvas;
        Sectors.Children.Add(button);
    }

    private bool OwnsFocus => Desktop.OwnsFocus(target, handle, mode);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        handle = new WindowInteropHelper(this).Handle;
        log.Record(PanelEvent.PanelCreated);
        if (mode != OverlayMode.Active)
            HwndSource.FromHwnd(handle).AddHook(PreventActivation);
        placement = Desktop.Locate(target, mode, settings.Placement, log);
        if (placement is not { } area) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        double size = settings.PanelSize switch { Scale.Small => 0.8, Scale.Large => 1.25, _ => 1 };
        size = Math.Min(size, Math.Min(area.Width / dpi.DpiScaleX / Surface.Width,
            area.Height / dpi.DpiScaleY / Surface.Height));
        Width = Surface.Width * size;
        Height = Surface.Height * size;
        if (!Desktop.Position(handle, area))
            log.Record(PanelEvent.PositionFailed);
    }

    private static nint PreventActivation(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (message != 0x21) return 0;
        handled = true;
        return 3; // MA_NOACTIVATE
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (finished || ready) return;
        log.Record(PanelEvent.Rendered);
        if (!target.IsForeground)
        {
            Finish(null, PanelEvent.FocusLost);
            return;
        }
        if (placement is not { } area || !Desktop.Position(handle, area))
        {
            Finish(null, PanelEvent.PositionFailed);
            return;
        }
        log.Record(PanelEvent.Positioned);
        if (mode == OverlayMode.Active && target.IsForeground) Activate();
        if (!OwnsFocus)
        {
            Finish(null, mode == OverlayMode.Active ? PanelEvent.ActivationFailed : PanelEvent.FocusLost);
            return;
        }
        ready = true;
        choiceTime.Start();
        watch.Start();
    }

    public void Cancel() => Finish(null);
    private void Finish(Tile? tile) => Finish(tile, tile != null ? PanelEvent.Selected : PanelEvent.Cancelled);

    private void Finish(Tile? tile, PanelEvent reason)
    {
        if (finished) return;
        finished = true;
        watch.Stop();
        if (ready) log.ChoiceTime(settings.Layout, origin, reason, choiceTime.ElapsedMilliseconds);
        log.Record(reason);
        if (tile != null && !preview) log.Selected(tile);
        bool owned = ready && OwnsFocus;
        bool verified = owned && target.IsForeground;
        if (owned && mode == OverlayMode.Active)
        {
            verified = Desktop.Restore(target, handle);
            log.Record(verified ? PanelEvent.Restored : PanelEvent.RestoreFailed);
        }

        Close();
        var result = reason;
        if (OverlayPolicy.CanSubmit(preview, tile != null, owned, verified))
        {
            completed(PanelEvent.Selected, tile);
            return;
        }
        if (tile != null)
            result = preview ? PanelEvent.PreviewOnly : owned ? PanelEvent.RestoreFailed : PanelEvent.FocusLost;

        if (result != reason) log.Record(result);
        completed(result, null);
    }

    protected override void OnClosed(EventArgs e)
    {
        watch.Stop();
        log.Record(PanelEvent.Closed);
        if (!finished)
        {
            finished = true;
            completed(PanelEvent.Cancelled, null);
        }
        base.OnClosed(e);
    }
}
