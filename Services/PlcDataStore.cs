using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TempControl.Models;

namespace TempControl.Services;

/// <summary>
/// Central data store holding all PLC I/O values.
/// Updated by the Modbus polling service and observed by ViewModels.
/// Designed so that multiple RS485 slaves can write to it concurrently.
/// </summary>
public partial class PlcDataStore : ObservableObject
{
    // ?? Zone Temperatures (from RS485 temperature controller slaves) ??
    [ObservableProperty] private double _zone1Temperature;
    [ObservableProperty] private double _zone1Setpoint = 200.0;
    [ObservableProperty] private double _zone1Output;
    [ObservableProperty] private double _zone1SafetyTemperature;

    [ObservableProperty] private double _zone2Temperature;
    [ObservableProperty] private double _zone2Setpoint = 200.0;
    [ObservableProperty] private double _zone2Output;
    [ObservableProperty] private double _zone2SafetyTemperature;

    [ObservableProperty] private bool _blower1ManualStatus;
    [ObservableProperty] private bool _blower2ManualStatus;
    [ObservableProperty] private bool _heater1ManualStatus;
    [ObservableProperty] private bool _heater2ManualStatus;

    // ?? MFM Meter readings (from RS485 MFM meter slave) ??
    [ObservableProperty] private double _voltageR;
    [ObservableProperty] private double _voltageY;
    [ObservableProperty] private double _voltageB;
    [ObservableProperty] private double _currentR;
    [ObservableProperty] private double _currentY;
    [ObservableProperty] private double _currentB;
    [ObservableProperty] private double _totalPowerKw;

    // ?? Process State ??
    [ObservableProperty] private string _chamberStatus = "IDLE";
    [ObservableProperty] private TimeSpan _elapsedTime;
    [ObservableProperty] private TimeSpan _remainingTime;
    [ObservableProperty] private double _rampRate = 5.0;
    [ObservableProperty] private double _soakTime = 60.0;

    [ObservableProperty] private double _step1Temp;
    [ObservableProperty] private double _step1Time;
    [ObservableProperty] private double _step2Temp;
    [ObservableProperty] private double _step2Time;
    [ObservableProperty] private double _step3Temp;
    [ObservableProperty] private double _step3Time;
    [ObservableProperty] private double _step4Temp;
    [ObservableProperty] private double _step4Time;
    [ObservableProperty] private double _step5Temp;
    [ObservableProperty] private double _step5Time;
    [ObservableProperty] private int? _currentProcessStep;

    public string CurrentProcessStepDisplay => CurrentProcessStep?.ToString() ?? "--";

    partial void OnCurrentProcessStepChanged(int? value)
    {
        OnPropertyChanged(nameof(CurrentProcessStepDisplay));
    }

    // ?? I/O Points Collection (for the I/O list page — all from PLC, Slave 4) ??
    public ObservableCollection<PlcIoPoint> IoPoints { get; } = [];

    // ?? Slave Configurations ??
    public ObservableCollection<SlaveDeviceConfig> SlaveConfigs { get; } = [];

    public PlcDataStore()
    {
        InitializeIoPoints();
        InitializeSlaveConfigs();
    }

    // ???????????????????????????????????????????????????????????????????
    //  I/O Points — all from PLC (Slave 4, Modbus TCP)
    // ???????????????????????????????????????????????????????????????????

