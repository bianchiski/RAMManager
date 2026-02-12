using RamManager.Models;

namespace RamManager.Services;

public interface IRamCleanerService
{
    TrimResult TrimWorkingSet(int pid);
    List<TrimResult> TrimAll(IEnumerable<int> pids, IEnumerable<string>? whitelist = null);
}
