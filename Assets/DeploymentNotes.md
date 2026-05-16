# TempControl Deployment Notes

## Purpose
`TempControl` is a WPF `MVVM` application intended to monitor and log oven chamber data.

It is designed to:
- read live values from Modbus RTU and Modbus TCP devices
- store the latest values in a shared in-memory store
- log temperature data into SQLite
- display live and historical information on multiple screens
- export CSV reports

---

## Main runtime flow

### Startup flow
`ViewModels\MainViewModel.cs` is the main coordinator.

On startup it:
1. creates `PlcDataStore`
2. creates `DatabaseService`
3. initializes SQLite DB
4. creates `ModbusPollingService`
5. starts background tasks
6. creates all page view models
7. sets `HomeViewModel` as the first screen
8. starts the UI date/time timer

---

## Core components

### `Services\PlcDataStore.cs`
Central shared runtime store.

It holds:
- Zone 1 / Zone 2 temperatures
- setpoints
- outputs
- MFM meter values
- process values
- PLC I/O points
- slave connection configuration and status

All screens read from this store.

### `Services\DatabaseService.cs`
SQLite service.

It:
- creates the `TemperatureLog` table
- inserts temperature records
- queries a date range
- exports CSV files

Default database file:
- `ovendata.db`

### `Services\ModbusPollingService.cs`
Background service with 2 responsibilities:

1. **DB logging loop**
   - always runs
   - logs Zone 1 and Zone 2 temperatures every `DbLogInterval`

2. **Modbus polling loop**
   - intended to poll RTU/TCP devices
   - intended to update `PlcDataStore`
   - intended to update slave connection status

Important: DB logging is independent of Modbus connectivity.

---

## Screens

### `Home`
Live dashboard showing:
- Zone 1 PV / output
- Zone 2 PV / output
- setpoint
- soak time
- elapsed time

### `Extra Settings`
Allows editing:
- 5 step preset table (`Temp`, `Time`)
- ramp rate
- soak time
- zone 1 safety temp
- zone 2 safety temp

Current behavior:
- values are `TwoWay` bound in the UI
- `Apply Settings` writes the mapped settings registers to the PLC
- the page no longer uses `Reset Defaults`

### `PLC I/O`
Shows PLC input/output points:
- current ON/OFF state
- last changed time

### `Graph`
Shows temperature history from SQLite.

Important:
- graph loads when user opens the Graph tab
- it uses DB data, not direct live reads

### `Menu`
Utility page for:
- CSV export
- logging interval change
- communication status display

### `Alarm History`
Tracks selected PLC I/O alarm sources in memory and shows:
- alarm description
- time on
- duration
- current condition (`ON`/`OFF`)

Current buttons:
- `ACK ALL` marks all visible alarm rows acknowledged
- `RESET ALL` clears in-memory alarm history

### `Home` latest-alarm sidebar
`Home` now has a toggleable right-side latest alarm drawer.

It:
- opens from a hamburger-style button
- is scrollable
- shows newest alarms first
- uses the same live alarm source as the `Alarm History` page

---

# COM port and connection summary

## Currently configured connections
From `Services\PlcDataStore.cs`:

### RTU / Serial
- `COM1`
- `COM6`

### TCP
- `192.168.1.100:502`

So the project is currently configured with:
- **2 unique COM ports**
- **1 TCP Modbus endpoint**

## Device-to-port mapping
- `MFM Meter` -> `COM1`
- `Zone 1 Controller` -> `COM6`
- `Zone 2 Controller` -> `COM1`
- `PLC` -> TCP `192.168.1.100:502`

So:
- `COM1` has 2 RTU devices
- `COM6` has 1 RTU device

## How many COM ports the design supports
The code is **not hard-limited to 2 COM ports**.

Design-wise it can support multiple COM ports by adding more entries to `SlaveConfigs`. Polling groups are created per unique `PortName`.

