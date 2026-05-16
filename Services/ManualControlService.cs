using TempControl.Models;

namespace TempControl.Services;

public sealed class ManualControlService
{
    private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(5);

    private readonly PlcDataStore _dataStore;

    public ManualControlService(PlcDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<bool> WriteRegisterAsync(int address, double value)
    {
        var plcConfig = GetPlcConfig();
        if (plcConfig is null || !plcConfig.IsConnected)
        {
            DiagnosticLogger.Instance.Log("MANUAL", $"Skipped register write D{address} — PLC not connected");
            return false;
        }

        var rawValue = (ushort)Math.Clamp((int)Math.Round(value), 0, ushort.MaxValue);
        var transport = new OmronFinsTcpTransport(plcConfig);

        try
        {
            await transport.ConnectAsync().WaitAsync(OperationTimeout);
            await transport.WriteSingleRegisterAsync(plcConfig.SlaveId, address, rawValue).WaitAsync(OperationTimeout);
            _dataStore.UpdateRegisterValue(plcConfig.SlaveId, address, rawValue);
            DiagnosticLogger.Instance.Log("MANUAL", $"Register D{address} written = {rawValue}");
            return true;
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Instance.Log("MANUAL", $"Register write failed D{address}: {ex.Message}");
            return false;
        }
        finally
        {
            try { await transport.DisconnectAsync(); } catch { }
            transport.Dispose();
        }
    }

    public async Task<bool> SetOutputStateAsync(int onAddress, int offAddress, bool turnOn)
    {
        var plcConfig = GetPlcConfig();
        if (plcConfig is null || !plcConfig.IsConnected)
        {
            DiagnosticLogger.Instance.Log("MANUAL", $"Skipped coil write {onAddress}/{offAddress} — PLC not connected");
            return false;
        }

        var transport = new OmronFinsTcpTransport(plcConfig);

        try
        {
            await transport.ConnectAsync().WaitAsync(OperationTimeout);
            await transport.WriteSingleCoilAsync(plcConfig.SlaveId, onAddress, turnOn).WaitAsync(OperationTimeout);
            await transport.WriteSingleCoilAsync(plcConfig.SlaveId, offAddress, !turnOn).WaitAsync(OperationTimeout);

            _dataStore.UpdateCoilValue(plcConfig.SlaveId, onAddress, turnOn);
            _dataStore.UpdateCoilValue(plcConfig.SlaveId, offAddress, !turnOn);

            DiagnosticLogger.Instance.Log("MANUAL", $"Manual output {(turnOn ? "ON" : "OFF")} written using {onAddress}/{offAddress}");
            return true;
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Instance.Log("MANUAL", $"Manual output write failed {onAddress}/{offAddress}: {ex.Message}");
            return false;
        }
        finally
        {
            try { await transport.DisconnectAsync(); } catch { }
            transport.Dispose();
        }
    }

    private SlaveDeviceConfig? GetPlcConfig()
        => _dataStore.SlaveConfigs.FirstOrDefault(s => s.SlaveId == 4);
}
