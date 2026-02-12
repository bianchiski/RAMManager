using System.Diagnostics;
using RamManager.Native;

namespace RamManager.Services;

/// <summary>
/// Implements process management operations: kill, priority, suspend, resume.
/// </summary>
public class ProcessManagementService : IProcessManagementService
{
    public (bool Success, string Message) KillProcess(int pid)
    {
        try
        {
            var process = Process.GetProcessById(pid);
            string name = process.ProcessName;
            process.Kill(entireProcessTree: true);
            return (true, $"Killed process '{name}' (PID {pid})");
        }
        catch (ArgumentException)
        {
            return (false, $"Process {pid} no longer exists");
        }
        catch (Exception ex)
        {
            return (false, $"Failed to kill process {pid}: {ex.Message}");
        }
    }

    public (bool Success, string Message) SetPriority(int pid, ProcessPriorityClass priority)
    {
        try
        {
            var process = Process.GetProcessById(pid);
            string name = process.ProcessName;
            process.PriorityClass = priority;
            return (true, $"Set '{name}' (PID {pid}) priority to {priority}");
        }
        catch (ArgumentException)
        {
            return (false, $"Process {pid} no longer exists");
        }
        catch (Exception ex)
        {
            return (false, $"Failed to set priority for process {pid}: {ex.Message}");
        }
    }

    public (bool Success, string Message) SuspendProcess(int pid)
    {
        IntPtr hProcess = IntPtr.Zero;
        try
        {
            var process = Process.GetProcessById(pid);
            string name = process.ProcessName;

            hProcess = NativeApi.OpenProcess(
                NativeApi.PROCESS_ALL_ACCESS, false, pid);

            if (hProcess == IntPtr.Zero)
                return (false, $"Cannot open process '{name}' (PID {pid})");

            int status = NativeApi.NtSuspendProcess(hProcess);
            if (status == 0) // STATUS_SUCCESS
                return (true, $"Suspended process '{name}' (PID {pid})");

            return (false, $"NtSuspendProcess failed for '{name}' with NTSTATUS 0x{status:X8}");
        }
        catch (ArgumentException)
        {
            return (false, $"Process {pid} no longer exists");
        }
        catch (Exception ex)
        {
            return (false, $"Failed to suspend process {pid}: {ex.Message}");
        }
        finally
        {
            if (hProcess != IntPtr.Zero) NativeApi.CloseHandle(hProcess);
        }
    }

    public (bool Success, string Message) ResumeProcess(int pid)
    {
        IntPtr hProcess = IntPtr.Zero;
        try
        {
            var process = Process.GetProcessById(pid);
            string name = process.ProcessName;

            hProcess = NativeApi.OpenProcess(
                NativeApi.PROCESS_ALL_ACCESS, false, pid);

            if (hProcess == IntPtr.Zero)
                return (false, $"Cannot open process '{name}' (PID {pid})");

            int status = NativeApi.NtResumeProcess(hProcess);
            if (status == 0) // STATUS_SUCCESS
                return (true, $"Resumed process '{name}' (PID {pid})");

            return (false, $"NtResumeProcess failed for '{name}' with NTSTATUS 0x{status:X8}");
        }
        catch (ArgumentException)
        {
            return (false, $"Process {pid} no longer exists");
        }
        catch (Exception ex)
        {
            return (false, $"Failed to resume process {pid}: {ex.Message}");
        }
        finally
        {
            if (hProcess != IntPtr.Zero) NativeApi.CloseHandle(hProcess);
        }
    }

    public ProcessPriorityClass? GetPriority(int pid)
    {
        try
        {
            var process = Process.GetProcessById(pid);
            return process.PriorityClass;
        }
        catch
        {
            return null;
        }
    }
}
