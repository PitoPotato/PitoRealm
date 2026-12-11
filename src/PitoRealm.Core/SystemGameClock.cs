using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PitoRealm.Core;

public sealed partial class SystemGameClock : IGameClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public TimeSpan AwakeTime
    {
        get
        {
            if (!OperatingSystem.IsWindows())
                return Stopwatch.GetElapsedTime(0);

            if (!QueryUnbiasedInterruptTime(out ulong ticks))
                throw new InvalidOperationException("Windows could not read CPU-awake time.");
            return TimeSpan.FromTicks(checked((long)ticks));
        }
    }

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryUnbiasedInterruptTime(out ulong unbiasedTime);
}
