namespace RamManager.Models;

/// <summary>
/// Result of a working set trim operation.
/// </summary>
public class TrimResult
{
    public int Pid { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public double BeforeMB { get; set; }
    public double AfterMB { get; set; }
    public double SavedMB => BeforeMB - AfterMB;
    public bool Success { get; set; }
    public string? Error { get; set; }
}
