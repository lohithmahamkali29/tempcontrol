# PLC Handoff Summary — TempControl

This is the short handoff version for the PLC programmer.

---

## PLC Connection Used by the Software

- **Protocol:** Omron `FINS/TCP`
- **PLC IP:** `192.168.250.1`
- **Port:** `9600`
- **Software slave id:** `4`

---

## D Registers Used by the Software

### Main runtime values

| D Register | Purpose in software |
|---|---|
| `D102` | Zone 1 setpoint runtime mapping |
| `D103` | Zone 2 setpoint runtime mapping |
| `D104` | Zone 1 output / job PV |
| `D105` | Zone 2 output / job PV |
| `D120` | Zone 1 process value |
| `D121` | Zone 2 process value |

### Run / Stop command

| D Register | Value | Meaning |
|---|---:|---|
| `D300` | `1` | Run started |
| `D300` | `0` | Run stopped |

### Current process step display

| D Register | Value | Meaning |
|---|---:|---|
| `D315` | `1–5` | Current active step number shown in nav bar |
| `D315` | `0` | No active step — nav bar shows `--` |

### Settings page writes

| D Register | Field |
|---|---|
| `D301` | Step 1 Temp |
| `D302` | Step 1 Time |
| `D303` | Step 2 Temp |
| `D304` | Step 2 Time |
| `D305` | Step 3 Temp |
| `D306` | Step 3 Time |
| `D307` | Step 4 Temp |
| `D308` | Step 4 Time |
| `D309` | Step 5 Temp |
| `D310` | Step 5 Time |
| `D311` | Ramp Rate |
| `D312` | Soak Time |
| `D313` | Zone 1 Safety Temp |
| `D314` | Zone 2 Safety Temp |

### Manual page writes

| D Register | Field |
|---|---|
| `D400` | Zone 1 Temp Set Point |
| `D401` | Zone 2 Temp Set Point |
| `D402` | Zone 1 Safety Temperature |
| `D403` | Zone 2 Safety Temperature |

---

## CIO Bits Used by the Software

### Input / feedback bits

| Logical Address | CIO Bit | Signal |
|---:|---|---|
| `0` | `CIO0.0` | Single Phase Preventer |
| `1` | `CIO0.1` | Emergency Switch |
| `2` | `CIO0.2` | Door Limit Switch Close |
| `3` | `CIO0.3` | Electrical Blower motor-1 |
| `4` | `CIO0.4` | Electrical Blower motor-2 |
| `5` | `CIO0.5` | VFD-1 Rotary Motor |
| `6` | `CIO0.6` | VFD-1 Trolley Motor |
| `7` | `CIO0.7` | Door Limit Switch Open |
| `8` | `CIO0.8` | Trolley IN |
| `9` | `CIO0.9` | Trolley OUT |
| `10` | `CIO0.10` | Zone-1 Temp. Safety |
| `11` | `CIO0.11` | Zone-2 Temp. Safety |
| `12` | `CIO0.12` | Blower-1 Cont. ON |
| `13` | `CIO0.13` | Blower-2 Cont. ON |
| `14` | `CIO0.14` | Heater-1 Cont. ON |
| `15` | `CIO0.15` | Heater-2 Cont. ON |
| `16` | `CIO1.0` | Exhaust Blower motor Cont. ON |
| `17` | `CIO1.1` | Rotary Motor Cont. ON |
| `18` | `CIO1.2` | Trolley Motor Cont. ON |
| `19` | `CIO1.3` | Electrical Exhaust Blower Motor |

### Output status bits

| Logical Address | CIO Bit | Signal |
|---:|---|---|
| `100` | `CIO100.0` | Collection fault |
| `101` | `CIO100.1` | Heater-1 Cont. |
| `102` | `CIO100.2` | Heater-2 Cont. |
| `103` | `CIO100.3` | Blower motor-1 Cont. |
| `104` | `CIO100.4` | Blower motor-2 Cont. |
| `105` | `CIO100.5` | Exhaust Blower Motor |

### Manual command bits

| Logical Address | CIO Bit | Function |
|---:|---|---|
| `400` | `CIO400.0` | Blower-1 ON |
| `401` | `CIO400.1` | Blower-1 OFF |
| `402` | `CIO400.2` | Blower-2 ON |
| `403` | `CIO400.3` | Blower-2 OFF |
| `404` | `CIO400.4` | Heater-1 ON |
| `405` | `CIO400.5` | Heater-1 OFF |
| `406` | `CIO400.6` | Heater-2 ON |
| `407` | `CIO400.7` | Heater-2 OFF |

---

## Alarm Signals Used by the App

### Alarm when ON
- `CIO0.10` → Zone 1 Temp Safety
- `CIO0.11` → Zone 2 Temp Safety

### Alarm when OFF
- `CIO0.0` → Single Phase Preventer
- `CIO0.1` → Emergency Switch
- `CIO0.2` → Door Limit Switch Close
- `CIO0.3` → Electrical Blower motor-1
- `CIO0.4` → Electrical Blower motor-2
- `CIO1.0` → Exhaust Blower motor Cont. ON
- `CIO1.3` → Electrical Exhaust Blower Motor

---

## Important Conflicts To Confirm Today

1. **Setpoint addresses**
   - runtime software mapping uses `D102` / `D103`
   - manual page writes `D400` / `D401`

2. **Safety temperature addresses**
   - settings page writes `D313` / `D314`
   - manual page writes `D402` / `D403`
   - runtime readback currently uses `D402` / `D403`

3. **Settings readback**
   - `D301–D314` are written by the app
   - software config also polls them
   - but current runtime mapping does not fully map those polled values back into app properties

---

## Give This To PLC Programmer

Please confirm with the PLC programmer:

- final setpoint addresses
- final safety temperature addresses
- final holding register for the `Current Step` nav-bar display
- whether `D301–D314` are the approved final settings addresses
- that `D300` is used as the run/stop handshake register
- that `CIO400.0–CIO400.7` are the manual command bits

---

## Related Detailed File

For the full software-audited version, see:
- `Assets\PlcRegisterMap.md`