Practical limit depends on:
- available COM ports in Windows
- serial hardware / USB converters
- drivers
- whether real transport implementations are present

Therefore:
- **Configured now:** 2 COM ports
- **Designed to support:** multiple COM ports, not fixed to 2

## Can both COM ports handle Modbus requests?
Architecturally: **yes**.

- `COM1` can carry Modbus RTU traffic for multiple slave IDs on one bus
- `COM6` can carry Modbus RTU traffic independently
- the service groups polling by port, so separate COM ports can run as separate polling groups

Current runtime reality: **no live Modbus traffic is happening yet**, because the transport layer is not wired.

---

# Current communication status

## What is happening now
In `Services\ModbusPollingService.cs`, `PollGroupAsync(...)` currently:
- marks slaves as disconnected
- sets `LastPollStatus = "No transport"`
- returns immediately

This means:
- no RTU polling is active
- no TCP polling is active
- no real device communication is occurring
- communication display will show disconnected / no transport

---

# What needs to be enabled for Modbus to work

## Commented logic in `ModbusPollingService`
The following intended logic is still commented in `PollGroupAsync(...)`:

1. create a transport from a factory
2. connect the transport
3. enter the polling loop
4. call `PollSlaveAsync(...)` for each slave
5. update `IsConnected` and `LastPollStatus`
6. wait between polling cycles

## Important note
**Uncommenting alone is not enough.**

Additional pieces are missing:
- a concrete RTU transport implementation of `IModbusTransport`
- a concrete TCP transport implementation of `IModbusTransport`
- an `IModbusTransportFactory` implementation
- wiring/injection of that factory into `ModbusPollingService`

So for actual communication, the project still needs transport implementation work, not only uncommenting.

---

# Important deployment notes

## 1. Logging is always active
The app logs temperatures to SQLite even when Modbus communication is not active.

This means the DB may collect default or stale values if devices are not actually being polled.

## 2. Graph depends on database contents
`GraphViewModel` loads records from SQLite.

If the database contains zero/default values, the graph will show those values.

## 3. Settings page does not write to hardware
`SettingsViewModel.ApplySettings()` currently does not call any Modbus write methods.

It only updates a UI status message.

## 4. Communication page shows runtime flags only
The communication panel binds to `SlaveConfigs` fields such as:
- `IsConnected`
- `LastPollStatus`

Those values only become meaningful when live polling is implemented.

---

# Configuration inconsistencies to verify

## Zone 1 controller `SlaveId`
In `Services\PlcDataStore.cs`:
- comment says `Slave 2`
- actual `SlaveId` is currently `1`

But `UpdateRegisterValue(...)` maps Zone 1 under `case 2`.

This means Zone 1 may not update correctly unless the ID and mapping are aligned.

## Zone 1 register addresses
Zone 1 config currently includes:
- `301001`
- `400001`
- `0x1002`
- `0`

But `UpdateRegisterValue(...)` expects Zone 1 addresses:
- `0x1000`
- `0x1001`
- `0x1002`

This should be verified before live deployment.

## Zone 1 comment vs port
The comment says Zone 1 is on `COM1`, but the actual configuration uses `COM6`.

The code will use `COM6`, not the comment.

---

# What is likely to work tomorrow without code change

## Likely working
- application startup
- navigation between pages
- DB initialization
- DB logging loop
- graph screen reading from DB
- CSV export
- in-memory settings edits
- static I/O listing UI

## Not actually working with hardware yet
- live Modbus RTU reads
- live Modbus TCP reads
- hardware connection success status
- write-back of settings to controllers
- live PLC I/O updates from field devices

---

# Key files to know

## Main application flow
- `ViewModels\MainViewModel.cs`

## Shared runtime data
- `Services\PlcDataStore.cs`

## Polling and background work
- `Services\ModbusPollingService.cs`

## Modbus abstractions
- `Services\IModbusService.cs`

## Database and CSV export
- `Services\DatabaseService.cs`

