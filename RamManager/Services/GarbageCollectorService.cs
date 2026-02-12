using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.IO;
using Microsoft.Diagnostics.NETCore.Client;
using RamManager.Native;

namespace RamManager.Services;

/// <summary>
/// Triggers GC on .NET processes via the diagnostics IPC protocol,
/// and performs aggressive working-set trim for non-.NET processes.
/// </summary>
public class GarbageCollectorService : IGarbageCollectorService
{
    /// <summary>
    /// Checks whether a process is a .NET (CoreCLR) process by looking
    /// for its diagnostic named pipe.
    /// </summary>
    public bool IsDotNetProcess(int pid)
    {
        try
        {
            // .NET processes expose a named pipe: \\.\pipe\dotnet-diagnostic-{pid}
            string pipeName = $"dotnet-diagnostic-{pid}";
            string pipePath = $@"\\.\pipe\{pipeName}";
            return File.Exists(pipePath) || PipeExists(pipeName);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Trigger GC on a single process.
    /// .NET processes → EventPipe GCHeapCollect; others → aggressive working-set trim.
    /// </summary>
    public (bool Success, string Message) ForceGC(int pid)
    {
        try
        {
            var process = Process.GetProcessById(pid);
            string name = process.ProcessName;

            if (IsDotNetProcess(pid))
            {
                return TriggerDotNetGC(pid, name);
            }
            else
            {
                return AggressiveTrim(pid, name);
            }
        }
        catch (ArgumentException)
        {
            return (false, $"Process {pid} no longer exists");
        }
        catch (Exception ex)
        {
            return (false, $"GC failed for process {pid}: {ex.Message}");
        }
    }

    /// <summary>Run ForceGC on multiple PIDs.</summary>
    public List<(int Pid, bool Success, string Message)> ForceGCAll(IEnumerable<int> pids)
    {
        var results = new List<(int, bool, string)>();
        foreach (int pid in pids)
        {
            var (success, msg) = ForceGC(pid);
            results.Add((pid, success, msg));
        }
        return results;
    }

    // ─── Private helpers ──────────────────────────────────────────

    /// <summary>
    /// Connects to the .NET diagnostic IPC pipe and creates an EventPipe session
    /// with the GCCollectKeyword (0x800000), which causes the CLR to execute a
    /// full blocking GC.
    /// </summary>
    private static (bool Success, string Message) TriggerDotNetGC(int pid, string name)
    {
        try
        {
            var client = new DiagnosticsClient(pid);

            // GCHeapCollect keyword = 0x800000
            // When an EventPipe session enables this keyword the runtime
            // performs a full blocking garbage collection.
            var providers = new List<EventPipeProvider>
            {
                new EventPipeProvider(
                    name: "Microsoft-Windows-DotNETRuntime",
                    eventLevel: EventLevel.Informational,
                    keywords: 0x800000) // GCHeapCollect
            };

            using var session = client.StartEventPipeSession(providers, requestRundown: false);

            // Allow a short window for the GC to execute, then stop.
            Task.Delay(1500).Wait();
            session.Stop();

            return (true, $"Triggered GC on .NET process '{name}' (PID {pid})");
        }
        catch (ServerNotAvailableException)
        {
            // Pipe exists but server refused — fall back to trim
            return AggressiveTrim(pid, name);
        }
        catch (Exception ex)
        {
            return (false, $"GC trigger failed for '{name}' (PID {pid}): {ex.Message}");
        }
    }

    /// <summary>
    /// Aggressive working-set trim for non-.NET or unreachable processes.
    /// Combines EmptyWorkingSet with SetProcessWorkingSetSize(-1,-1).
    /// </summary>
    private static (bool Success, string Message) AggressiveTrim(int pid, string name)
    {
        IntPtr hProcess = IntPtr.Zero;
        try
        {
            hProcess = NativeApi.OpenProcess(
                NativeApi.PROCESS_QUERY_INFORMATION | NativeApi.PROCESS_SET_QUOTA,
                false, pid);

            if (hProcess == IntPtr.Zero)
                return (false, $"Cannot open process '{name}' (PID {pid})");

            bool emptied = NativeApi.EmptyWorkingSet(hProcess);
            bool trimmed = NativeApi.SetProcessWorkingSetSize(
                hProcess, (IntPtr)(-1), (IntPtr)(-1));

            if (emptied || trimmed)
                return (true, $"Aggressive trim on '{name}' (PID {pid})");

            return (false, $"Working-set trim failed for '{name}' (PID {pid})");
        }
        finally
        {
            if (hProcess != IntPtr.Zero) NativeApi.CloseHandle(hProcess);
        }
    }

    /// <summary>
    /// Checks if a named pipe exists by scanning the pipes directory.
    /// More reliable than File.Exists on Windows for named pipes.
    /// </summary>
    private static bool PipeExists(string pipeName)
    {
        try
        {
            return Directory.GetFiles(@"\\.\pipe\", pipeName).Length > 0;
        }
        catch
        {
            return false;
        }
    }
}
