using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinTouchpad.App.Localization;
using WinTouchpad.Core.Settings;

namespace WinTouchpad.App;

public sealed partial class SettingsWindow : Window
{
    private readonly SettingsStore _store;
    private readonly Action<AppSettings> _applyLive;
    private readonly Func<string> _getExePath;
    private bool _suppress;

    public SettingsWindow(
        SettingsStore store,
        AppSettings current,
        Action<AppSettings> applyLive,
        Func<string> getExePath)
    {
        _store = store;
        _applyLive = applyLive;
        _getExePath = getExePath;

        InitializeComponent();
        ApplyLocalizedStrings();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(560, 720));
        WindowChromeHelper.ApplyDarkTitleBar(this);

        SensitivitySlider.ValueChanged += (_, _) =>
        {
            SensitivityValueText.Text = SensitivitySlider.Value.ToString("0.00");
            if (!_suppress) ApplyLiveFromUi();
        };
        EnableDragToggle.Toggled += (_, _) => { if (!_suppress) ApplyLiveFromUi(); };
        StartDistanceBox.ValueChanged += (_, _) => { if (!_suppress) ApplyLiveFromUi(); };
        NoCoalesceToggle.Toggled += (_, _) => { if (!_suppress) ApplyLiveFromUi(); };

        SaveButton.Click += (_, _) => Save();
        CloseButton.Click += (_, _) => Close();

        // WinUI 3 / Windows App SDK regression (microsoft-ui-xaml #10091, #10480): the mouse
        // wheel is ignored by ScrollViewer when the window is not treated as "active" — the
        // scrollbar and touchpad still work. The routed event is still raised, so subscribe with
        // handledEventsToo and scroll by hand when the framework did not move the viewport.
        SettingsScroll.AddHandler(
            UIElement.PointerWheelChangedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler(OnSettingsPointerWheelChanged),
            handledEventsToo: true);

