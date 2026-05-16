using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TempControl.Services;

namespace TempControl.ViewModels;

public partial class ManualPageViewModel : ObservableObject
{
    private readonly ManualControlService _manualControlService;
    private bool _isSyncingFromDataStore;

    public PlcDataStore DataStore { get; }

    [ObservableProperty] private double _zone1SetPointValue;
    [ObservableProperty] private double _zone2SetPointValue;
    [ObservableProperty] private double _zone1SafetyTemperatureValue;
    [ObservableProperty] private double _zone2SafetyTemperatureValue;

    public bool Blower1Status => DataStore.Blower1ManualStatus;
    public bool Blower2Status => DataStore.Blower2ManualStatus;
    public bool Heater1Status => DataStore.Heater1ManualStatus;
    public bool Heater2Status => DataStore.Heater2ManualStatus;

    public ManualPageViewModel(PlcDataStore dataStore, ManualControlService manualControlService)
    {
        DataStore = dataStore;
        _manualControlService = manualControlService;

        SyncFromDataStore();
        DataStore.PropertyChanged += OnDataStorePropertyChanged;
    }

    partial void OnZone1SetPointValueChanged(double value)
    {
        if (!_isSyncingFromDataStore)
            _ = WriteRegisterAsync(400, value, nameof(Zone1SetPointValue));
    }

    partial void OnZone2SetPointValueChanged(double value)
    {
        if (!_isSyncingFromDataStore)
            _ = WriteRegisterAsync(401, value, nameof(Zone2SetPointValue));
    }

    partial void OnZone1SafetyTemperatureValueChanged(double value)
    {
        if (!_isSyncingFromDataStore)
            _ = WriteRegisterAsync(402, value, nameof(Zone1SafetyTemperatureValue));
    }

    partial void OnZone2SafetyTemperatureValueChanged(double value)
    {
        if (!_isSyncingFromDataStore)
            _ = WriteRegisterAsync(403, value, nameof(Zone2SafetyTemperatureValue));
    }

    [RelayCommand]
    private Task Blower1OnAsync() => SetOutputStateAsync(400, 401, true);

    [RelayCommand]
    private Task Blower1OffAsync() => SetOutputStateAsync(400, 401, false);

    [RelayCommand]
    private Task Blower2OnAsync() => SetOutputStateAsync(402, 403, true);

    [RelayCommand]
    private Task Blower2OffAsync() => SetOutputStateAsync(402, 403, false);

    [RelayCommand]
    private Task Heater1OnAsync() => SetOutputStateAsync(404, 405, true);

    [RelayCommand]
    private Task Heater1OffAsync() => SetOutputStateAsync(404, 405, false);

    [RelayCommand]
    private Task Heater2OnAsync() => SetOutputStateAsync(406, 407, true);

    [RelayCommand]
    private Task Heater2OffAsync() => SetOutputStateAsync(406, 407, false);

    private async Task WriteRegisterAsync(int address, double value, string propertyName)
    {
        var ok = await _manualControlService.WriteRegisterAsync(address, value);
        if (!ok)
        {
            RevertValue(propertyName);
            MessageBox.Show(
                $"Unable to write D{address}. Check PLC connection.",
                "Manual Write Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private async Task SetOutputStateAsync(int onAddress, int offAddress, bool turnOn)
    {
        var ok = await _manualControlService.SetOutputStateAsync(onAddress, offAddress, turnOn);
        if (!ok)
        {
            MessageBox.Show(
                "Unable to write manual command bits. Check PLC connection.",
                "Manual Command Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OnDataStorePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PlcDataStore.Zone1Setpoint):
            case nameof(PlcDataStore.Zone2Setpoint):
            case nameof(PlcDataStore.Zone1SafetyTemperature):
            case nameof(PlcDataStore.Zone2SafetyTemperature):
                SyncFromDataStore();
                break;
            case nameof(PlcDataStore.Blower1ManualStatus):
                OnPropertyChanged(nameof(Blower1Status));
                break;
            case nameof(PlcDataStore.Blower2ManualStatus):
                OnPropertyChanged(nameof(Blower2Status));
                break;
            case nameof(PlcDataStore.Heater1ManualStatus):
                OnPropertyChanged(nameof(Heater1Status));
                break;
            case nameof(PlcDataStore.Heater2ManualStatus):
                OnPropertyChanged(nameof(Heater2Status));
                break;
        }
    }

    private void SyncFromDataStore()
    {
        _isSyncingFromDataStore = true;
        Zone1SetPointValue = DataStore.Zone1Setpoint;
        Zone2SetPointValue = DataStore.Zone2Setpoint;
        Zone1SafetyTemperatureValue = DataStore.Zone1SafetyTemperature;
        Zone2SafetyTemperatureValue = DataStore.Zone2SafetyTemperature;
        _isSyncingFromDataStore = false;
    }

    private void RevertValue(string propertyName)
    {
        _isSyncingFromDataStore = true;

        switch (propertyName)
        {
            case nameof(Zone1SetPointValue):
                Zone1SetPointValue = DataStore.Zone1Setpoint;
                break;
            case nameof(Zone2SetPointValue):
                Zone2SetPointValue = DataStore.Zone2Setpoint;
                break;
            case nameof(Zone1SafetyTemperatureValue):
                Zone1SafetyTemperatureValue = DataStore.Zone1SafetyTemperature;
                break;
            case nameof(Zone2SafetyTemperatureValue):
                Zone2SafetyTemperatureValue = DataStore.Zone2SafetyTemperature;
                break;
        }

        _isSyncingFromDataStore = false;
    }
}
