using System;

namespace Doulong;

internal static class ReplyTiming
{
    internal const int IdlePollMs=2600,ActivePollMs=1050,FastWindowMs=23000;
    internal static int ReceiptDelay(long elapsed)=>elapsed<12000?750:elapsed<42000?1450:2500;
    internal static int SyncRetry(int failures)=>failures switch { <=1=>2400,2=>5000,3=>9000,_=>15000 };
}
