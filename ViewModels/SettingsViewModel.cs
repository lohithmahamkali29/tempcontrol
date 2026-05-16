using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TempControl.Services;

namespace TempControl.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    public PlcDataStore DataStore { get; }
    private readonly ManualControlService _manualControlService;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public SettingsViewModel(PlcDataStore dataStore, ManualControlService manualControlService)
    {
        DataStore = dataStore;
        _manualControlService = manualControlService;
    }

    [RelayCommand]
    private async Task ApplySettings()
    {
        var registerWrites = new (int Address, double Value, string Label)[]
        {
            (301, DataStore.Step1Temp, "Step 1 Temp"),
            (302, DataStore.Step1Time, "Step 1 Time"),
            (303, DataStore.Step2Temp, "Step 2 Temp"),
            (304, DataStore.Step2Time, "Step 2 Time"),
            (305, DataStore.Step3Temp, "Step 3 Temp"),
            (306, DataStore.Step3Time, "Step 3 Time"),
            (307, DataStore.Step4Temp, "Step 4 Temp"),
            (308, DataStore.Step4Time, "Step 4 Time"),
            (309, DataStore.Step5Temp, "Step 5 Temp"),
            (310, DataStore.Step5Time, "Step 5 Time"),
            (311, DataStore.RampRate, "Ramp Rate"),
            (312, DataStore.SoakTime, "Soak Time"),
            (313, DataStore.Zone1SafetyTemperature, "Zone 1 Safety Temp"),
            (314, DataStore.Zone2SafetyTemperature, "Zone 2 Safety Temp"),
        };

        var failedWrites = new List<string>();
        foreach (var (address, value, label) in registerWrites)
        {
            if (!await _manualControlService.WriteRegisterAsync(address, value))
                failedWrites.Add(label);
        }

        StatusMessage = failedWrites.Count == 0
            ? $"Settings applied at {DateTime.Now:HH:mm:ss}"
            : $"Failed to write: {string.Join(", ", failedWrites)}";
    }
}
