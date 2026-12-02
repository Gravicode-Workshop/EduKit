# EduKit v1.0 — Manufacturing, Assembly & DFM Guide

**Board Name:** EduKit v1.0  
**Signature:** Design by Gravicode Studios  
**Target Fabs:** JLCPCB (Standard PCB + Economic/Standard PCBA) & PCBWay  

---

## 1. PCB Fabrication Specifications (JLCPCB & PCBWay)

Upload [`manufacturing/EduKit_v1_Gerbers_JLCPCB.zip`](../manufacturing/EduKit_v1_Gerbers_JLCPCB.zip) directly to JLCPCB or PCBWay and apply the following fabrication parameters:

| Parameter | Recommended Production Setting | Budget Classroom Alternative |
| :--- | :--- | :--- |
| **Layers** | 2 Layers (`F.Cu`, `B.Cu`) | 2 Layers |
| **Dimensions** | `120.0 mm × 100.0 mm` (Robot Mascot contour) | `120.0 mm × 100.0 mm` |
| **Base Material** | FR-4 TG135–TG140 | FR-4 TG135 |
| **PCB Thickness** | `1.6 mm` | `1.6 mm` |
| **Copper Weight** | `1 oz` (35 µm) outer layers | `1 oz` |
| **Solder Mask Color** | **Blue** (premium educational contrast) | Blue / Green / Matte Black |
| **Silkscreen Color** | **White** (or **JLCPCB Multi-Color UV Silkscreen**) | White |
| **Surface Finish** | **ENIG-RoHS** (flattest for `QFN/LGA` `BMP280`, `AHT20`, `MK1`) | Lead-Free HASL |
| **Min Trace / Space** | `0.15 mm / 0.15 mm` (~6 mil / 6 mil) | Exceeds 5 mil fab limit |
| **Min Via Size / Drill** | `0.50 mm OD / 0.30 mm Drill` (`0.10 mm` annular ring) | Exceeds 0.30 mm standard limit |
| **Board Outline / Milling** | Smooth C1-continuous rounded contour (`R8–R10 mm`, no sharp edges) | Individual route (no V-cut needed) |
| **Confirm Production File** | Optional (verify `Edge.Cuts` mascot ears & antenna crest) | — |
| **Remove Order Number** | Specify Location (`B.SilkS` under `BT1` battery holder) | Yes |

---

## 2. Educational Color-Coding Strategy (Two Production Options)

To keep the board beginner-friendly **and** within the **< $20 USD** BOM target, EduKit v1.0 supports two color-coding production paths:

| Zone | Color | Included Peripherals |
| :--- | :---: | :--- |
| **POWER** | **RED** | `J1` USB-C, `J2` 5V Ext, `J3` JST-PH Battery, `J13` VMOT Ext, `SW3` Power Switch, `BT1` 18650 |
| **COMMUNICATION** | **BLUE** | `J21` I2C Grove, `J22` UART2 Grove, `J23` SPI, `J24/J25` GPIO Breakouts, `J4` 16×2 LCD |
| **SENSORS** | **GREEN** | `U8` AHT20, `U9` BMP280, `U10` LM75B, `R33` LDR, `MK1` Mic, `BZ1` Buzzer, `J6..J12`, `J26` |
| **ACTUATORS** | **YELLOW** | `LED1..LED8` WS2812B Ring, `J5` Strip, `J14/J15` DC Motors, `J16` Stepper, `J17/J18` Servos, `J19` PWM, `J20` Relay |

- **Option A — Lowest Cost (< $20 BOM):** Standard Blue soldermask + crisp White silkscreen with clear `[RED] POWER`, `[BLUE] COMM`, `[GREEN] SENSORS`, `[YELLOW] ACTUATORS` boxed labels **paired with color-coded 2.54 mm male/female pin header housings** (Red, Blue, Green, Yellow plastic shrouds).
- **Option B — Premium Classroom Edition (JLCPCB Multi-Color Silkscreen):** The KiCad PCB includes dedicated color-zone perimeter frames on `User.Drawings` (`Dwgs.User`) that map directly onto JLCPCB's full-color UV silkscreen service on white or blue substrate.

---

## 3. SMT Assembly Setup (JLCPCB PCBA)

EduKit v1.0 is optimized for **Single-Sided Top SMT Assembly** to avoid double-sided reflow surcharge:

- **Top Layer (`F.Cu`) — Machine SMT (149 components):** All ICs (`U1..U15`, `MK1`), 8× `WS2812B`, `USB-C J1`, PTC fuses `F1, F2`, MOSFETs/BJTs (`Q1..Q3, Q5..Q10`), Schottky diodes (`D1, D2, D7..D10`), 0805 status LEDs (`D3..D6, D11`), and all 0805/1206 passives (`R*`, `C*`).
- **Bottom Layer (`B.Cu`) — Hand / Wave Post-Solder (1 component):** `BT1` (`Keystone 1042` 18650 battery holder) is placed centrally on the back side so the front remains clean and child-friendly. Because it is the *only* bottom-side component, exclude `BT1` from machine SMT and solder it during the THT phase (39 THT parts + `BT1`) to save ~$15–$25 double-sided setup fee per batch!

### Files to Upload to JLCPCB PCBA
1. **Gerbers:** [`manufacturing/EduKit_v1_Gerbers_JLCPCB.zip`](../manufacturing/EduKit_v1_Gerbers_JLCPCB.zip)
2. **BOM:** [`manufacturing/EduKit_v1_BOM_JLCPCB.csv`](../manufacturing/EduKit_v1_BOM_JLCPCB.csv)
3. **CPL (Pick & Place):** [`manufacturing/EduKit_v1_CPL_JLCPCB.csv`](../manufacturing/EduKit_v1_CPL_JLCPCB.csv)

### Critical Orientation Checks in JLCPCB 3D Placement Preview
Before confirming a PCBA order, inspect the JLCPCB online placement viewer for these polarized parts (rotation offsets are already pre-compensated in `EduKit_v1_CPL_JLCPCB.csv`):
- `U2` (`ESP32-WROOM-32E`): PCB antenna must protrude upward into the robot's top antenna crest (`Y = 0..8 mm`).
- `J1` (`TYPE-C-31-M-12`): Receptacle mouth faces outward on the left robot ear (`X = 0 mm`).
- `U8` (`AHT20`), `U9` (`BMP280`), `MK1` (`SPM0687LR5H-1`): Verify Pin-1 dot matches the chamfered/dotted corner in `EduKit_v1_Assembly_Top.pdf`.
- `D1, D2, D7, D8, D9, D10` (`SS34`) & `D3..D6, D11` (`0805 LEDs`): Cathode band matches the silkscreen bar (`+180°` applied in CPL).
- `LED1..LED8` (`WS2812B`): Notched corner (Pin 3 `GND`) matches courtyard/silkscreen mark (`+180°` applied in CPL).
- `MK1` (`SPM0687LR5H-1` Bottom-Port MEMS Mic): **Do NOT wash PCB with ultrasonic cleaner or allow flux into the acoustic hole** (`0.9 mm` bottom port). Use no-clean solder paste!

---

## 4. Through-Hole (THT) Hand-Assembly Order

Assemble remaining through-hole parts in **lowest-to-tallest** order for flat soldering on a silicone mat (refer to [`manufacturing/EduKit_v1_Assembly_Top.pdf`](../manufacturing/EduKit_v1_Assembly_Top.pdf) and [`manufacturing/EduKit_v1_Assembly_Bottom.pdf`](../manufacturing/EduKit_v1_Assembly_Bottom.pdf)):

1. **Tactile Buttons (`SW1, SW2, SW4, SW5, SW6, SW7`)** — snap into holes, solder flush.
2. **Slide Power Switch (`SW3`)** — verify straight alignment on left shoulder.
3. **Color-Coded 2.54 mm Pin Headers (`J4..J7, J12, J16..J20, J23..J26`)** — tack 1 pin, confirm vertical 90°, solder remaining pins.
4. **JST-PH 2.0 mm Shrouded Headers (`J3, J8, J9, J10, J11, J21, J22`)** — confirm polarization slot matches silkscreen notch.
5. **100 µF Electrolytic Bulk Capacitor (`C29`)** — verify `+` long lead matches square pad.
6. **3.5 mm Screw Terminal Blocks (`J2, J13, J14, J15`)** — wire entry openings must face outward toward the board edge.
7. **Passive Buzzer (`BZ1`) & `GL5528` LDR (`R33`)** — check `+` polarity on `BZ1`; leave `R33` raised ~3 mm above PCB for light exposure.
8. **Rotary Potentiometer (`RV1`) & EC11 Rotary Encoder (`SW8`)** — solder mechanical mounting tabs first for firm mechanical anchor.
9. **0.96" SSD1306 OLED Display (`DS1` — Robot Face)** — recommended to mount via a **4-pin female header + M2 nylon standoffs** so classrooms can replace a cracked OLED screen in seconds without desoldering!
10. **2-Axis Thumb Joystick Module (`U16`)** — solder 5-pin header (`GND, +3V3, VRX, VRY, SW`).
11. **Back-Side 18650 Battery Holder (`BT1` — Keystone 1042)** — flip PCB over, seat the 3 NPTH mechanical alignment bosses into the PCB, confirm `+` and `-` polarity markings match the back silkscreen (`18650 + / -`), and solder the two large pads generously with a wide chisel tip (350 °C).

