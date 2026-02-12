using System.Runtime.InteropServices;
using RamManager.Models;
using RamManager.Native;

namespace RamManager.Services;

/// <summary>
/// Manages memory limits on processes using Win32 Job Objects.
/// </summary>
public class MemoryLimitService : IMemoryLimitService, IDisposable
{
    private readonly Dictionary<int, MemoryLimit> _activeLimits = new();
    private readonly object _lock = new();
    private bool _disposed;

    public bool SetMemoryLimit(int pid, string processName, long limitMB)
    {
        lock (_lock)
        {
            // Remove existing limit if any
            if (_activeLimits.ContainsKey(pid))
            {
                RemoveLimit(pid);
            }

            // Create a named job object
            string jobName = $"RamManager_Job_{pid}_{Environment.TickCount64}";
            IntPtr hJob = NativeApi.CreateJobObject(IntPtr.Zero, jobName);

            if (hJob == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                // Configure memory limit
                var extendedInfo = new NativeApi.JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
                extendedInfo.BasicLimitInformation.LimitFlags = NativeApi.JOB_OBJECT_LIMIT_PROCESS_MEMORY;
                extendedInfo.ProcessMemoryLimit = new UIntPtr((ulong)(limitMB * 1024 * 1024));

                int size = Marshal.SizeOf<NativeApi.JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
                IntPtr pInfo = Marshal.AllocHGlobal(size);

                try
                {
                    Marshal.StructureToPtr(extendedInfo, pInfo, false);

                    bool setResult = NativeApi.SetInformationJobObject(
                        hJob,
                        NativeApi.JobObjectExtendedLimitInformation,
                        pInfo,
                        (uint)size);

                    if (!setResult)
                    {
                        NativeApi.CloseHandle(hJob);
                        return false;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(pInfo);
                }

                // Open the target process
                IntPtr hProcess = NativeApi.OpenProcess(
                    NativeApi.PROCESS_SET_QUOTA | NativeApi.PROCESS_SET_INFORMATION | NativeApi.PROCESS_TERMINATE,
                    false,
                    pid);

                if (hProcess == IntPtr.Zero)
                {
                    NativeApi.CloseHandle(hJob);
                    return false;
                }

                try
                {
                    bool assignResult = NativeApi.AssignProcessToJobObject(hJob, hProcess);

                    if (!assignResult)
                    {
                        NativeApi.CloseHandle(hJob);
                        return false;
                    }

                    _activeLimits[pid] = new MemoryLimit
                    {
                        Pid = pid,
                        ProcessName = processName,
                        LimitMB = limitMB,
                        JobHandle = hJob,
                        IsActive = true
                    };

                    return true;
                }
                finally
                {
                    NativeApi.CloseHandle(hProcess);
                }
            }
            catch
            {
                NativeApi.CloseHandle(hJob);
                return false;
            }
        }
    }

    public bool RemoveLimit(int pid)
    {
        lock (_lock)
        {
            if (_activeLimits.TryGetValue(pid, out var limit))
            {
                if (limit.JobHandle != IntPtr.Zero)
                {
                    NativeApi.CloseHandle(limit.JobHandle);
                }
                limit.IsActive = false;
                _activeLimits.Remove(pid);
                return true;
            }
            return false;
        }
    }

    public List<MemoryLimit> GetActiveLimits()
    {
        lock (_lock)
        {
            return _activeLimits.Values.ToList();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        lock (_lock)
        {
            foreach (var limit in _activeLimits.Values)
            {
                if (limit.JobHandle != IntPtr.Zero)
                {
                    NativeApi.CloseHandle(limit.JobHandle);
                }
            }
            _activeLimits.Clear();
        }

        GC.SuppressFinalize(this);
    }

    ~MemoryLimitService()
    {
        Dispose();
    }
}
