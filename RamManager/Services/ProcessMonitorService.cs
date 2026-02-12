using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using RamManager.Models;

namespace RamManager.Services;

/// <summary>
/// Enumerates running processes and calculates CPU usage via dual-snapshot approach.
/// </summary>
public class ProcessMonitorService : IProcessMonitorService
{
    private readonly ConcurrentDictionary<int, (TimeSpan CpuTime, DateTime Timestamp)> _previousCpuSnapshots = new();
    private readonly int _processorCount = Environment.ProcessorCount;

    public List<ProcessInfo> GetProcesses()
    {
        var processes = Process.GetProcesses();
        var result = new List<ProcessInfo>(processes.Length);

        foreach (var proc in processes)
        {
            try
            {
                var info = new ProcessInfo
                {
                    Pid = proc.Id,
                    Name = proc.ProcessName,
                    WorkingSetMB = proc.WorkingSet64 / (1024.0 * 1024.0),
                    PrivateBytesMB = proc.PrivateMemorySize64 / (1024.0 * 1024.0),
                    VirtualMemoryMB = proc.VirtualMemorySize64 / (1024.0 * 1024.0),
                    CpuPercent = CalculateCpuPercent(proc),
                    IsAccessible = true
                };

                result.Add(info);
            }
            catch (Win32Exception)
            {
                // Access denied — add with limited info
                result.Add(CreateInaccessibleProcess(proc));
            }
            catch (InvalidOperationException)
            {
                // Process has exited
            }
            catch (Exception)
            {
                result.Add(CreateInaccessibleProcess(proc));
            }
            finally
            {
                proc.Dispose();
            }
        }

        return result;
    }

    private double CalculateCpuPercent(Process proc)
    {
        try
        {
            var currentCpuTime = proc.TotalProcessorTime;
            var now = DateTime.UtcNow;

            if (_previousCpuSnapshots.TryGetValue(proc.Id, out var previous))
            {
                var cpuDelta = (currentCpuTime - previous.CpuTime).TotalMilliseconds;
                var timeDelta = (now - previous.Timestamp).TotalMilliseconds;

                if (timeDelta > 0)
                {
                    var cpuPercent = (cpuDelta / (timeDelta * _processorCount)) * 100.0;
                    _previousCpuSnapshots[proc.Id] = (currentCpuTime, now);
                    return Math.Round(Math.Max(0, Math.Min(100, cpuPercent)), 1);
                }
            }

            _previousCpuSnapshots[proc.Id] = (currentCpuTime, now);
            return 0;
        }
        catch
        {
            return 0;
        }
    }

    private static ProcessInfo CreateInaccessibleProcess(Process proc)
    {
        try
        {
            return new ProcessInfo
            {
                Pid = proc.Id,
                Name = proc.ProcessName,
                IsAccessible = false
            };
        }
        catch
        {
            return new ProcessInfo
            {
                Pid = -1,
                Name = "Unknown",
                IsAccessible = false
            };
        }
    }
}
