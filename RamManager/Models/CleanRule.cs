namespace RamManager.Models;

/// <summary>
/// Defines an automatic RAM cleaning rule.
/// </summary>
public class CleanRule
{
    public string RuleName { get; set; } = string.Empty;

    /// <summary>
    /// Trigger cleaning when available RAM percentage drops below this threshold.
    /// </summary>
    public double ThresholdPercent { get; set; } = 20.0;

    public bool Enabled { get; set; } = true;

    /// <summary>
    /// If true, whitelisted processes are excluded from automatic cleaning.
    /// </summary>
    public bool ExcludeWhitelist { get; set; } = true;
}
