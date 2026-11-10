namespace WinTouchpad.Core.Input;

/// <summary>
/// Abstraction over mouse injection so DragEngine can be unit-tested without SendInput.
/// </summary>
public interface IMouseInjector
{
    /// <summary>
    /// When false, consecutive moves may be coalesced by Windows (MOUSEEVENTF_MOVE_NOCOALESCE off).
    /// Exposed as a setting so the drag path can be A/B compared on real hardware.
    /// </summary>
    bool NoCoalesce { get; set; }

    void LeftDown();
    void LeftUp();
    /// <summary>Relative cursor move in screen pixels (sub-pixel residuals may be kept by the implementation).</summary>
    void MoveRelative(float dx, float dy);
}