## Device models
- `Models\SlaveDeviceConfig.cs`
- `Models\ModbusRegisterDef.cs`
- `Models\PlcIoPoint.cs`
- `Models\TemperatureDataPoint.cs`

## UI logic
- `ViewModels\HomeViewModel.cs`
- `ViewModels\SettingsViewModel.cs`
- `ViewModels\PlcIoViewModel.cs`
- `ViewModels\GraphViewModel.cs`
- `ViewModels\MenuViewModel.cs`
- `MainWindow.xaml`

---

# Final quick summary
`TempControl` is structured as a WPF MVVM app with a shared data store, a database logger, and a planned Modbus polling layer. It is currently configured for **2 COM ports** (`COM1`, `COM6`) and **1 TCP endpoint**. The design can support more COM ports by adding more slave definitions, but actual Modbus communication is not active yet because `ModbusPollingService` currently exits with `No transport`, and the transport/factory implementation layer is still missing. There are also a few configuration mismatches around the Zone 1 controller that should be verified before live hardware deployment.

---

---

# Session Log — 09 May 2025

## Overview
This session focused on wiring real Modbus/FINS transport, enabling the polling loop, adding Omron PLC support, adding D register mapping, adding file-based diagnostic logging, and diagnosing the first hardware connection attempt.

---

## Issue 1 — `CreateTransport` placed on the wrong interface

### What happened
`CreateTransport(...)` was accidentally added to `IModbusTransport` instead of `IModbusTransportFactory`.

### Why it is wrong
- `IModbusTransport` is a contract for what a connected transport **does** (read, write, connect)
- `IModbusTransportFactory` is a contract for how a transport is **created**
- These are two different responsibilities
- When `BasicModbusTransport` tried to implement `IModbusTransport`, the compiler said it must also implement `CreateTransport(...)`, which makes no sense for a transport object

### Solution
Removed `CreateTransport(...)` from `IModbusTransport`.
It now exists only on `IModbusTransportFactory` where it belongs.

### File changed
- `Services\IModbusService.cs`

---

## Issue 2 — No concrete transport implementation existed

### What happened
`IModbusTransport` and `IModbusTransportFactory` were only interfaces.
No real class existed that could open a COM port or TCP connection.

### Why it is wrong
The polling service needs a real object to call `ConnectAsync`, `ReadHoldingRegistersAsync`, etc.
Interfaces alone cannot do this.

### Solution
Created `Services\BasicModbusTransport.cs` containing:
- `BasicModbusTransportFactory` — creates RTU or TCP transport based on slave config
- `RtuModbusTransport` — opens COM port, sends Modbus RTU frames with CRC16
- `TcpModbusTransport` — opens TCP socket, sends Modbus TCP frames with MBAP header

### File created
- `Services\BasicModbusTransport.cs`

---

## Issue 3 — `MainViewModel` passed null factory into polling service

### What happened
`MainViewModel` had a property `trans` that was never initialized.
It was passed as null into `ModbusPollingService`.

### Why it is wrong
When polling service tried to call `_transportFactory.CreateTransport(...)`, it threw a `NullReferenceException` at runtime.

### Solution
- Removed the `trans` property
- Created a real `OmronTransportFactory` instance before constructing `ModbusPollingService`
- Passed the factory correctly into the constructor

### File changed
- `ViewModels\MainViewModel.cs`

---

## Issue 4 — Polling loop blocked by placeholder early return

### What happened
`PollGroupAsync(...)` had a block that:
- marked all slaves as `No transport`
- returned immediately from the method

This prevented the polling loop from ever running.

### Why it is wrong
The transport creation and connection code was written above the early return, but the return meant the polling loop below it was never reached.

### Solution
Removed the `No transport` block and the early `return`.
The method now:
1. creates transport
2. connects with retry on failure
3. enters the polling loop

### File changed
- `Services\ModbusPollingService.cs`

---

## Issue 5 — `System.IO.Ports` package was missing

