using Yowl.Core.Engine;

namespace Yowl.Core.Triggers;

/// <summary>Reports the laptop lid opening and closing.</summary>
public interface ILidSwitch
{
    /// <summary>Whether this machine has a lid Windows reports on.</summary>
    bool IsAvailable { get; }

    /// <summary>The last reported position, or null before Windows has said.</summary>
    bool? IsOpen { get; }

    /// <summary>Replaces any existing handler. Called with true for open, false for closed.</summary>
    void Start(Action<bool> onChange);
    void Stop();
}

/// <summary>
/// Fires on the open-to-closed edge: someone shutting the laptop to carry it.
///
/// Only useful because the lid action is held at "Do nothing" while armed with
/// this on. Otherwise Windows starts sleeping as the lid closes and the siren
/// never gets to play.
/// </summary>
public sealed class LidTrigger(ILidSwitch lid, TimeSpan grace) : ITrigger
{
    public TriggerId Id => TriggerId.Lid;
    public string Identifier => Id.Value;
    public bool IsAvailable => lid.IsAvailable;

    /// <summary>
    /// Off unless asked for, as on the Mac. Closing your own laptop is an
    /// ordinary gesture, so this must be chosen rather than discovered by a
    /// maximum-volume siren.
    /// </summary>
    public bool IsEnabled { get; set; }

    public TimeSpan Grace { get; set; } = grace;

    private bool _wasOpen = true;
    private Action<TriggerId>? _onFire;

    /// <summary>A lid that is already shut has no edge left to watch for.</summary>
    public bool CanFireNow => lid.IsOpen != false;

    public void Start(Action<TriggerId> onFire)
    {
        _onFire = onFire;
        _wasOpen = lid.IsOpen ?? true;
        lid.Start(isOpen =>
        {
            var closed = _wasOpen && !isOpen;
            _wasOpen = isOpen;
            if (closed) _onFire?.Invoke(Id);
        });
    }

    public void Stop()
    {
        lid.Stop();
        _onFire = null;
    }
}