---

## 5. Design for Manufacturing (DFM) Verification Checklist

| DFM Rule / Check | EduKit v1.0 Implementation | Fab Minimum (JLCPCB/PCBWay) | Status |
| :--- | :--- | :--- | :---: |
| Minimum Copper Width | `0.15 mm` min (`0.20 mm` signal, `0.30 mm` power, `0.45 mm` high-current) | `0.127 mm` (5 mil) | PASS |
| Minimum Copper Clearance | `0.15 mm` trace-to-trace / trace-to-pad | `0.127 mm` (5 mil) | PASS |
| Copper-to-Edge Clearance | `>= 0.35 mm` around entire Robot Mascot contour | `0.30 mm` | PASS |
| Via Size & Annular Ring | `0.50 mm` pad / `0.30 mm` drill (`0.10 mm` ring); ESP32 thermal vias `0.20 mm` | `0.45 mm / 0.25–0.30 mm` | PASS |
| RF Antenna Keepout | Zero copper (`F.Cu` & `B.Cu`) inside `X=48.5..71.5 mm, Y=0..8.1 mm` crest + GND pour pulled back to `Y >= 11.2 mm` | Per Espressif HW Guide | PASS |
| Back-Side Battery Clearance | `BT1` sits over an SMD-only front zone; zero THT solder leads beneath 18650 cell body; all 3 NPTH bosses clear of components | Zero short risk | PASS |
| MEMS Mic Acoustic Port | `MK1` (`78.5, 31.0 mm`) positioned outside `BT1` footprint (`Y=36.6..58.4 mm`) so battery never occludes bottom sound port | Unobstructed acoustic path | PASS |
| Component Package Choice | 0805 passives (easy visual inspection & classroom rework); zero BGA / zero 0201 / zero 0402 | High SMT yield (>99.5%) | PASS |
| Child Safety & Mechanical | 120×100 mm rounded Robot Mascot (`R8–R10 mm` corners), zero sharp points, 4× M3 mounting holes (`H1..H4`), soldermask-insulated touch pads (`TP1..TP4`) | Classroom safe | PASS |

---

## 6. First Power-On & Classroom Bring-Up Procedure

Perform these steps in order on every freshly assembled board before handing it to students:

1. **Cold Resistance Check (Power OFF, No Battery, No USB):**
   - Measure `+3V3` to `GND` (> 1 kΩ), `+5V` to `GND` (> 1 kΩ), `VBAT_PROT` to `GND` (> 5 kΩ).
2. **USB-C Power Rail Check:**
   - Ensure `SW3` is **OFF**, plug in USB-C cable (`J1`), confirm no heat/smoke.
   - Slide `SW3` to **ON** -> Green `PWR` LED (`D5`) turns ON.
   - Verify `+5V` = `4.85 – 5.15 V`, `+3V3` = `3.25 – 3.35 V` on `J24`.
3. **Battery Charging & Low-Battery Indicator Check:**
   - Insert a protected or standard `18650` cell (or 3.7V LiPo on `J3`) observing `+ / -` silkscreen polarity.
   - With USB-C connected: Red `CHRG` LED (`D3`) illuminates while charging; Green `FULL` LED (`D4`) turns ON at `4.20 V`.
   - Unplug USB-C; with a bench supply at `J3` swept down below **`3.42 V`**, verify Red `LOW_BAT` LED (`D6`) illuminates cleanly via `TL431` (`U7`) comparator.
4. **USB-UART Enumeration & Flashing:**
   - Verify `CH340C` appears as a COM port on Windows/macOS/Linux.
   - Run `nanoff --target ESP32_REV0 --serialport COMx --update` — verify automatic reset/bootloader entry without touching `SW1/SW2`.
5. **Self-Test Firmware Verification:**
   - Deploy [`firmware/EduKitSelfTest/Program.cs`](../firmware/EduKitSelfTest/Program.cs).
   - Confirm Debug console reports **`FOUND`** on all 7 onboard I2C addresses (`0x20, 0x38, 0x3C, 0x40, 0x48, 0x49, 0x76`), plays the 4-note startup chime on `BZ1`, and prints live `VBAT`, `LM75B`, `LDR`, `POT`, `JoyY`, `Mic`, and `D-Pad` states.
