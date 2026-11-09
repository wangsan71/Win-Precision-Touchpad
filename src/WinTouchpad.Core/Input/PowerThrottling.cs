using System.Runtime.InteropServices;

namespace WinTouchpad.Core.Input;

/// <summary>
/// Opts the process out of Windows "EcoQoS" execution-speed throttling.
/// <para>
/// Windows 11 puts background/tray processes into efficiency mode, which reduces CPU scheduling
/// priority and clock headroom. For a Raw Input → SendInput loop that shows up as laggy,
/// "not following the finger" dragging even when the machine is not power limited — raising
/// <see cref="System.Diagnostics.Process.PriorityClass"/> alone does not undo it.
/// </para>
/// Settings are advisory to the scheduler and are best-effort; failures are ignored.
/// </summary>
public static class PowerThrottling
{
    private const int ProcessPowerThrottling = 4;
    private const uint ProcessSetInformation = 0x0200;

    /// <summary>PROCESS_POWER_THROTTLING_EXECUTION_SPEED.</summary>
    private const uint ExecutionSpeed = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct POWER_THROTTLING_STATE
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetProcessInformation(
        IntPtr hProcess, int infoClass, ref POWER_THROTTLING_STATE info, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetCurrentProcess();

    /// <summary>
    /// Ask the scheduler not to throttle this process for execution speed. Safe to call more
    /// than once; Windows may re-apply EcoQoS, so call it again when a drag starts.
    /// </summary>
    public static bool DisableExecutionSpeedThrottling()
    {
        try
        {
            var state = new POWER_THROTTLING_STATE
            {
                Version = 1,
                ControlMask = ExecutionSpeed,
                StateMask = 0 // disabled
            };

            return SetProcessInformation(
                GetCurrentProcess(),
                ProcessPowerThrottling,
                ref state,
                Marshal.SizeOf<POWER_THROTTLING_STATE>());
        }
        catch
        {
            return false;
        }
    }
}
