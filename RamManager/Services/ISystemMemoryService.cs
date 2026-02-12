using RamManager.Models;

namespace RamManager.Services;

public interface ISystemMemoryService
{
    SystemMemoryInfo GetCurrentMemoryInfo();
    List<SystemMemoryInfo> GetMemoryTrend();
    void RecordSnapshot();
}
