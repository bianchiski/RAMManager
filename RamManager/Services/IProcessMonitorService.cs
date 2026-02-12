using RamManager.Models;

namespace RamManager.Services;

public interface IProcessMonitorService
{
    List<ProcessInfo> GetProcesses();
}