    private void InitializeIoPoints()
    {
        // ?? Digital Inputs (20 points) — PLC coil addresses 0–19 ??
        IoPoints.Add(new PlcIoPoint { SerialNumber = 1,  SlaveId = 4, Address = 0,  Name = "Single Phase Preventer",          Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 2,  SlaveId = 4, Address = 1,  Name = "Emergency Switch",                Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 3,  SlaveId = 4, Address = 2,  Name = "Door Limit Switch Close",         Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 4,  SlaveId = 4, Address = 3,  Name = "Electrical Blower motor-1",       Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 5,  SlaveId = 4, Address = 4,  Name = "Electrical Blower motor-2",       Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 6,  SlaveId = 4, Address = 5,  Name = "VFD-1 Rotary Motor",              Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 7,  SlaveId = 4, Address = 6,  Name = "VFD-1 Trolley Motor",             Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 8,  SlaveId = 4, Address = 7,  Name = "Door Limit Switch Open",          Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 9,  SlaveId = 4, Address = 8,  Name = "Trolley IN",                      Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 10, SlaveId = 4, Address = 9,  Name = "Trolley OUT",                     Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 11, SlaveId = 4, Address = 10, Name = "Zone-1 Temp. Safety",             Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 12, SlaveId = 4, Address = 11, Name = "Zone-2 Temp. Safety",             Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 13, SlaveId = 4, Address = 12, Name = "Blower-1 Cont. ON",               Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 14, SlaveId = 4, Address = 13, Name = "Blower-2 Cont. ON",               Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 15, SlaveId = 4, Address = 14, Name = "Heater-1 Cont. ON",               Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 16, SlaveId = 4, Address = 15, Name = "Heater-2 Cont. ON",               Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 17, SlaveId = 4, Address = 16, Name = "Exhaust Blower motor Cont. ON",   Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 18, SlaveId = 4, Address = 17, Name = "Rotary Motor Cont. ON",           Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 19, SlaveId = 4, Address = 18, Name = "Trolley Motor Cont. ON",          Type = IoType.DigitalInput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 20, SlaveId = 4, Address = 19, Name = "Electrical Exhaust Blower Motor", Type = IoType.DigitalInput });

        // ?? Digital Outputs (6 points) — PLC coil addresses 100–105 ??
        IoPoints.Add(new PlcIoPoint { SerialNumber = 1, SlaveId = 4, Address = 100, Name = "Collection fault",       Type = IoType.DigitalOutput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 2, SlaveId = 4, Address = 101, Name = "Heater-1 Cont.",         Type = IoType.DigitalOutput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 3, SlaveId = 4, Address = 102, Name = "Heater-2 Cont.",         Type = IoType.DigitalOutput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 4, SlaveId = 4, Address = 103, Name = "Blower motor-1 Cont.",   Type = IoType.DigitalOutput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 5, SlaveId = 4, Address = 104, Name = "Blower motor-2 Cont.",   Type = IoType.DigitalOutput });
        IoPoints.Add(new PlcIoPoint { SerialNumber = 6, SlaveId = 4, Address = 105, Name = "Exhaust Blower Motor",   Type = IoType.DigitalOutput });
        //IoPoints.Add(new PlcIoPoint { SerialNumber = 7, SlaveId = 4, Address = 400, Name = "Blower-1 ON Command",    Type = IoType.DigitalOutput });
        //IoPoints.Add(new PlcIoPoint { SerialNumber = 8, SlaveId = 4, Address = 401, Name = "Blower-1 OFF Command",   Type = IoType.DigitalOutput });
        //IoPoints.Add(new PlcIoPoint { SerialNumber = 9, SlaveId = 4, Address = 402, Name = "Blower-2 ON Command",    Type = IoType.DigitalOutput });
        //IoPoints.Add(new PlcIoPoint { SerialNumber = 10, SlaveId = 4, Address = 403, Name = "Blower-2 OFF Command",  Type = IoType.DigitalOutput });
        //IoPoints.Add(new PlcIoPoint { SerialNumber = 11, SlaveId = 4, Address = 404, Name = "Heater-1 ON Command",   Type = IoType.DigitalOutput });
        //IoPoints.Add(new PlcIoPoint { SerialNumber = 12, SlaveId = 4, Address = 405, Name = "Heater-1 OFF Command",  Type = IoType.DigitalOutput });
        //IoPoints.Add(new PlcIoPoint { SerialNumber = 13, SlaveId = 4, Address = 406, Name = "Heater-2 ON Command",   Type = IoType.DigitalOutput });
        //IoPoints.Add(new PlcIoPoint { SerialNumber = 14, SlaveId = 4, Address = 407, Name = "Heater-2 OFF Command",  Type = IoType.DigitalOutput });
    }

    // ???????????????????????????????????????????????????????????????????
    //  Slave Configs — each register/coil listed individually
    // ???????????????????????????????????????????????????????????????????

