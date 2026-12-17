namespace Doulong;

internal static class DizzyPlayback
{
    internal const int LyingFrame=2, LieAt=320, RiseAt=1420, Duration=1915;

    internal static int FrameAt(long elapsed) => elapsed switch
    {
        <160 => 0,
        <LieAt => 1,
        <RiseAt => LyingFrame,
        <1595 => 3,
        <1755 => 4,
        <Duration => 5,
        _ => -1
    };
}
