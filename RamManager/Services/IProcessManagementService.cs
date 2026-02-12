using System.Diagnostics;

namespace RamManager.Services;

/// <summary>
/// Service for managing processes: kill, change priority, suspend, resume.
/// </summary>
public interface IProcessManagementService
{
    /// <summary>Kill a process by PID.</summary>
    (bool Success, string Message) KillProcess(int pid);

    /// <summary>Change a process's priority class.</summary>
    (bool Success, string Message) SetPriority(int pid, ProcessPriorityClass priority);

    /// <summary>Suspend all threads in a process.</summary>
    (bool Success, string Message) SuspendProcess(int pid);

    /// <summary>Resume all threads in a process.</summary>
    (bool Success, string Message) ResumeProcess(int pid);

    /// <summary>Get the current priority of a process.</summary>
    ProcessPriorityClass? GetPriority(int pid);
}
