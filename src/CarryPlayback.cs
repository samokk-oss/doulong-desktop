using System;

namespace Doulong;

internal static class CarryPlayback
{
    internal const int ReleaseMs=208;
    private static readonly int[] IdleSway={2,3,4,3};
    internal static int WhileHeld(long age)=>age<105?0:age<220?1:IdleSway[(int)((age-220)/159%IdleSway.Length)];
    internal static int WhileReleased(long age,int heldFrame)=>age<68?heldFrame:age<ReleaseMs?5:-1;
    // Native placement is still locked to the taskbar. Only the lifted artwork sits above that line.
    internal static double Lift(int frame,double elementHeight)
    {
        int px=frame switch {0=>5,1=>11,2 or 3 or 4=>16,5=>4,_=>0};
        return Math.Max(0,elementHeight)*px/208;
    }
}