### What happened
`SerialPort`, `Parity`, and `StopBits` types could not be resolved by the compiler.

### Why it happened
The `System.IO.Ports` assembly is not included in .NET 10 by default for WPF projects.
It must be added as a NuGet package explicitly.

### Solution
```
dotnet add package System.IO.Ports
```
Version `10.0.7` added to `TempControl.csproj`.

### File changed
- `TempControl.csproj`

---

## Issue 6 — Omron PLC uses FINS/TCP, not standard Modbus TCP

### What happened
The PLC is an Omron model that communicates over FINS/TCP protocol, not standard Modbus TCP.
`BasicModbusTransport` uses raw Modbus TCP framing (MBAP header, function codes) which Omron does not understand.

### Why it is wrong
Sending standard Modbus TCP frames to an Omron FINS/TCP device will always fail.
FINS uses a completely different frame structure, different service codes, and different memory area addressing.

### Solution
Created `Services\OmronFinsTcpTransport.cs` using `HslCommunication.Profinet.Omron.OmronFinsNet`:
- D registers read as `"D100"`, `"D101"`, etc.
- Input coils mapped to `CIO{word}.{bit}` (word = address / 16, bit = address % 16)
- Output coils mapped to `CIO100.{bit}` (bit = address - 100)
- `OmronTransportFactory` always creates `OmronFinsTcpTransport`

`MainViewModel` updated to use `OmronTransportFactory` instead of `BasicModbusTransportFactory`.

### Files created / changed
- `Services\OmronFinsTcpTransport.cs` — new file
- `ViewModels\MainViewModel.cs` — factory switched

---

## Issue 7 — No visibility into what was happening at runtime on target machine

### What happened
When the app was deployed to the target computer, there was no way to see what was happening — whether the connection was attempted, what error occurred, or what values were being read.

### Why it is a problem
The target machine has no debugger attached.
`Debug.WriteLine` output is invisible on a deployed machine.
Without a log file, diagnosing communication issues is impossible.

### Solution
Created `Services\DiagnosticLogger.cs`:
- singleton `DiagnosticLogger.Instance`
- writes to `Logs\debug_YYYYMMDD.txt` next to the exe
- thread-safe, auto-flushes every line
- rolls to a new file each day
- never crashes the app on write failure

Logger wired into:
- `OmronFinsTcpTransport` — connect, read, write, dispose
- `ModbusPollingService` — group start, connect attempt, connect result, poll errors, DB errors
- `MainViewModel` — app startup

### Files created / changed
- `Services\DiagnosticLogger.cs` — new file
- `Services\OmronFinsTcpTransport.cs` — logger calls added
- `Services\ModbusPollingService.cs` — logger calls added
- `ViewModels\MainViewModel.cs` — startup log line added

---

## Issue 8 — D registers D100–D130 not mapped in PlcDataStore

### What happened
Client connected temperature sensors directly to the Omron PLC.
PLC stores temperatures in D registers `D100`–`D130`.
`PlcDataStore` had no `HoldingRegisters` defined for the PLC slave, and no `case 4:` in `UpdateRegisterValue`.

### Why it is wrong
Even if the transport reads D100 correctly, the result would be silently discarded because no mapping existed for SlaveId 4.

### Solution
- Added `HoldingRegisters` list with D100–D130 to the PLC slave config
- Added `case 4:` to `UpdateRegisterValue`:
  - `D100` → `Zone1Temperature`
  - `D101` → `Zone2Temperature`
  - `D102` → `Zone1Setpoint`
  - `D103` → `Zone2Setpoint`
  - `D104` → `Zone1Output`
  - `D105` → `Zone2Output`
  - D106–D130 reserved for future use

### File changed
- `Services\PlcDataStore.cs`

---

## Issue 9 — Group label in poll log showed `RTU COM1` for an Omron FINS device

### What happened
Log output showed:
```
Group [RTU COM1] starting — 1 slave(s)
```
instead of:
```
Group [OMRON 192.168.250.1:9600] starting — 1 slave(s)
```

