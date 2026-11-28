using System.Diagnostics;
using ChestCounter;

/// <summary>Small helpers of the counter: one instance at a time, low priority, opening a file or a page.</summary>
/// <remarks>Part of the counter of <see cref="Program"/> (top-level statements).</remarks>
partial class Program
{
    static bool AcquireInstance(Mutex m, TimeSpan wait)
    {
        try
        {
            return m.WaitOne(wait);
        }
        catch (AbandonedMutexException)
        {
            return true; // the previous instance was killed: it is ours now
        }
    }

    // Below-normal priority + Windows 11 "efficiency mode" (EcoQoS): the game always comes first.
    static void LowerPriority()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
        try { EcoQos.Enable(); } catch { }
    }
}