    private void InitializeSlaveConfigs()
    {
        // ?? Slave 1: MFM Meter (RTU on COM1) ??
        //SlaveConfigs.Add(new SlaveDeviceConfig
        //{
        //    SlaveId = 1,
        //    Name = "MFM Meter",
        //    ConnectionType = ModbusConnectionType.Rtu,
        //    PortName = "COM1",
        //    BaudRate = 9600,
        //    PollIntervalMs = 2000,
        //    HoldingRegisters =
        //    [
        //        new(3000, "Voltage R"),
        //        new(3002, "Voltage Y"),
        //        new(3004, "Voltage B"),
        //        new(3010, "Current R"),
        //        new(3012, "Current Y"),
        //        new(3014, "Current B"),
        //        new(3054, "Total Power kW"),
        //    ]
        //});

        //// ?? Slave 2: Zone 1 Temperature Controller (RTU on COM1) ??
        //SlaveConfigs.Add(new SlaveDeviceConfig
        //{
        //    SlaveId = 2,
        //    Name = "Zone 1 Controller",
        //    ConnectionType = ModbusConnectionType.Rtu,
        //    PortName = "COM6",
        //    BaudRate = 9600,
        //    PollIntervalMs = 1000,
        //    HoldingRegisters =
        //    [
        //        new(0x1000, "Zone 1 PV (Temperature)"),
        //        new(0x1001, "Zone 1 SV (Setpoint)"),
        //        new(0x1002, "Zone 1 Output %"),
        //    ]
        //});

        //// ?? Slave 3: Zone 2 Temperature Controller (RTU on COM1) ??
        //SlaveConfigs.Add(new SlaveDeviceConfig
        //{
        //    SlaveId = 3,
        //    Name = "Zone 2 Controller",

        //    ConnectionType = ModbusConnectionType.Rtu,
        //    PortName = "COM1",
        //    BaudRate = 9600,
        //    PollIntervalMs = 1000,
        //    HoldingRegisters =
        //    [
        //        new(0x1000, "Zone 2 PV (Temperature)"),
        //        new(0x1001, "Zone 2 SV (Setpoint)"),
        //        new(0x1002, "Zone 2 Output %"),
        //    ]
        //});

        // ?? Slave 4: PLC (Omron FINS TCP) — all digital I/O ??
        SlaveConfigs.Add(new SlaveDeviceConfig
        {
            SlaveId = 4,
            Name = "PLC",
            ConnectionType = ModbusConnectionType.OmronFinsTcp,
            IpAddress = "192.168.250.1",
            TcpPort = 9600,


            PollIntervalMs = 1000,
            Coils =
            [
                // Digital Inputs (PLC input coils)
                new(0,  "Single Phase Preventer"),
                new(1,  "Emergency Switch"),
                new(2,  "Door Limit Switch Close"),
                new(3,  "Electrical Blower motor-1"),
                new(4,  "Electrical Blower motor-2"),
                new(5,  "VFD-1 Rotary Motor"),
                new(6,  "VFD-1 Trolley Motor"),
                new(7,  "Door Limit Switch Open"),
                new(8,  "Trolley IN"),
                new(9,  "Trolley OUT"),
                new(10, "Zone-1 Temp. Safety"),
                new(11, "Zone-2 Temp. Safety"),
                new(12, "Blower-1 Cont. ON"),
                new(13, "Blower-2 Cont. ON"),
                new(14, "Heater-1 Cont. ON"),
                new(15, "Heater-2 Cont. ON"),
                new(16, "Exhaust Blower motor Cont. ON"),
                new(17, "Rotary Motor Cont. ON"),
                new(18, "Trolley Motor Cont. ON"),
                new(19, "Electrical Exhaust Blower Motor"),

                // Digital Outputs (PLC output coils)
                new(100, "Collection fault"),
                new(101, "Heater-1 Cont."),
                new(102, "Heater-2 Cont."),
                new(103, "Blower motor-1 Cont."),
                new(104, "Blower motor-2 Cont."),
                new(105, "Exhaust Blower Motor"),
                // NOTE: CIO400-407 removed - PLC firmware does not support these addresses
                // These addresses were causing socket timeout errors and connection pool exhaustion
                // Use D registers (D400-D403, D404-D407) instead for manual commands via HoldingRegisters
            ],
            HoldingRegisters =
            [
                new(100, "D100 - Zone 1 Temperature"),
                new(101, "D101 - Zone 2 Temperature"),
                new(102, "D102"),
                new(103, "D103"),
                new(104, "D104"),
                new(105, "D105"),
                new(106, "D106"),
                new(107, "D107"),
                new(108, "D108"),
                new(109, "D109"),
                new(110, "D110"),
                new(111, "D111"),
                new(112, "D112"),
                new(113, "D113"),
                new(114, "D114"),
                new(115, "D115"),
                new(116, "D116"),
                new(117, "D117"),
                new(118, "D118"),
                new(119, "D119"),
                new(120, "D120"),
                new(121, "D121"),
                new(122, "D122"),
                new(123, "D123"),
                new(124, "D124"),
                new(125, "D125"),
                new(126, "D126"),
                new(127, "D127"),
                new(128, "D128"),
                new(129, "D129"),
                new(130, "D130"),
                new(301, "D301 - Step 1 Temperature"),
                new(302, "D302 - Step 1 Time"),
                new(303, "D303 - Step 2 Temperature"),
                new(304, "D304 - Step 2 Time"),
                new(305, "D305 - Step 3 Temperature"),
                new(306, "D306 - Step 3 Time"),
                new(307, "D307 - Step 4 Temperature"),
                new(308, "D308 - Step 4 Time"),
                new(309, "D309 - Step 5 Temperature"),
                new(310, "D310 - Step 5 Time"),
                new(311, "D311 - Ramp Rate"),
                new(312, "D312 - Soak Time"),
                new(313, "D313 - Zone 1 Safety Temperature"),
                new(314, "D314 - Zone 2 Safety Temperature"),
                new(315, "D315 - Current Process Step"),
                new(400, "D400 - Zone 1 Temp Setpoint"),
                new(401, "D401 - Zone 2 Temp Setpoint"),
                new(402, "D402 - Zone 1 Safety Temperature"),
                new(403, "D403 - Zone 2 Safety Temperature"),
            ],
        });
    }

