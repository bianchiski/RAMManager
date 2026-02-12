using RamManager.Models;
using RamManager.Native;

namespace RamManager.Services;

/// <summary>
/// Provides system-wide memory information and maintains a rolling trend history.
/// </summary>
public class SystemMemoryService : ISystemMemoryService
{
    private readonly Queue<SystemMemoryInfo> _trend = new();
    private readonly object _lock = new();
    private const int MaxTrendPoints = 360; // ~30 minutes at 5-second intervals

    public SystemMemoryInfo GetCurrentMemoryInfo()
    {
        var memStatus = NativeApi.MEMORYSTATUSEX.Create();
        NativeApi.GlobalMemoryStatusEx(ref memStatus);

        return new SystemMemoryInfo
        {
            TotalPhysicalMB = memStatus.ullTotalPhys / (1024.0 * 1024.0),
            AvailablePhysicalMB = memStatus.ullAvailPhys / (1024.0 * 1024.0),
            PageFileTotalMB = memStatus.ullTotalPageFile / (1024.0 * 1024.0),
            PageFileUsedMB = (memStatus.ullTotalPageFile - memStatus.ullAvailPageFile) / (1024.0 * 1024.0),
            Timestamp = DateTime.Now
        };
    }

    public void RecordSnapshot()
    {
        var info = GetCurrentMemoryInfo();
        lock (_lock)
        {
            _trend.Enqueue(info);
            while (_trend.Count > MaxTrendPoints)
                _trend.Dequeue();
        }
    }

    public List<SystemMemoryInfo> GetMemoryTrend()
    {
        lock (_lock)
        {
            return _trend.ToList();
        }
    }
}