        // WinUI 3 wheel routing is unreliable on affected runtimes. Fit the window to the page
        // so scrolling is not needed at all on ordinary screens; the handler above and the
        // scrollbar remain for small displays. Measure twice: the first pass runs before every
        // text block has finished wrapping.
        SettingsScroll.Loaded += (_, _) =>
        {
            FitWindowToContent();
            _ = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, async () =>
            {
                await Task.Delay(120);
                FitWindowToContent();
            });
        };

        SyncFrom(current);
    }

    /// <summary>Grow the window so the whole settings page fits, capped by the work area.</summary>
    private void FitWindowToContent()
    {
        // Never shrink; only grow. This runs twice (once at Loaded, once after text has had a
        // chance to wrap), and only the later, larger extent takes effect.

        try
        {
            var extent = SettingsScroll.ExtentHeight;
            var viewport = SettingsScroll.ViewportHeight;
            if (extent <= 0 || viewport <= 0)
                return;

            var chrome = AppWindow.Size.Height - (int)Math.Ceiling(viewport);
            var workArea = Microsoft.UI.Windowing.DisplayArea
                .GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest)
                .WorkArea;
            var maxHeight = workArea.Height - 16;
            var desired = (int)Math.Ceiling(extent) + Math.Max(chrome, 0) + 8;
            var height = Math.Clamp(desired, AppWindow.Size.Height, maxHeight);
            if (height > AppWindow.Size.Height)
            {
                AppWindow.Resize(new Windows.Graphics.SizeInt32(AppWindow.Size.Width, height));

                // Keep the taller window inside the work area: growing downward from the
                // default position would push the Save/Close buttons below the screen.
                var workY = workArea.Y;
                var workBottom = workArea.Y + workArea.Height;
                var y = AppWindow.Position.Y;
                var overflow = (y + height) - (workBottom - 8);
                if (overflow > 0)
                    AppWindow.Move(new Windows.Graphics.PointInt32(AppWindow.Position.X, Math.Max(workY + 8, y - overflow)));
            }
        }
        catch
        {
            // Keep the fixed 560x720 layout if measuring fails.
        }
    }

    /// <summary>
    /// Fallback for the WinUI 3 mouse-wheel regression: scrolls the page by hand only when the
    /// framework left the viewport where it was. On a fixed runtime this never activates.
    /// </summary>
    private bool _wheelFallbackActive;
    private int _wheelCheckId;

    private void OnSettingsPointerWheelChanged(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        var delta = e.GetCurrentPoint(SettingsScroll).Properties.MouseWheelDelta;
        if (delta == 0)
            return; // touchpad panning goes through manipulation and already works

        if (_wheelFallbackActive)
        {
            ScrollByWheel(delta);
            e.Handled = true;
            return;
        }

        // At an edge nothing can move in that direction, so a non-moving viewport is not
        // evidence of the regression. Prevents double-scrolling on a fixed runtime.
        if ((delta > 0 && SettingsScroll.VerticalOffset <= 0.5) ||
            (delta < 0 && SettingsScroll.VerticalOffset >= SettingsScroll.ScrollableHeight - 0.5))
        {
            return;
        }

        // Let the framework try first; if the viewport has not moved shortly after, take over.
        // Registering this handler is also what makes the runtime deliver the wheel at all in
        // the affected versions, so the native path usually already did the scrolling.
        var checkId = ++_wheelCheckId;
        var offsetAtEvent = SettingsScroll.VerticalOffset;
        _ = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, async () =>
        {
            await Task.Delay(150);
            if (checkId != _wheelCheckId)
                return; // a newer wheel event is already being checked
            if (Math.Abs(SettingsScroll.VerticalOffset - offsetAtEvent) > 0.5)
                return; // framework scrolled natively

            _wheelFallbackActive = true;
            ScrollByWheel(delta);
        });
    }

    private void ScrollByWheel(int delta)
    {
        const double PixelsPerNotch = 50;
        var current = SettingsScroll.VerticalOffset;
        var target = Math.Clamp(current - delta / 120.0 * PixelsPerNotch, 0, SettingsScroll.ScrollableHeight);
        if (Math.Abs(target - current) < 0.5)
            return;

        SettingsScroll.ChangeView(null, target, null, disableAnimation: true);
    }

    private void ApplyLocalizedStrings()
    {
        Title = UiStrings.SettingsWindowTitle;
        HeadingText.Text = UiStrings.SettingsHeading;
        IntroText.Text = UiStrings.SettingsIntro;
        SectionDragText.Text = UiStrings.SectionDrag;
        EnableDragToggle.Header = UiStrings.EnableThreeFingerDrag;
        EnableDragToggle.OnContent = UiStrings.ToggleOn;
        EnableDragToggle.OffContent = UiStrings.ToggleOff;
        SystemGestureHintText.Text = UiStrings.SystemGestureHint;
        SensitivityLabel.Text = UiStrings.Sensitivity;
        SensitivityHintText.Text = UiStrings.SensitivityHint;
        StartDistanceLabel.Text = UiStrings.StartDistance;
        StartDistanceHintText.Text = UiStrings.StartDistanceHint;
        NoCoalesceToggle.Header = UiStrings.NoCoalesce;
        NoCoalesceToggle.OnContent = UiStrings.ToggleOn;
        NoCoalesceToggle.OffContent = UiStrings.ToggleOff;
        NoCoalesceHintText.Text = UiStrings.NoCoalesceHint;
        SectionStartupText.Text = UiStrings.SectionStartup;
        StartWithWindowsToggle.Header = UiStrings.StartWithWindows;
        StartWithWindowsToggle.OnContent = UiStrings.ToggleOn;
        StartWithWindowsToggle.OffContent = UiStrings.ToggleOff;
        SectionAboutText.Text = UiStrings.SectionAbout;
        CloseButton.Content = UiStrings.Close;
        SaveButton.Content = UiStrings.Save;
    }

    public void SyncFrom(AppSettings settings)
    {
        _suppress = true;
        try
        {
            EnableDragToggle.IsOn = settings.DragEnabled;
            SensitivitySlider.Value = settings.Sensitivity;
            SensitivityValueText.Text = settings.Sensitivity.ToString("0.00");
            StartDistanceBox.Value = settings.StartDistanceThreshold;
            NoCoalesceToggle.IsOn = settings.MouseMoveNoCoalesce;
            StartWithWindowsToggle.IsOn = settings.StartWithWindows;
            PathHintText.Text = string.Format(
                UiStrings.Culture,
                UiStrings.PathHintFormat,
                _store.FilePath,
                _getExePath(),
                AutostartHelper.RegistryKeyPath,
                AutostartHelper.RegistryValueName);
            StatusText.Text = string.Empty;
        }
        finally
        {
            _suppress = false;
        }
    }

    private AppSettings ReadUi()
    {
        var s = new AppSettings
        {
            DragEnabled = EnableDragToggle.IsOn,
            Sensitivity = (float)SensitivitySlider.Value,
            StartDistanceThreshold = (float)(double.IsNaN(StartDistanceBox.Value) ? 12 : StartDistanceBox.Value),
            MouseMoveNoCoalesce = NoCoalesceToggle.IsOn,
            StartWithWindows = StartWithWindowsToggle.IsOn
        };
        s.Clamp();
        return s;
    }

    private void ApplyLiveFromUi() => _applyLive(ReadUi());

    private void Save()
    {
        var settings = ReadUi();
        try
        {
            _store.Save(settings);
            AutostartHelper.SetEnabled(settings.StartWithWindows, _getExePath());
            _applyLive(settings);
            StatusText.Text = string.Format(UiStrings.Culture, UiStrings.SavedStatusFormat, DateTime.Now);
        }
        catch (Exception ex)
        {
            StatusText.Text = string.Format(UiStrings.Culture, UiStrings.SaveFailedFormat, ex.Message);
        }
    }
}
