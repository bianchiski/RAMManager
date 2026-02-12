using System.Diagnostics;
using RamManager.Models;

namespace RamManager.Services;

/// <summary>
/// Background service that monitors available RAM and triggers auto-cleaning based on configured rules.
/// </summary>
public class AutoCleanService : IAutoCleanService
{
    private readonly ISystemMemoryService _memoryService;
    private readonly IRamCleanerService _cleanerService;
    private readonly IConfigService _configService;
    private System.Timers.Timer? _timer;
    private bool _disposed;

    public bool IsRunning { get; private set; }
    public List<string> ActionLog { get; } = new();

    public AutoCleanService(
        ISystemMemoryService memoryService,
        IRamCleanerService cleanerService,
        IConfigService configService)
    {
        _memoryService = memoryService;
        _cleanerService = cleanerService;
        _configService = configService;
    }

    public void Start()
    {
        if (IsRunning) return;

        _timer = new System.Timers.Timer(10_000); // Check every 10 seconds
        _timer.Elapsed += OnTimerElapsed;
        _timer.AutoReset = true;
        _timer.Start();
        IsRunning = true;

        Log("Auto-clean service started");
    }

    public void Stop()
    {
        if (!IsRunning) return;

        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
        IsRunning = false;

        Log("Auto-clean service stopped");
    }

    private void OnTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        try
        {
            var settings = _configService.Load();
            if (!settings.AutoCleanEnabled) return;

            var memInfo = _memoryService.GetCurrentMemoryInfo();
            double availablePercent = 100.0 - memInfo.UsedPercent;

            foreach (var rule in settings.CleanRules.Where(r => r.Enabled))
            {
                if (availablePercent < rule.ThresholdPercent)
                {
                    Log($"Rule '{rule.RuleName}' triggered: Available RAM {availablePercent:F1}% < threshold {rule.ThresholdPercent}%");

                    // Get all process IDs
                    var processes = Process.GetProcesses();
                    var pids = processes.Select(p =>
                    {
                        try { return p.Id; }
                        catch { return -1; }
                        finally { p.Dispose(); }
                    }).Where(id => id > 0);

                    var whitelist = rule.ExcludeWhitelist ? settings.WhitelistedProcesses : null;
                    var results = _cleanerService.TrimAll(pids, whitelist);

                    var totalSaved = results.Where(r => r.Success).Sum(r => r.SavedMB);
                    Log($"Auto-clean completed: trimmed {results.Count(r => r.Success)} processes, saved {totalSaved:F1} MB");
                }
            }
        }
        catch (Exception ex)
        {
            Log($"Auto-clean error: {ex.Message}");
        }
    }

    private void Log(string message)
    {
        var entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
        ActionLog.Add(entry);
        Debug.WriteLine(entry);

        // Keep log manageable
        while (ActionLog.Count > 1000)
            ActionLog.RemoveAt(0);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        GC.SuppressFinalize(this);
    }
}
