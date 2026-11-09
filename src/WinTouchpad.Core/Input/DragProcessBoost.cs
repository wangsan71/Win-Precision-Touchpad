using System.Diagnostics;

namespace WinTouchpad.Core.Input;

/// <summary>
/// Briefly raises process priority while three-finger dragging so the Raw Input → SendInput
/// path is less likely to stall under Windows power throttling (e.g. ≤20W laptop limits).
/// Restores the previous class on idle. Best-effort; failures are ignored.
/// </summary>
public static class DragProcessBoost
{
    private static readonly object Gate = new();
    private static ProcessPriorityClass? _previous;

    public static void SetDragging(bool dragging)
    {
        try
        {
            lock (Gate)
            {
                if (dragging)
                {
                    // Windows may re-apply EcoQoS to a background process at any time, which is
                    // what makes dragging lag even when the machine is not power limited.
                    // Re-assert the opt-out whenever a drag actually starts.
                    PowerThrottling.DisableExecutionSpeedThrottling();

                    if (_previous is not null)
                        return; // already boosted

                    var proc = Process.GetCurrentProcess();
                    _previous = proc.PriorityClass;
                    if (proc.PriorityClass is ProcessPriorityClass.Normal or ProcessPriorityClass.BelowNormal or ProcessPriorityClass.Idle)
                        proc.PriorityClass = ProcessPriorityClass.AboveNormal;
                }
                else
                {
                    if (_previous is not { } prev)
                        return; // not boosted

                    Process.GetCurrentProcess().PriorityClass = prev;
                    _previous = null;
                }
            }
        }
        catch
        {
            // Priority changes are optional; never break drag.
        }
    }
}
