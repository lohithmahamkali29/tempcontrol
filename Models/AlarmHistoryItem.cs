using CommunityToolkit.Mvvm.ComponentModel;

namespace TempControl.Models;

public partial class AlarmHistoryItem : ObservableObject
{
    [ObservableProperty] private string _alarmDescription = string.Empty;
    [ObservableProperty] private DateTime _timeOn;
    [ObservableProperty] private string _duration = "00:00:00";
    [ObservableProperty] private string _condition = "OFF";
    [ObservableProperty] private bool _isAcknowledged;
    [ObservableProperty] private bool _isActive;

    public string TimeOnDisplay => TimeOn == default ? "--" : TimeOn.ToString("dd-MMM-yyyy HH:mm:ss");

    partial void OnTimeOnChanged(DateTime value)
    {
        OnPropertyChanged(nameof(TimeOnDisplay));
    }
}
