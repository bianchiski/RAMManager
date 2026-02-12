using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using RamManager.Models;
using RamManager.Services;

namespace RamManager.ViewModels;

/// <summary>
/// ViewModel for the system overview tab — RAM bars, top consumers chart, memory trend chart.
/// </summary>
public partial class SystemOverviewViewModel : ObservableObject
{
    private readonly ISystemMemoryService _memoryService;

    [ObservableProperty]
    private double _totalRamMB;

    [ObservableProperty]
    private double _usedRamMB;

    [ObservableProperty]
    private double _availableRamMB;

    [ObservableProperty]
    private double _usedPercent;

    [ObservableProperty]
    private double _pageFileTotalMB;

    [ObservableProperty]
    private double _pageFileUsedMB;

    [ObservableProperty]
    private double _pageFilePercent;

    [ObservableProperty]
    private string _ramSummary = string.Empty;

    [ObservableProperty]
    private string _pageFileSummary = string.Empty;

    [ObservableProperty]
    private PlotModel _topConsumersModel;

    [ObservableProperty]
    private PlotModel _memoryTrendModel;

    private readonly List<(DateTime Time, double UsedPercent)> _trendData = new();

    public SystemOverviewViewModel(ISystemMemoryService memoryService)
    {
        _memoryService = memoryService;

        _topConsumersModel = CreateTopConsumersModel(new List<ProcessInfo>());
        _memoryTrendModel = CreateTrendModel();
    }

    public void Refresh(List<ProcessInfo>? processes = null)
    {
        var info = _memoryService.GetCurrentMemoryInfo();
        _memoryService.RecordSnapshot();

        TotalRamMB = info.TotalPhysicalMB;
        UsedRamMB = info.UsedPhysicalMB;
        AvailableRamMB = info.AvailablePhysicalMB;
        UsedPercent = info.UsedPercent;
        PageFileTotalMB = info.PageFileTotalMB;
        PageFileUsedMB = info.PageFileUsedMB;
        PageFilePercent = info.PageFileTotalMB > 0 ? (info.PageFileUsedMB / info.PageFileTotalMB) * 100.0 : 0;

        RamSummary = $"{UsedRamMB:F0} MB / {TotalRamMB:F0} MB ({UsedPercent:F1}%)";
        PageFileSummary = $"{PageFileUsedMB:F0} MB / {PageFileTotalMB:F0} MB ({PageFilePercent:F1}%)";

        // Update trend data
        _trendData.Add((info.Timestamp, info.UsedPercent));
        var cutoff = DateTime.Now.AddMinutes(-30);
        _trendData.RemoveAll(t => t.Time < cutoff);

        MemoryTrendModel = CreateTrendModel();

        // Update top 10 consumers
        if (processes != null && processes.Count > 0)
        {
            var top10 = processes
                .Where(p => p.IsAccessible)
                .OrderByDescending(p => p.WorkingSetMB)
                .Take(10)
                .ToList();
            TopConsumersModel = CreateTopConsumersModel(top10);
        }
    }

    private PlotModel CreateTopConsumersModel(List<ProcessInfo> top10)
    {
        var model = new PlotModel { Title = "Top 10 Memory Consumers" };

        var categoryAxis = new CategoryAxis
        {
            Position = AxisPosition.Left,
            Key = "category"
        };

        var valueAxis = new LinearAxis
        {
            Position = AxisPosition.Bottom,
            Title = "Working Set (MB)",
            Minimum = 0
        };

        var barSeries = new BarSeries
        {
            FillColor = OxyColor.FromRgb(70, 130, 180),
            StrokeColor = OxyColors.Transparent
        };

        foreach (var proc in top10.AsEnumerable().Reverse())
        {
            categoryAxis.Labels.Add(proc.Name);
            barSeries.Items.Add(new BarItem(proc.WorkingSetMB));
        }

        model.Axes.Add(categoryAxis);
        model.Axes.Add(valueAxis);
        model.Series.Add(barSeries);

        return model;
    }

    private PlotModel CreateTrendModel()
    {
        var model = new PlotModel { Title = "Memory Usage Trend (Last 30 Minutes)" };

        var timeAxis = new DateTimeAxis
        {
            Position = AxisPosition.Bottom,
            Title = "Time",
            StringFormat = "HH:mm:ss",
            IntervalType = DateTimeIntervalType.Minutes,
            MinorIntervalType = DateTimeIntervalType.Seconds
        };

        var valueAxis = new LinearAxis
        {
            Position = AxisPosition.Left,
            Title = "Used %",
            Minimum = 0,
            Maximum = 100
        };

        var lineSeries = new LineSeries
        {
            Color = OxyColor.FromRgb(30, 144, 255),
            StrokeThickness = 2,
            MarkerType = MarkerType.None
        };

        foreach (var point in _trendData)
        {
            lineSeries.Points.Add(new DataPoint(
                DateTimeAxis.ToDouble(point.Time),
                point.UsedPercent));
        }

        model.Axes.Add(timeAxis);
        model.Axes.Add(valueAxis);
        model.Series.Add(lineSeries);

        return model;
    }
}
