using RamManager.Models;

namespace RamManager.Services;

public interface IMemoryLimitService
{
    bool SetMemoryLimit(int pid, string processName, long limitMB);
    bool RemoveLimit(int pid);
    List<MemoryLimit> GetActiveLimits();
    void Dispose();
}
