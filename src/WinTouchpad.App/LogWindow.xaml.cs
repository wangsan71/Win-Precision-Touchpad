using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinTouchpad.App.Localization;
using WinTouchpad.Core.Logging;

namespace WinTouchpad.App;

public sealed partial class LogWindow : Window
{
    private readonly AppLogger _logger;
    private readonly Action<string> _handler;
    private readonly DispatcherQueue _dispatcher;

    public LogWindow(AppLogger logger)
    {
        _logger = logger;
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        InitializeComponent();
        Title = UiStrings.LogWindowTitle;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(900, 520));
        WindowChromeHelper.ApplyDarkTitleBar(this);

        foreach (var line in _logger.GetRecentLines())
        {
            _lines.Add(line);
            _text.AppendLine(line);
        }

        if (_text.Length > 0)
            LogTextBox.Text = _text.ToString();

        _handler = AppendLine;
        _logger.LineWritten += _handler;
        Closed += (_, _) => _logger.LineWritten -= _handler;
    }

    private const int MaxLines = 2000;

    private void AppendLine(string line)
    {
        if (!_dispatcher.HasThreadAccess)
        {
            _dispatcher.TryEnqueue(() => AppendLine(line));
            return;
        }

        // TextBox has no append API, and assigning Text resets the caret + scroll offset to the
        // top. Keep a line buffer, rebuild the string, and restore the view: pin to the newest
        // line only when the user was already at the bottom.
        var scroll = FindDescendant<ScrollViewer>(LogTextBox);
        var wasAtBottom = scroll is null ||
                          scroll.VerticalOffset >= scroll.ScrollableHeight - 4;

        _lines.Add(line);
        _text.AppendLine(line);

        if (_lines.Count > MaxLines)
        {
            _lines.RemoveRange(0, _lines.Count - MaxLines);
            _text.Clear();
            foreach (var kept in _lines)
                _text.AppendLine(kept);
        }

        LogTextBox.Text = _text.ToString();

        if (wasAtBottom)
            scroll?.ChangeView(null, scroll.ScrollableHeight, null, disableAnimation: true);
    }

    private static T? FindDescendant<T>(Microsoft.UI.Xaml.DependencyObject root) where T : class
    {
        var count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(root, i);
            if (child is T match)
                return match;
            if (FindDescendant<T>(child) is { } nested)
                return nested;
        }

        return null;
    }

    private readonly List<string> _lines = new();
    private readonly System.Text.StringBuilder _text = new();
}
