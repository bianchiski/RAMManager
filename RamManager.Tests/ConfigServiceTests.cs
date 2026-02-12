using System.IO;
using System.Text.Json;
using RamManager.Models;
using RamManager.Services;
using Xunit;

namespace RamManager.Tests;

public class ConfigServiceTests : IDisposable
{
    private readonly string _testDir;
    private readonly string _testConfigPath;

    public ConfigServiceTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"RamManagerTest_{Guid.NewGuid():N}");
        _testConfigPath = Path.Combine(_testDir, "settings.json");
        Directory.CreateDirectory(_testDir);
    }

    [Fact]
    public void DefaultSettings_HaveCorrectDefaults()
    {
        var settings = new AppSettings();

        Assert.Empty(settings.WhitelistedProcesses);
        Assert.Empty(settings.BlacklistedProcesses);
        Assert.Empty(settings.CleanRules);
        Assert.Equal(3, settings.RefreshIntervalSeconds);
        Assert.False(settings.AutoCleanEnabled);
    }

    [Fact]
    public void Settings_RoundTrip_Serialization()
    {
        var original = new AppSettings
        {
            WhitelistedProcesses = new List<string> { "explorer", "svchost" },
            BlacklistedProcesses = new List<string> { "chrome" },
            CleanRules = new List<CleanRule>
            {
                new()
                {
                    RuleName = "Low Memory",
                    ThresholdPercent = 15.0,
                    Enabled = true,
                    ExcludeWhitelist = true
                }
            },
            RefreshIntervalSeconds = 5,
            AutoCleanEnabled = true
        };

        var json = JsonSerializer.Serialize(original, new JsonSerializerOptions { WriteIndented = true });
        var deserialized = JsonSerializer.Deserialize<AppSettings>(json);

        Assert.NotNull(deserialized);
        Assert.Equal(original.WhitelistedProcesses.Count, deserialized!.WhitelistedProcesses.Count);
        Assert.Equal(original.BlacklistedProcesses[0], deserialized.BlacklistedProcesses[0]);
        Assert.Equal(original.CleanRules[0].RuleName, deserialized.CleanRules[0].RuleName);
        Assert.Equal(original.CleanRules[0].ThresholdPercent, deserialized.CleanRules[0].ThresholdPercent);
        Assert.Equal(original.RefreshIntervalSeconds, deserialized.RefreshIntervalSeconds);
        Assert.Equal(original.AutoCleanEnabled, deserialized.AutoCleanEnabled);
    }

    [Fact]
    public void CleanRule_HasCorrectDefaults()
    {
        var rule = new CleanRule();

        Assert.Equal(string.Empty, rule.RuleName);
        Assert.Equal(20.0, rule.ThresholdPercent);
        Assert.True(rule.Enabled);
        Assert.True(rule.ExcludeWhitelist);
    }

    [Fact]
    public void TrimResult_CalculatesSavedMB()
    {
        var result = new TrimResult
        {
            BeforeMB = 500,
            AfterMB = 200
        };

        Assert.Equal(300, result.SavedMB);
    }

    [Fact]
    public void SystemMemoryInfo_CalculatesUsedValues()
    {
        var info = new SystemMemoryInfo
        {
            TotalPhysicalMB = 16000,
            AvailablePhysicalMB = 4000
        };

        Assert.Equal(12000, info.UsedPhysicalMB);
        Assert.Equal(75.0, info.UsedPercent);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_testDir))
                Directory.Delete(_testDir, true);
        }
        catch { /* cleanup best effort */ }
    }
}
