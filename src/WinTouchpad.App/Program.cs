using Microsoft.UI.Xaml;
using WinTouchpad.App.Localization;

namespace WinTouchpad.App;

public static class Program
{
    // Windows App SDK 1.7 — only for framework-dependent unpackaged runs (F5 / non-SC publish).
    // Self-contained publish must NOT call Bootstrap.Initialize; local CoreMessagingXP + Bootstrap = 0xc0000602.
    private const uint MajorMinorVersion = 0x00010007;

    internal static string[] Args { get; private set; } = Array.Empty<string>();

    [STAThread]
    private static void Main(string[] args)
    {
        Args = args ?? Array.Empty<string>();
        LogBoot("Program.Main enter");

        // Two instances would both register Raw Input for the same touchpad and inject mouse
        // input simultaneously: the pointer moves at double speed and LeftDown/LeftUp from the
        // two pipelines fight each other. Bail out of the second instance before any window,
        // tray icon or Raw Input registration exists. The mutex is released when this process
        // exits (abandoned-mutex recovery is automatic on the next start).
        try
        {
            var skip = false;
#if DEBUG
            // Diagnostics only: lets a debug build run beside the installed copy for UI tests.
            skip = Args.Any(a => string.Equals(a, "--allow-multi-instance", StringComparison.OrdinalIgnoreCase));
#endif
            if (!skip && !TryAcquireSingleInstance())
            {
                LogBoot("another instance already running; exiting");
                return;
            }
        }
        catch (Exception ex)
        {
            // Never block startup because of a mutex problem; worst case we are back to the
            // pre-fix behaviour of allowing a second instance.
            LogBoot("single-instance check failed: " + ex);
        }

        LocalizationBootstrap.ApplyFromOs();

#if WINDOWSAPPSDK_SELFCONTAINED
        LogBoot("skip Bootstrap (WindowsAppSDKSelfContained)");
#else
        try
        {
            Microsoft.Windows.ApplicationModel.DynamicDependency.Bootstrap.Initialize(MajorMinorVersion);
            LogBoot("Bootstrap.Initialize OK");
        }
        catch (Exception ex)
        {
            LogBoot("Bootstrap.Initialize FAIL: " + ex);
            throw;
        }
#endif

        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            var context = new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(
                Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
            System.Threading.SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });
    }

    /// <summary>Held for the process lifetime so a second instance can detect it.</summary>
    private static Mutex? _instanceMutex;

    private static bool TryAcquireSingleInstance()
    {
        // Local\ scope: per session is enough, and a second copy under a different user is a
        // separate desktop anyway.
        _instanceMutex = new Mutex(initiallyOwned: true, @"Local\WinPrecisionTouchpad.SingleInstance", out var createdNew);
        if (!createdNew)
        {
            _instanceMutex.Dispose();
            _instanceMutex = null;
        }

        return createdNew;
    }

    private static void LogBoot(string message)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WinPrecisionTouchpad");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "bootstrap.log"),
                $"[{DateTime.Now:HH:mm:ss.fff}] {message}{Environment.NewLine}");
        }
        catch
        {
            // ignore
        }
    }
}
