namespace RamManager.Services;

/// <summary>
/// Service to trigger garbage collection on .NET processes
/// and aggressive memory trimming on non-.NET processes.
/// </summary>
public interface IGarbageCollectorService
{
    /// <summary>Returns true if the target process is a .NET (CoreCLR) process.</summary>
    bool IsDotNetProcess(int pid);

    /// <summary>
    /// Triggers GC on a .NET process via the diagnostics IPC pipe,
    /// or performs aggressive working-set trim on non-.NET processes.
    /// </summary>
    (bool Success, string Message) ForceGC(int pid);

    /// <summary>Runs ForceGC on multiple processes.</summary>
    List<(int Pid, bool Success, string Message)> ForceGCAll(IEnumerable<int> pids);
}
