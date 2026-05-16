using System.IO;
using TempControl.Models;

namespace TempControl.Services;

/// <summary>
/// Manages a single run session: CSV logging at a configurable interval,
/// SQLite logging, and writing D300 = 1 (run) / 0 (stop) to the PLC.
/// </summary>
public sealed class RunSessionService : IDisposable
{
    private readonly PlcDataStore _dataStore;
    private readonly DatabaseService _dbService;

    private OmronFinsTcpTransport? _transport;
    private System.Timers.Timer? _timer;
    private string _csvPath = "";

    public bool IsActive { get; private set; }

    private static readonly TimeSpan StartOperationTimeout = TimeSpan.FromSeconds(5);

    public RunSessionService(PlcDataStore dataStore, DatabaseService dbService)
    {
        _dataStore = dataStore;
        _dbService = dbService;
    }

    public async Task<bool> StartAsync(string fileName, int intervalSeconds)
    {
        if (IsActive) return true;

        var plcConfig = _dataStore.SlaveConfigs.FirstOrDefault(s => s.SlaveId == 4);
        if (plcConfig is null)
        {
            DiagnosticLogger.Instance.Log("RUN", "PLC config not found. Run session was not started.");
            return false;
        }

        if (!plcConfig.IsConnected)
        {
            DiagnosticLogger.Instance.Log("RUN", "PLC is not connected according to polling status. Run session was not started.");
            return false;
        }

        _transport = new OmronFinsTcpTransport(plcConfig);
        try
        {
            await _transport.ConnectAsync().WaitAsync(StartOperationTimeout);
            await _transport.WriteSingleRegisterAsync(plcConfig.SlaveId, 300, 1).WaitAsync(StartOperationTimeout);
            DiagnosticLogger.Instance.Log("RUN", "D300 = 1 — run started");
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Instance.Log("RUN", $"D300 write on start failed: {ex.Message}");
            _transport.Dispose();
            _transport = null;
            return false;
        }

        var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sessions");
        Directory.CreateDirectory(dir);
        var safeName = fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? fileName : fileName + ".csv";
        _csvPath = Path.Combine(dir, safeName);
        await File.WriteAllTextAsync(_csvPath, "Timestamp,Zone1Temp,Zone2Temp\r\n");

        _timer = new System.Timers.Timer(intervalSeconds * 1000.0) { AutoReset = true };
        _timer.Elapsed += OnTimerElapsed;
        _timer.Start();

        IsActive = true;
        DiagnosticLogger.Instance.Log("RUN", $"Session started — file: {_csvPath}, interval: {intervalSeconds}s");
        return true;
    }

    private void OnTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        var ts   = DateTime.Now;
        var z1   = _dataStore.Zone1Temperature;
        var z2   = _dataStore.Zone2Temperature;
        var z1Job = _dataStore.Zone1Output;
        var z2Job = _dataStore.Zone2Output;

        // Write to SQLite
        try { _dbService.InsertRecord(ts, z1, z2, z1Job, z2Job); }
        catch (Exception ex) { DiagnosticLogger.Instance.Log("RUN", $"DB write error: {ex.Message}"); }

        // Append to CSV
        try { File.AppendAllText(_csvPath, $"{ts:o},{z1:F1},{z2:F1}\r\n"); }
        catch (Exception ex) { DiagnosticLogger.Instance.Log("RUN", $"CSV write error: {ex.Message}"); }

        DiagnosticLogger.Instance.Log("RUN", $"Logged — Z1={z1:F1}°C  Z2={z2:F1}°C");
    }

    public async Task StopAsync()
    {
        if (!IsActive) return;

        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;

        // Write D300 = 0 to PLC
        var plcConfig = _dataStore.SlaveConfigs.FirstOrDefault(s => s.SlaveId == 4);
        if (_transport is not null && plcConfig is not null)
        {
            try
            {
                await _transport.WriteSingleRegisterAsync(plcConfig.SlaveId, 300, 0);
                DiagnosticLogger.Instance.Log("RUN", "D300 = 0 — run stopped");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Instance.Log("RUN", $"D300 write on stop failed: {ex.Message}");
            }

            await _transport.DisconnectAsync();
            _transport.Dispose();
            _transport = null;
        }

        IsActive = false;
        DiagnosticLogger.Instance.Log("RUN", $"Session stopped — data saved to {_csvPath}");
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _transport?.Dispose();
    }
}
