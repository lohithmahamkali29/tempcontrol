using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using TempControl.Services;

namespace TempControl.ViewModels;

public partial class GraphViewModel : ObservableObject
{
    public PlcDataStore DataStore { get; }
    private readonly DatabaseService _dbService;

    private readonly ObservableCollection<DateTimePoint> _zone1PvPoints = [];
    private readonly ObservableCollection<DateTimePoint> _zone1SvPoints = [];
    private readonly ObservableCollection<DateTimePoint> _zone2PvPoints = [];
    private readonly ObservableCollection<DateTimePoint> _zone2SvPoints = [];

    public ISeries[] Zone1Series { get; }
    public ISeries[] Zone2Series { get; }

    public Axis[] Zone1XAxes { get; }
    public Axis[] Zone1YAxes { get; }
    public Axis[] Zone2XAxes { get; }
    public Axis[] Zone2YAxes { get; }

    [ObservableProperty]
    private bool _hasData;

    public GraphViewModel(PlcDataStore dataStore, DatabaseService dbService)
    {
        DataStore = dataStore;
        _dbService = dbService;

        Zone1Series =
        [
            new LineSeries<DateTimePoint>
            {
                Name = "PV",
                Values = _zone1PvPoints,
                GeometrySize = 0,
                LineSmoothness = 0.5,
                Stroke = new SolidColorPaint(SKColors.ForestGreen, 2),
                Fill = null
            },
            new LineSeries<DateTimePoint>
            {
                Name = "SV",
                Values = _zone1SvPoints,
                GeometrySize = 0,
                LineSmoothness = 0.5,
                Stroke = new SolidColorPaint(SKColors.Red, 2),
                Fill = null
            }
        ];

        Zone2Series =
        [
            new LineSeries<DateTimePoint>
            {
                Name = "PV",
                Values = _zone2PvPoints,
                GeometrySize = 0,
                LineSmoothness = 0.5,
                Stroke = new SolidColorPaint(SKColors.ForestGreen, 2),
                Fill = null
            },
            new LineSeries<DateTimePoint>
            {
                Name = "SV",
                Values = _zone2SvPoints,
                GeometrySize = 0,
                LineSmoothness = 0.5,
                Stroke = new SolidColorPaint(SKColors.Red, 2),
                Fill = null
            }
        ];

        Zone1XAxes = CreateTimeAxes();
        Zone1YAxes = CreateTemperatureAxes();
        Zone2XAxes = CreateTimeAxes();
        Zone2YAxes = CreateTemperatureAxes();
    }

    /// <summary>
    /// Called each time the user navigates to the Graph tab.
    /// Pulls today's temperature data from SQLite and plots it.
    /// </summary>
    public void OnNavigatedTo()
    {
        _zone1PvPoints.Clear();
        _zone1SvPoints.Clear();
        _zone2PvPoints.Clear();
        _zone2SvPoints.Clear();

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var records = _dbService.QueryRangeWithSv(today, tomorrow);

        foreach (var (ts, z1Pv, z1Sv, z2Pv, z2Sv) in records)
        {
            _zone1PvPoints.Add(new DateTimePoint(ts, z1Pv));
            _zone1SvPoints.Add(new DateTimePoint(ts, z1Sv));
            _zone2PvPoints.Add(new DateTimePoint(ts, z2Pv));
            _zone2SvPoints.Add(new DateTimePoint(ts, z2Sv));
        }

        HasData = _zone1PvPoints.Count > 0 || _zone2PvPoints.Count > 0;
    }

    private static Axis[] CreateTimeAxes()
    {
        return
        [
            new DateTimeAxis(TimeSpan.FromHours(1), date => date.ToString("HH:mm"))
            {
                Name = "Time",
                NamePaint = new SolidColorPaint(SKColors.DimGray),
                LabelsPaint = new SolidColorPaint(SKColors.DimGray),
                SeparatorsPaint = new SolidColorPaint(SKColors.LightGray.WithAlpha(120)),
            }
        ];
    }

    private static Axis[] CreateTemperatureAxes()
    {
        return
        [
            new Axis
            {
                Name = "Temperature (\u00B0C)",
                NamePaint = new SolidColorPaint(SKColors.DimGray),
                LabelsPaint = new SolidColorPaint(SKColors.DimGray),
                SeparatorsPaint = new SolidColorPaint(SKColors.LightGray.WithAlpha(120)),
                MinLimit = 20,
                MaxLimit = 200
            }
        ];
    }
}
