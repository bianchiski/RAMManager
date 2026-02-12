namespace RamManager.Models;

/// <summary>
/// A snapshot of system memory information.
/// </summary>
public class SystemMemoryInfo
{
    public double TotalPhysicalMB { get; set; }
    public double AvailablePhysicalMB { get; set; }
    public double UsedPhysicalMB => TotalPhysicalMB - AvailablePhysicalMB;
    public double UsedPercent => TotalPhysicalMB > 0 ? (UsedPhysicalMB / TotalPhysicalMB) * 100.0 : 0;
    public double PageFileTotalMB { get; set; }
    public double PageFileUsedMB { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}
