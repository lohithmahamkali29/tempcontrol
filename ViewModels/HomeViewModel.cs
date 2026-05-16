using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TempControl.Models;
using TempControl.Services;
using TempControl.Views;

namespace TempControl.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    public PlcDataStore DataStore { get; }
    public ObservableCollection<AlarmHistoryItem> LatestAlarms { get; }
    public ObservableCollection<AlarmHistoryItem> ActiveAlarms { get; } = [];

    private readonly RunSessionService _runSession;
    private readonly AlarmHistoryService _alarmHistoryService;

    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private bool _canRun = true;
    [ObservableProperty] private bool _canStop = false;
    [ObservableProperty] private bool _isAlarmSidebarOpen;
    [ObservableProperty] private bool _hasActiveAlarms;

    public HomeViewModel(PlcDataStore dataStore, RunSessionService runSession, AlarmHistoryService alarmHistoryService)
    {
        DataStore = dataStore;
        _runSession = runSession;
        _alarmHistoryService = alarmHistoryService;
        LatestAlarms = _alarmHistoryService.AlarmItems;
        LatestAlarms.CollectionChanged += OnLatestAlarmsCollectionChanged;
        foreach (var alarm in LatestAlarms)
            alarm.PropertyChanged += OnAlarmItemPropertyChanged;
        UpdateAlarmFlags();
    }

    [RelayCommand]
    private async Task RunAsync()
    {
        var dialog = new RunDialogWindow { Owner = Application.Current.MainWindow };
        if (dialog.ShowDialog() != true) return;

        DiagnosticLogger.Instance.Log("HOME", $"Run session starting — file: {dialog.FileName}, interval: {dialog.IntervalSeconds}s");
        var started = await _runSession.StartAsync(dialog.FileName, dialog.IntervalSeconds);
        if (!started)
        {
            MessageBox.Show(
                "PLC is not connected. Run session was not started.",
                "Run Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _canRun = false;
        _canStop = true;
        _isRunning = true;
        OnPropertyChanged(nameof(CanRun));
        OnPropertyChanged(nameof(CanStop));
        OnPropertyChanged(nameof(IsRunning));
    }

    [RelayCommand]
    private async Task StopAsync()
    {
        _canRun = true;
        _canStop = false;
        _isRunning = false;
        OnPropertyChanged(nameof(CanRun));
        OnPropertyChanged(nameof(CanStop));
        OnPropertyChanged(nameof(IsRunning));

        await Task.Yield();
        await _runSession.StopAsync();

        DiagnosticLogger.Instance.Log("HOME", "Stop command issued by operator");
    }

    [RelayCommand]
    private void ToggleAlarmSidebar() => IsAlarmSidebarOpen = !IsAlarmSidebarOpen;

    private void OnLatestAlarmsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (AlarmHistoryItem alarm in e.OldItems)
                alarm.PropertyChanged -= OnAlarmItemPropertyChanged;
        }

        if (e.NewItems is not null)
        {
            foreach (AlarmHistoryItem alarm in e.NewItems)
                alarm.PropertyChanged += OnAlarmItemPropertyChanged;
        }

        UpdateAlarmFlags();
    }

    private void OnAlarmItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AlarmHistoryItem.IsActive))
            UpdateAlarmFlags();
    }

    private void UpdateAlarmFlags()
    {
        ActiveAlarms.Clear();
        foreach (var alarm in LatestAlarms.Where(a => a.IsActive))
            ActiveAlarms.Add(alarm);

        HasActiveAlarms = ActiveAlarms.Count > 0;
    }
}