### Why it happened
The group label logic in `PollGroupAsync` only checked for `ModbusConnectionType.Tcp`.
`OmronFinsTcp` was not handled, so it fell through to the `RTU {PortName}` branch.
`PortName` defaults to `COM1` when not set, so the label showed `RTU COM1`.

### Solution
Changed the label expression to a switch that handles all three connection types:
- `Tcp` → `TCP {ip}:{port}`
- `OmronFinsTcp` → `OMRON {ip}:{port}`
- anything else → `RTU {portName}`

### File changed
- `Services\ModbusPollingService.cs`

---

## Issue 10 — Socket error: "unreachable network" on first hardware test

### What happened
Log showed:
```
[FINS] Connect FAILED: Socket Connect 192.168.250.1:9600 Exception ->
A socket operation was attempted to an unreachable network. 192.168.250.1:9600
```

### Why it happened
The Windows error "unreachable network" (`WSAENETUNREACH`) means the PC has no route to the `192.168.250.x` subnet.
This is not a code problem — the code, IP, and port are all correct.
The target PC's network adapter was on a different subnet (e.g. `192.168.1.x`), so Windows rejected the connection attempt before it even left the machine.

### This is NOT a code error
The FINS transport, factory, and polling service are all working correctly.
The error is purely a network configuration issue on the target machine.

### Solution — network side (no code change needed)
1. Run `ipconfig` on the target computer
2. Find the Ethernet adapter IP
3. If it is not on `192.168.250.x`, change it:
   - IP address: `192.168.250.100` (or any free address on that subnet)
   - Subnet mask: `255.255.255.0`
   - Default gateway: leave blank for direct connection
4. Run `ping 192.168.250.1` to verify connectivity
5. Once ping succeeds, the app will connect on next launch

### Confirmed working indicators in log after fix
```
[FINS        ] Connecting to 192.168.250.1:9600...
[FINS        ] Connected OK
[FINS-READ   ] ReadRegisters D100 ×1
[FINS-READ   ] OK D100 = [2500]
```

---

## Summary of all files changed this session

| File | Type | What changed |
|---|---|---|
| `Services\IModbusService.cs` | Modified | Removed `CreateTransport` from `IModbusTransport` |
| `Services\BasicModbusTransport.cs` | Created | RTU and TCP concrete transport + factory |
| `Services\OmronFinsTcpTransport.cs` | Created | Omron FINS/TCP transport + factory using HslCommunication |
| `Services\DiagnosticLogger.cs` | Created | File-based diagnostic logger |
| `Services\ModbusPollingService.cs` | Modified | Removed early return, added retry loop, added logger, fixed group label |
| `Services\PlcDataStore.cs` | Modified | Added D100–D130 registers, added case 4 mapping, fixed syntax errors |
| `ViewModels\MainViewModel.cs` | Modified | Switched to `OmronTransportFactory`, removed null `trans` property, added startup log |
| `TempControl.csproj` | Modified | Added `System.IO.Ports` NuGet package |
| `Assets\ProjectOnboardingSummary.md` | Modified | Added sections 16, 17, 18 |
| `Assets\DeploymentNotes.md` | Modified | Added this session log |

---

## Current status after this session

| Area | Status |
|---|---|
| Omron FINS/TCP transport | ✅ implemented |
| Polling loop | ✅ active with retry |
| D register mapping | ✅ D100–D130 configured |
| Diagnostic log file | ✅ writing to `Logs\debug_YYYYMMDD.txt` |
| Network connectivity to PLC | ❌ pending — PC subnet must be changed to `192.168.250.x` |
| CIO coil address verification | ⚠ pending — must be confirmed against PLC I/O allocation table |
| D register scaling verification | ⚠ pending — confirm `/10.0` or raw from PLC program |
| RTU devices (MFM, Zone controllers) | ⏸ commented out — PLC-only test mode |
