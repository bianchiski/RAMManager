using RamManager.Models;
using Xunit;

namespace RamManager.Tests;

public class ModelTests
{
    [Fact]
    public void ProcessInfo_DefaultValues()
    {
        var info = new ProcessInfo();

        Assert.Equal(0, info.Pid);
        Assert.Equal(string.Empty, info.Name);
        Assert.Equal(0, info.WorkingSetMB);
        Assert.Equal(0, info.PrivateBytesMB);
        Assert.Equal(0, info.VirtualMemoryMB);
        Assert.Equal(0, info.CpuPercent);
        Assert.False(info.HasMemoryLimit);
        Assert.Equal(0, info.MemoryLimitMB);
        Assert.False(info.IsWhitelisted);
        Assert.False(info.IsBlacklisted);
        Assert.True(info.IsAccessible);
    }

    [Fact]
    public void ProcessInfo_PropertyChangedNotification()
    {
        var info = new ProcessInfo();
        var changedProperties = new List<string>();
        info.PropertyChanged += (s, e) => changedProperties.Add(e.PropertyName!);

        info.Pid = 1234;
        info.Name = "TestProcess";
        info.WorkingSetMB = 512.5;
        info.CpuPercent = 25.3;

        Assert.Contains("Pid", changedProperties);
        Assert.Contains("Name", changedProperties);
        Assert.Contains("WorkingSetMB", changedProperties);
        Assert.Contains("CpuPercent", changedProperties);
    }

    [Fact]
    public void ProcessInfo_SetValues()
    {
        var info = new ProcessInfo
        {
            Pid = 5678,
            Name = "chrome",
            WorkingSetMB = 1024.5,
            PrivateBytesMB = 800.0,
            VirtualMemoryMB = 2048.0,
            CpuPercent = 15.5,
            HasMemoryLimit = true,
            MemoryLimitMB = 2048,
            IsWhitelisted = true,
            IsBlacklisted = false,
            IsAccessible = true
        };

        Assert.Equal(5678, info.Pid);
        Assert.Equal("chrome", info.Name);
        Assert.Equal(1024.5, info.WorkingSetMB);
        Assert.Equal(800.0, info.PrivateBytesMB);
        Assert.Equal(2048.0, info.VirtualMemoryMB);
        Assert.Equal(15.5, info.CpuPercent);
        Assert.True(info.HasMemoryLimit);
        Assert.Equal(2048, info.MemoryLimitMB);
        Assert.True(info.IsWhitelisted);
        Assert.False(info.IsBlacklisted);
    }

    [Fact]
    public void MemoryLimit_Properties()
    {
        var limit = new MemoryLimit
        {
            Pid = 1234,
            ProcessName = "notepad",
            LimitMB = 256,
            IsActive = true
        };

        Assert.Equal(1234, limit.Pid);
        Assert.Equal("notepad", limit.ProcessName);
        Assert.Equal(256, limit.LimitMB);
        Assert.True(limit.IsActive);
    }

    [Fact]
    public void AppSettings_WhitelistManagement()
    {
        var settings = new AppSettings();

        settings.WhitelistedProcesses.Add("explorer");
        settings.WhitelistedProcesses.Add("svchost");

        Assert.Equal(2, settings.WhitelistedProcesses.Count);
        Assert.Contains("explorer", settings.WhitelistedProcesses);

        settings.WhitelistedProcesses.Remove("explorer");
        Assert.Single(settings.WhitelistedProcesses);
    }
}