    // ???????????????????????????????????????????????????????????????????
    //  Register Mapping — called per-address from the polling service
    // ???????????????????????????????????????????????????????????????????

    /// <summary>
    /// Maps a single holding register value from a slave into the correct typed property.
    /// Called on the UI dispatcher thread.
    /// </summary>
    public void UpdateRegisterValue(int slaveId, int address, ushort rawValue)
    {
        switch (slaveId)
        {
            case 1: // MFM Meter
                switch (address)
                {
                    case 3000: VoltageR = rawValue / 10.0; break;
                    case 3002: VoltageY = rawValue / 10.0; break;
                    case 3004: VoltageB = rawValue / 10.0; break;
                    case 3010: CurrentR = rawValue / 100.0; break;
                    case 3012: CurrentY = rawValue / 100.0; break;
                    case 3014: CurrentB = rawValue / 100.0; break;
                    case 3054: TotalPowerKw = rawValue / 10.0; break;
                }
                break;

            case 2: // Zone 1 Controller
                switch (address)
                {
                    case 0x1000: Zone1Temperature = rawValue / 10.0; break;
                    case 0x1001: Zone1Setpoint = rawValue / 10.0; break;
                    case 0x1002: Zone1Output = rawValue / 10.0; break;
                }
                break;

            case 3: // Zone 2 Controller
                switch (address)
                {
                    case 0x1000: Zone2Temperature = rawValue / 10.0; break;
                    case 0x1001: Zone2Setpoint = rawValue / 10.0; break;
                    case 0x1002: Zone2Output = rawValue / 10.0; break;
                }
                break;

            case 4: // PLC (Omron FINS TCP) — D register values
                switch (address)
                {
                    case 120: Zone1Temperature = rawValue; break; // D120 — Zone 1 PV
                    case 121: Zone2Temperature = rawValue; break; // D121 — Zone 2 PV
                    case 102: Zone1Setpoint    = rawValue; break; // D102 — Zone 1 SV
                    case 103: Zone2Setpoint    = rawValue; break; // D103 — Zone 2 SV
                    case 100: Zone1Output      = rawValue; break; // D104 — Zone 1 Output %
                    case 101: Zone2Output      = rawValue; break; // D105 — Zone 2 Output %
                    case 400: Zone1Setpoint    = rawValue; break; // D400 — Manual Zone 1 Setpoint
                    case 401: Zone2Setpoint    = rawValue; break; // D401 — Manual Zone 2 Setpoint
                    case 402: Zone1SafetyTemperature = rawValue; break; // D402 — Manual Zone 1 Safety Temperature
                    case 403: Zone2SafetyTemperature = rawValue; break; // D403 — Manual Zone 2 Safety Temperature
                    case 315: CurrentProcessStep = rawValue == 0 ? (int?)null : (int)rawValue; break; // D315 — Current Process Step
                    // D106–D130: reserved for future use
                }
                break;
        }
    }

    /// <summary>
    /// Maps a single coil value from a slave into the matching IoPoint.
    /// The IoPoint.BoolValue update triggers the I/O page status circle
    /// and stamps TimeLastChanged automatically.
    /// Called on the UI dispatcher thread.
    /// </summary>
    public void UpdateCoilValue(int slaveId, int address, bool value)
    {
        var point = IoPoints.FirstOrDefault(p => p.SlaveId == slaveId && p.Address == address);
        if (point is not null)
            point.BoolValue = value;

        if (slaveId != 4)
            return;

        switch (address)
        {
            case 400:
                Blower1ManualStatus = value;
                break;
            case 401 when value:
                Blower1ManualStatus = false;
                break;
            case 402:
                Blower2ManualStatus = value;
                break;
            case 403 when value:
                Blower2ManualStatus = false;
                break;
            case 404:
                Heater1ManualStatus = value;
                break;
            case 405 when value:
                Heater1ManualStatus = false;
                break;
            case 406:
                Heater2ManualStatus = value;
                break;
            case 407 when value:
                Heater2ManualStatus = false;
                break;
        }
    }
}
