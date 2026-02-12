using System.ComponentModel;
using System.Diagnostics;
using RamManager.Models;
using RamManager.Native;

namespace RamManager.Services;

/// <summary>
/// Trims working sets of processes to free unused RAM.
/// </summary>
public class RamCleanerService : IRamCleanerService
{
    private readonly List<string> _log = new();

    public TrimResult TrimWorkingSet(int pid)
    {
        var result = new TrimResult { Pid = pid };

        try
        {
            using var proc = Process.GetProcessById(pid);
            result.ProcessName = proc.ProcessName;
            result.BeforeMB = proc.WorkingSet64 / (1024.0 * 1024.0);

            var hProcess = NativeApi.OpenProcess(
                NativeApi.PROCESS_QUERY_INFORMATION | NativeApi.PROCESS_SET_QUOTA,
                false,
                pid);

            if (hProcess == IntPtr.Zero)
            {
                result.Success = false;
                result.Error = $"Failed to open process (Error: {System.Runtime.InteropServices.Marshal.GetLastWin32Error()})";
                return result;
            }

            try
            {
                bool success = NativeApi.EmptyWorkingSet(hProcess);
                if (!success)
                {
                    result.Success = false;
                    result.Error = $"EmptyWorkingSet failed (Error: {System.Runtime.InteropServices.Marshal.GetLastWin32Error()})";
                    return result;
                }

                // Re-read after trim
                proc.Refresh();
                result.AfterMB = proc.WorkingSet64 / (1024.0 * 1024.0);
                result.Success = true;

                _log.Add($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Trimmed {result.ProcessName} (PID {pid}): {result.BeforeMB:F1} MB -> {result.AfterMB:F1} MB (saved {result.SavedMB:F1} MB)");
            }
            finally
            {
                NativeApi.CloseHandle(hProcess);
            }
        }
        catch (ArgumentException)
        {
            result.Success = false;
            result.Error = "Process not found";
        }
        catch (Win32Exception ex)
        {
            result.Success = false;
            result.Error = $"Access denied: {ex.Message}";
        }
        catch (InvalidOperationException)
        {
            result.Success = false;
            result.Error = "Process has exited";
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
        }

        return result;
    }

    public List<TrimResult> TrimAll(IEnumerable<int> pids, IEnumerable<string>? whitelist = null)
    {
        var whiteSet = whitelist != null
            ? new HashSet<string>(whitelist, StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var results = new List<TrimResult>();

        foreach (var pid in pids)
        {
            try
            {
                using var proc = Process.GetProcessById(pid);
                if (whiteSet.Contains(proc.ProcessName))
                    continue;
            }
            catch
            {
                continue;
            }

            results.Add(TrimWorkingSet(pid));
        }

        return results;
    }

    public IReadOnlyList<string> GetLog() => _log.AsReadOnly();
}
