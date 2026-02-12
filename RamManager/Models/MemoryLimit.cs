namespace RamManager.Models;

/// <summary>
/// Represents an active memory limit applied to a process via Job Objects.
/// </summary>
public class MemoryLimit
{
    public int Pid { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public long LimitMB { get; set; }
    public IntPtr JobHandle { get; set; }
    public bool IsActive { get; set; }
}
