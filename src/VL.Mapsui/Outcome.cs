namespace VL.Mapsui;

// The last two outputs of every node that can fail: Success and Error Message (the maintainer,
// 2026-12-09, replacing a Status string that read like a comment). vvvv's own pair, measured in its
// packs: CoreLib's Try... nodes output exactly `success` and `errorMessage`; in 498 shipped and
// community .vl files `Success` is an output 2984 times, `Error Message` 397, `Status` 119.
//
// An error is ONE short fact - what was not used, and the reason in a few words - never advice:
// the advice is in the pin's /// remarks and the help patch. Off is not a failure, and neither is
// nothing connected: there is nothing that failed. docs/PLAN-NODES.md, phase 4.
internal static class Outcome
{
    /// <summary>Success and Error Message from an error, null meaning none.</summary>
    internal static void Set(string? error, out bool success, out string errorMessage)
    {
        success = error is null;
        errorMessage = error ?? "";
    }

    /// <summary>"1 of 3 not drawn: why" - the shape of a partial failure, the same on every node.</summary>
    internal static string NotDrawn(int some, int all, string why)
        => some == all && all == 1 ? $"not drawn: {why}" : $"{some} of {all} not drawn: {why}";
}
