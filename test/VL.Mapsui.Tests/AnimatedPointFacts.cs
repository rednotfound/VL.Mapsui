using System.Linq;
using System.Threading;
using Mapsui;
using Mapsui.Layers;
using Mapsui.Layers.AnimatedLayers;
using Mapsui.Providers;
using Xunit;

namespace VL.Mapsui.Tests;

// What Mapsui 4.1.9's AnimatedPointLayer does, measured before any node wraps it (PLAN-NODES 2.12).
// Read from the decompiled source first (AnimatedPointLayer, AnimatedPointFeature), then each claim
// below is run, because reading has been wrong here before.

/// <summary>
/// Mapsui's AnimatedPointLayer, as the library behaves without any of our code.
/// </summary>
public class AnimatedPointFacts
{
    // Durations are long (10 s) wherever a test needs the move still running after a Sleep: a busy
    // machine (vvvv open beside the test run) once stretched a 50 ms sleep past a 200 ms duration.
    static AnimatedPointLayer Layer(int durationMs = 1000)
        => new(new MemoryProvider()) { AnimationDuration = durationMs };

    static PointFeature P(object id, double x, double y)
    {
        var f = new PointFeature(x, y);
        f["ID"] = id;
        return f;
    }

    static MPoint Only(AnimatedPointLayer layer)
        => ((PointFeature)layer.GetFeatures(new MRect(-1e9, -1e9, 1e9, 1e9), 1).Single()).Point;

    [Fact]
    public void A_retarget_moves_the_point_in_between_while_frames_run()
    {
        var layer = Layer(10_000);
        layer.SetAnimationTarget(new[] { P(1, 0, 0) });
        layer.SetAnimationTarget(new[] { P(1, 1000, 0) });

        Thread.Sleep(50);
        Assert.True(layer.UpdateAnimations());
        var x = Only(layer).X;
        Assert.InRange(x, 1, 999);
    }

    [Fact]
    public void A_point_not_updated_within_the_duration_never_arrives()
    {
        // The defect that rules out wrapping the layer as it is: progress >= 1 returns before the
        // position is written, so a map not drawn for one duration (Enabled off, window hidden, a
        // long frame) leaves the point at the start of its move, for good.
        var layer = Layer(20);
        layer.SetAnimationTarget(new[] { P(1, 0, 0) });
        layer.SetAnimationTarget(new[] { P(1, 1000, 0) });

        Thread.Sleep(100);
        Assert.False(layer.UpdateAnimations());
        Assert.Equal(0, Only(layer).X);
    }

    [Fact]
    public void A_move_beyond_the_distance_threshold_stays_where_it_was()
    {
        // DistanceThreshold reads as "jump instead of animating", and does "do not move".
        var layer = Layer(10_000);
        layer.DistanceThreshold = 100;
        layer.SetAnimationTarget(new[] { P(1, 0, 0) });
        layer.SetAnimationTarget(new[] { P(1, 1000, 0) });

        Thread.Sleep(50);
        layer.UpdateAnimations();
        Assert.Equal(0, Only(layer).X);
    }

    [Fact]
    public void A_retarget_mid_move_starts_from_the_old_target_not_from_where_the_point_is()
    {
        var layer = Layer(10_000);
        layer.SetAnimationTarget(new[] { P(1, 0, 0) });
        layer.SetAnimationTarget(new[] { P(1, 1000, 0) });   // on its way to 1000, near 0 now
        Thread.Sleep(30);
        layer.UpdateAnimations();
        Assert.InRange(Only(layer).X, 0, 100);

        layer.SetAnimationTarget(new[] { P(1, 1000, 500) });
        Assert.Equal(1000, Only(layer).X);                   // jumped to the old target
    }

    [Fact]
    public void A_point_missing_from_the_targets_is_never_removed()
    {
        var layer = Layer();
        layer.SetAnimationTarget(new[] { P(1, 0, 0), P(2, 10, 10) });
        layer.SetAnimationTarget(new[] { P(1, 5, 5) });

        Assert.Equal(2, layer.GetFeatures(new MRect(-1e9, -1e9, 1e9, 1e9), 1).Count());
    }

    [Fact]
    public void Points_without_an_id_pile_up_one_per_update()
    {
        var layer = Layer();
        for (var i = 0; i < 10; i++)
            layer.SetAnimationTarget(new[] { new PointFeature(i, i) });

        Assert.Equal(10, layer.GetFeatures(new MRect(-1e9, -1e9, 1e9, 1e9), 1).Count());
    }
}
