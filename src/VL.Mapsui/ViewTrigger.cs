using Mapsui;

namespace VL.Mapsui;

// The rising edge of a Navigate node's Trigger, held until the map has its first view.
//
// Found in vvvv on 2026-12-05: a Bang that fires on the first frame (a patch that sets its view
// when it opens) moved nothing. The map applies its Initial pins through Map.Home the first time it
// is drawn with a size (MapsuiLayer.Render), and that overwrote whatever a node had done before -
// the static CenterOn had hidden this by applying every frame. So an edge that arrives before Home
// stays pending and is acted on in the first Update after it. Ordering, not a delay: nothing waits
// on a clock, and an edge after the first view acts on that same frame, as before.

/// <summary>
/// One Trigger's rising edges, each acted on once the map has been given its first view.
/// </summary>
internal sealed class ViewTrigger
{
    bool _was;
    bool _pending;

    /// <summary>True on the frame the action should run.</summary>
    public bool Fire(Map? map, bool trigger)
    {
        if (trigger && !_was) _pending = true;
        _was = trigger;

        if (!_pending || map is null || !map.HomeIsCalledOnce) return false;
        _pending = false;
        return true;
    }
}
