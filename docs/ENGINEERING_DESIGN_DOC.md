# EduKit v1.0 — Complete Engineering Design Document (EDD)

| Field | Specification |
| :--- | :--- |
| **Board Name** | **EduKit v1.0** |
| **Signature / Brand** | **Design by Gravicode Studios** |
| **MCU Platform** | `ESP32-WROOM-32E` (WiFi 802.11 b/g/n + Bluetooth Classic + BLE, `.NET nanoFramework` ready) |
| **Board Form Factor** | 2-Layer Robot Mascot PCB, `120.0 mm × 100.0 mm`, rounded child-safe perimeter (`R8–R10 mm`), 4× M3 mounting holes |
| **Target Audience** | Elementary / Junior High / High School / University Students, Makers, STEM Workshops, Robotics Clubs, `.NET nanoFramework` Learners |
| **Target Fab & Assembly** | JLCPCB & PCBWay (FR-4 1.6 mm, 1 oz Cu, Blue Soldermask, White / Multi-Color Silkscreen, ENIG / Lead-Free HASL) |
| **Medium-Volume BOM Cost** | **`$17.93 USD / board @ 100 pcs`** (`$16.58` components + `$1.35` 2L PCB — **$2.07 below USD $20 target**) |
| **Verification Status** | **0 ERC Errors / 0 ERC Warnings** · **0 DRC Errors / 0 Unconnected Items** (KiCad 10.0.8 / KiCad 9+ compatible) |

---

## 1. System Architecture

EduKit v1.0 is an all-in-one, child-friendly, classroom-ruggedized educational IoT and robotics development board organized into **6 clean modular subsystems** (reflected 1:1 in the KiCad hierarchical schematic):

```mermaid
flowchart TB
    subgraph PWR["1. Power Management (RED Zone)"]
        USBC["J1 USB-C 5V\n(5.1k CC + 1.5A PTC + USBLC6 ESD)"]
        EXT5V["J2 5V Ext\n(2A PTC + SS34 Rev-Pol)"]
        BATT["BT1 18650 (Back) & J3 JST-PH\n(DW01A + FS8205A Protection)"]
        CHG["U4 TP4056 Charger\n(780mA, CHRG/FULL LEDs)"]
        PPATH["Q5 AO3401A + D1 SS34\nAuto Power-Path & SW3 Master"]
        LDO["U1 TLV75733PDBV\n(1A Ultra-LDO 225mV Dropout)"]
        LOWBAT["U7 TL431 + Q6 Low-Bat LED (3.42V)\n+ ADC_VBAT -> GPIO34"]
        USBC --> CHG --> BATT
        USBC --> PPATH
        EXT5V --> PPATH
        BATT --> PPATH --> LDO
        BATT --> LOWBAT
    end

    subgraph MCU["2. Core MCU & USB-UART (BLUE Zone)"]
        CH340["U3 CH340C Crystal-less\nUSB-UART + Q2/Q3 Auto-Boot"]
        ESP["U2 ESP32-WROOM-32E\nWiFi + BT Classic + BLE\n(.NET nanoFramework)"]
        USBC --> CH340 --> ESP
    end

    subgraph DISP["3. Display & RGB (BLUE/YELLOW)"]
        OLED["DS1 0.96in OLED SSD1306\n(Robot Face, I2C 0x3C)"]
        LCD["J4 16x2 LCD I2C 5V (0x27)\nw/ Q7/Q8 BSS138 Level Shifter"]
        RGB["LED1..LED8 WS2812B Perimeter Ring\n+ J5 Ext Strip Chain (GPIO26)"]
    end

    subgraph SENS["4. Onboard & External Sensors (GREEN Zone)"]
        I2CSENS["U8 AHT20 (0x38) · U9 BMP280 (0x76)\nU10 LM75B (0x48) · J11 MPU6050 (0x68)"]
        ANASENS["R33 GL5528 LDR (G36) · MK1 MEMS Mic\n+ U11 LMV321 11x Preamp (G35)"]
        ADS["U12 ADS1115 16-bit ADC (0x49)\nJoyX, J8 Soil, J9 Rain, J10 MQ Gas (5V Div)"]
        DIGSENS["BZ1 Buzzer (G12) · J6 HC-SR04 (G15/G2 Div)\nJ7 PIR · J12 RFID RC522 (VSPI)"]
    end

    subgraph ACT["5. Actuators & Motor Driver (YELLOW Zone)"]
        VMOT["J13 VMOT Ext (5-9V) + D8/D9 SS34 OR-ing"]
        PCA["U13 PCA9685 16-Ch 12-bit PWM (0x40)"]
        DRV["U14 DRV8833 Dual H-Bridge\nJ14/J15 DC Motors & J16 Stepper"]
        SRVO["J17/J18 Servos (330R) · J19 Ext PWM\nQ10/D10/J20 Protected Relay"]
        VMOT --> DRV
        VMOT --> SRVO
        PCA --> DRV
        PCA --> SRVO
    end

    subgraph CTRL["6. Input Controls & Breakouts (BLUE Zone)"]
        PCF["U15 PCF8574T I/O Expander (0x20)\nSW4..SW7 D-Pad, ENC_SW, JOY_SW, PIR, RFID_RST"]
        INPUTS["SW8 EC11 Encoder · RV1 10k Pot · U16 Joystick\nTP1..TP4 Capacitive Touch Pads (1k ESD)"]
        BUSES["J21 I2C Grove · J22 UART2 Grove\nJ23 SPI · J24/J25 GPIO Breakouts"]
    end

    ESP <-->|I2C 0x20..0x76| DISP
    ESP <-->|I2C / ADC1 / VSPI| SENS
    ESP <-->|I2C 0x40| ACT
    ESP <-->|I2C / GPIO / Touch| CTRL
```

### Key Architectural Decisions
- **100% WiFi-Safe Analog Acquisition:** Zero `ADC2` pins are used anywhere on EduKit v1.0. Every analog channel maps to ESP32 `ADC1` (`GPIO33, 34, 35, 36, 39`) or the 16-bit I2C `ADS1115` (`0x49`), guaranteeing uninterrupted analog telemetry while WiFi/MQTT/HTTP stacks are active in `.NET nanoFramework`.
- **Ultra-Low-Dropout 3.3V Regulation (`TLV75733PDBV` vs `AMS1117`):** A classic `AMS1117-3.3` drops out at `~4.4 V` (`1.1 V` dropout), causing brownouts on single-cell `18650` batteries (`3.5–4.2 V`). Replacing it with TI's **`TLV75733PDBV`** (`1.0 A`, `225 mV` dropout, SOT-23-5, ~$0.28) enables rock-solid 3.3 V regulation down to `3.5 V` battery voltage while keeping the BOM under `$20`.
- **True Load-Sharing Power Path (`AO3401A` + `SS34`):** Following Microchip AN1149, plugging in USB-C switches `Q5` OFF to decouple system load from the `TP4056` battery charger, ensuring accurate `4.20 V` charge termination without overheating or premature cutoff.
- **Zero-Collision 9-Device I2C Bus:** All 7 onboard + 2 external I2C peripherals occupy non-overlapping 7-bit addresses (`0x20, 0x27, 0x38, 0x3C, 0x40, 0x48, 0x49, 0x68, 0x76`), with a dedicated `BSS138` bidirectional level shifter (`Q7, Q8`) isolating the 5V `16×2 LCD` (`J4`).

---

## 2. Component Selection & Sourcing Strategy

Every active IC, discrete, and passive was selected for **LCSC availability**, **JLCPCB Basic/Extended PCBA compatibility**, **0805 student-reworkable passives**, and **< $20 medium-volume BOM**:

| Subsystem | Part Selected | Package | LCSC # | Rationale |
| :--- | :--- | :--- | :---: | :--- |
| **MCU** | `ESP32-WROOM-32E-N4` | SMD Module | `C701341` | Official Espressif ECO3 module, `.NET nanoFramework` Tier-1 target |
| **USB-UART** | `CH340C` | SOIC-16 | `C84681` | **Built-in 12 MHz oscillator** (eliminates external crystal & 2 load caps), JLCPCB Basic |
| **USB ESD** | `USBLC6-2SC6` | SOT-23-6 | `C7519` | Low-capacitance (`<1 pF`) TVS protection on USB `D+/D-/VBUS`, classroom static defense |
| **3.3V LDO** | `TLV75733PDBVR` | SOT-23-5 | `C485532` | `1 A` output, `225 mV` dropout -> full 18650 discharge usability without ESP32 brownout |
| **Charger & Prot** | `TP4056` + `DW01A` + `FS8205A` | ESOP-8 / SOT-23-6 / TSSOP-8 | `C16581` / `C351410` / `C32254` | Proven low-cost Li-Ion charging (`780 mA` via `1.5 kΩ`) + over-charge/discharge/short protection |
| **Low-Bat Monitor** | `TL431` + `SS8050` | SOT-23 | `C181103` / `C2150` | Hardware voltage comparator tripping `D6` red LED cleanly at `3.42 V` (`2.5V × (1 + 10k/27k)`) |
| **Temp / Humid / Press** | `AHT20` + `BMP280` + `LM75B` | SMD-6 / LGA-8 / SOIC-8 | `C704628` / `C83291` / `C12824` | Modern I2C digital sensors (more accurate & compact than DHT22), zero shared addresses |
| **MEMS Mic + Preamp** | `SPM0687LR5H-1` + `LMV321` | LGA-6 / SOT-23-5 | `C2847985` / `C7972` | High-SNR analog MEMS mic + rail-to-rail 11× AC-coupled preamp biased at `1.65 V` |
| **16-Bit ADC** | `ADS1115IDGSR` | MSOP-10 | `C37593` | 4 extra 16-bit analog inputs (`ADDR=+3V3` -> `0x49`) freeing ESP32 ADC1 |
| **PWM & Motor** | `PCA9685PW` + `DRV8833PWR` | TSSOP-28 / TSSOP-16 | `C53139` / `C50506` | Hardware jitter-free 50 Hz servo PWM + dual `1.5 A` H-bridge w/ `0.22 Ω` current limiting |
| **GPIO Expander** | `PCF8574T` | SOIC-16 | `C86832` | Offloads 4 D-pad buttons, `ENC_SW`, `JOY_SW`, `PIR_IN`, and `RFID_RST` onto I2C (`0x20`) |
| **RGB LEDs** | `8× WS2812B-V5` | PLCC-4 5050 | `C2761795` | Built-in reverse-power protection & signal reshaping; chained to external strip header `J5` |

---

## 3. Schematic Design (7-Sheet Hierarchy)

All 7 schematic sheets are stored in [`hardware/`](../hardware/) with full KiCad title blocks and verified at **0 ERC errors / 0 ERC warnings** ([`manufacturing/EduKit_v1_ERC_Report.json`](../manufacturing/EduKit_v1_ERC_Report.json)):

1. **Root Sheet (`EduKit_v1.kicad_sch`):** Top-level hierarchical block diagram linking all 6 functional sub-sheets via clean global power/bus architecture.
2. **Sheet 2 — Power Management (`Power.kicad_sch`):** `J1` USB-C (`5.1 kΩ` CC1/CC2, `1.5 A` PTC `F1`, `USBLC6-2SC6`), `J2` 5V Ext (`2 A` PTC `F2`, `SS34` `D2`), `BT1`/`J3` battery inputs, `DW01A`+`FS8205A` cell protection, `TP4056` charger (`D3` CHRG, `D4` FULL), `AO3401A`+`SS34` auto power-path, `SW3` master power switch, `TLV75733PDBV` 3.3V LDO (`D5` PWR), `TL431`+`SS8050` 3.42V low-battery indicator (`D6`), and `100k/100k` battery ADC divider.
3. **Sheet 3 — ESP32 & USB-UART (`ESP32.kicad_sch`):** `U2` `ESP32-WROOM-32E`, `U3` `CH340C` (`0 Ω` `R22` isolating V3/VCC cleanly), `Q2/Q3` Espressif auto-boot/auto-reset circuit, `SW1` RESET / `SW2` BOOT tactile buttons, `470 Ω` UART isolation resistors, and `4.7 kΩ` I2C bus pull-ups (`R25, R26`).
4. **Sheet 4 — Display & WS2812 RGB (`Display.kicad_sch`):** `DS1` 0.96" SSD1306 OLED (`0x3C`), `J4` 16×2 LCD header (`0x27`) with `Q7/Q8` `BSS138` 3.3V↔5V I2C level shifter, and `LED1..LED8` perimeter WS2812B ring with per-LED `100 nF` decoupling + `330 Ω` data protection (`R31, R32`) chained to `J5`.
5. **Sheet 5 — Onboard & External Sensors (`Sensors.kicad_sch`):** `U8` AHT20 (`0x38`), `U9` BMP280 (`0x76`, `10 kΩ` `R63` on SDO), `U10` LM75B (`0x48`), `R33` GL5528 LDR, `BZ1` passive buzzer (`Q9` SS8050 + `D7` flyback + `10 kΩ` `R36` boot-safe pull-down on `GPIO12`), `MK1` MEMS mic + `U11` LMV321 11× preamp, `U12` ADS1115 (`0x49`), and external headers `J6` HC-SR04 (with `1k/2k` 5V→3.3V divider on ECHO), `J7` PIR, `J8` Soil, `J9` Rain, `J10` MQ Gas (with `10k/20k` 5V→3.3V divider), `J11` MPU6050, `J12` RC522 RFID, and `J26` Sensor DO header.
6. **Sheet 6 — Actuators & Motor Driver (`Actuator.kicad_sch`):** `J13` VMOT Ext terminal + `D8/D9` `SS34` OR-ing diodes + `100 µF` bulk cap `C29`, `U13` `PCA9685PW` (`0x40`), `U14` `DRV8833PW` dual H-bridge (`0.22 Ω` `R64/R65` current-sense, `10 nF` VCP, `2.2 µF` VINT), `J14/J15` DC motor terminals, `J16` Stepper driver header, `J17/J18` Servo headers (`330 Ω` series protection), `J19` Aux PWM, and `Q10/D10/D11/J20` protected Relay driver.
7. **Sheet 7 — Input Controls & Connectors (`Connectors.kicad_sch`):** `U15` `PCF8574T` (`0x20`) driving `SW4..SW7` D-pad (each with `10 kΩ` pull-up + `100 nF` RC debounce), `SW8` EC11 rotary encoder (`10 kΩ` + `100 nF` debounce), `RV1` 10k pot, `U16` 2-axis thumb joystick, `TP1..TP4` soldermask-insulated capacitive touch pads (`1 kΩ` ESD protection), `J21` I2C Grove, `J22` UART2 Grove, `J23` SPI breakout, `J24/J25` dual 10-pin GPIO breakouts, and `H1..H4` M3 mounting holes.

---

## 4. KiCad Project Structure

```text
EduKit/
├── README.md                              # Project overview, embedded renders, pinout & quick start
├── hardware/                              # Complete KiCad 9/10 project (self-contained)
│   ├── EduKit_v1.kicad_pro                # Project file with JLCPCB/PCBWay rules & 4 netclasses
│   ├── EduKit_v1.kicad_sch                # Root hierarchical schematic (Sheet 1/7)
│   ├── Power.kicad_sch                    # Sheet 2/7 — Power Management
│   ├── ESP32.kicad_sch                    # Sheet 3/7 — ESP32 & USB-UART
│   ├── Display.kicad_sch                  # Sheet 4/7 — Display & WS2812B RGB
│   ├── Sensors.kicad_sch                  # Sheet 5/7 — Onboard & External Sensors
│   ├── Actuator.kicad_sch                 # Sheet 6/7 — Actuators & Motor Driver
│   ├── Connectors.kicad_sch               # Sheet 7/7 — Controls, Touch & Breakouts
│   ├── EduKit_v1.kicad_pcb                # Routed 2-layer 120×100mm Robot Mascot PCB
│   ├── EduKit_Custom.kicad_sym            # Project-local custom symbols (AHT20, FS8205A, OLED, Touch, Joystick)
│   ├── EduKit_Custom.pretty/              # Project-local custom footprints (4 .kicad_mod files)
│   ├── sym-lib-table                      # Relative ${KIPRJMOD} symbol table
│   └── fp-lib-table                       # Relative ${KIPRJMOD} footprint table
├── manufacturing/                         # Production-ready fab & PCBA deliverables
│   ├── EduKit_v1_Gerbers_JLCPCB.zip       # Complete RS-274X Gerber + Excellon Drill ZIP
│   ├── gerbers/                           # Unpacked Gerber layers + PTH/NPTH drill files + .gbrjob
│   ├── EduKit_v1_BOM_JLCPCB.csv           # JLCPCB SMT PCBA BOM (LCSC part numbers)
│   ├── EduKit_v1_BOM_Detailed.csv         # Full 189-part BOM with MPN, pricing & PCB cost
│   ├── EduKit_v1_CPL_JLCPCB.csv           # JLCPCB Pick-and-Place CPL (rotation-compensated)
│   ├── EduKit_v1_POS_top.csv              # Standard KiCad top position CSV
│   ├── EduKit_v1_POS_bottom.csv           # Standard KiCad bottom position CSV
│   ├── EduKit_v1_3D.step                  # Mechanical 3D STEP model for enclosure design
│   ├── EduKit_v1_Schematic.pdf            # 7-page printable schematic PDF
│   ├── EduKit_v1_Assembly_Top.pdf         # Printable Top Assembly drawing
│   ├── EduKit_v1_Assembly_Bottom.pdf      # Printable Bottom Assembly drawing (mirrored)
│   ├── EduKit_v1_ERC_Report.json          # Official KiCad ERC report (0 errors, 0 warnings)
│   └── EduKit_v1_DRC_Report.json          # Official KiCad DRC report (0 errors, 0 unconnected)
├── docs/
│   ├── ENGINEERING_DESIGN_DOC.md          # This complete 14-section Engineering Design Document
│   ├── PINOUT_AND_NANOFRAMEWORK.md        # Exact GPIO/I2C/SPI/ADC/PWM pinout & C# guide
│   ├── ASSEMBLY_AND_DFM_GUIDE.md          # JLCPCB/PCBWay ordering, PCBA, soldering & bring-up
│   └── screenshots/                       # High-res 3D renders, 2D layout/silkscreen & 7 schematic PNGs
└── firmware/
    └── EduKitSelfTest/Program.cs          # Complete .NET nanoFramework C# self-test firmware
```

---

## 5. PCB Layout Strategy, Design Rules & SI/EMI Engineering

### 5.1 Design Rules & Track Width Strategy (JLCPCB / PCBWay 2-Layer Standard)

| Net Class | Trace Width | Clearance | Via OD / Drill | Assigned Nets |
| :--- | :---: | :---: | :---: | :--- |
| **`Default`** | `0.155 – 0.20 mm` | `0.15 mm` | `0.50 / 0.30 mm` | Digital GPIO, I2C, SPI, UART, ADC, PWM |
| **`Power`** | `0.30 mm` | `0.15 mm` | `0.55 / 0.30 mm` | `+3V3`, `+5V`, `+5V_USB`, `VSYS_PRE`, `DW01_VCC` |
| **`HighCurrent`** | `0.45 mm` | `0.18 mm` | `0.55 / 0.30 mm` | `VBUS_RAW`, `EXT_5V_RAW`, `VBAT_PROT`, `BATT_NEG`, `VMOT_RAW`, `+5V_ACT`, `MOT_A/B_OUT*` |
| **`USB_Diff`** | `0.25 mm` (`0.15 mm` gap) | `0.15 mm` | `0.50 / 0.30 mm` | `USB_DP`, `USB_DM`, `USB_DP_RAW`, `USB_DM_RAW` |
| **Copper-to-Edge** | `>= 0.35 mm` | — | — | Entire 120×100mm Robot Mascot contour |

### 5.2 Ground Plane Strategy
- Dual-layer **`B.Cu` + `F.Cu` `GND` copper pours** stitched together with **500+ low-inductance `0.50/0.30 mm` GND stitching vias** provide continuous low-impedance return paths for both digital logic and `DRV8833` motor PWM currents.
- Both pours are strictly **retracted outside the ESP32 RF antenna keepout zone (`Y >= 11.2 mm` across `X = 45.0..75.0 mm`)** so the 2.4 GHz PCB meander antenna radiates cleanly into free space inside the robot's top antenna crest.

### 5.3 EMI Considerations & Partitioning
- **Spatial Domain Isolation:** Power/charging (`Left`), RF MCU (`Top-Center`), Analog/Digital Sensors (`Right`), High-Current Motor/Servo Actuators (`Bottom-Right`), and Human Controls (`Bottom-Left` & `Center`) are spatially partitioned to keep noisy `DRV8833` H-bridge switching loops far away from the `LMV321` microphone preamp (`MK1`) and `ESP32` 2.4 GHz RF front-end.
- **Series Damping Resistors:** `330 Ω` on `WS2812B` (`R31, R32`) and RC Servos (`R45, R46`), `470 Ω` on `UART0` (`R20, R21`), and `1 kΩ` on all 4 capacitive touch pads (`R59..R62`) suppress ringing, ground bounce, and student ESD strikes.

### 5.4 Decoupling Capacitor Placement
- Every active IC (`U1..U15`, `MK1`) and every single `WS2812B` LED (`LED1..LED8`) has a dedicated `0805 100 nF` ceramic bypass capacitor placed adjacent to its `VDD/VCC` pin, backed by `10 µF` / `22 µF` bulk MLCCs on `+3V3` and `+5V` and a `100 µF` electrolytic reservoir (`C29`) right beside `U14` (`DRV8833`) to absorb motor inrush transients without dipping the ESP32 `3.3 V` rail.

### 5.5 Crystal Placement Guidance
- **Intentional Crystal-less Architecture:** Both `U2` (`ESP32-WROOM-32E`, containing a factory-shielded 40 MHz crystal inside its metallic RF can) and `U3` (`CH340C`, containing an integrated ±0.25% internal USB clock oscillator) eliminate all external discrete crystals from the PCB!
- **Guidance for Future Revisions (if an external 32.768 kHz RTC or CH340G 12 MHz crystal is ever added):** Place the crystal within `<= 3 mm` of the IC XI/XO pins, match load capacitor traces symmetrically, enclose with a stitched GND guard ring, keep `B.Cu` solid unbroken GND directly underneath the crystal body, and route zero high-speed digital lines beneath or adjacent to the oscillator loop.

### 5.6 USB Routing Guidance
- `J1` (USB-C) -> `U6` (`USBLC6-2SC6` ESD) -> `U3` (`CH340C`) follow a short, direct, flow-through signal path on `F.Cu` (`USB_Diff` netclass: `0.25 mm` width, `0.15 mm` gap) with `5.1 kΩ` `CC1/CC2` pull-down resistors (`R1, R2`) placed right beside the USB-C receptacle to guarantee compliant 5V negotiation from USB-C laptops and power banks.

---

## 6. Silkscreen Artwork & Educational Visual Design

- **Branding & Signature:** Prominent front silkscreen branding **`EduKit v1.0`** and **`Design by Gravicode Studios`** across the crown/chin, plus mirrored back silkscreen credit.
- **Friendly Robot Mascot Face:** Custom white silkscreen vector artwork (`F.SilkS`) integrates **robot eyes & smile framing the central `DS1` 0.96" OLED**, animated **radio waves** radiating from the top antenna crest, and decorative **WiFi, Bluetooth, Cloud, Lightning, and Mini-Mascot learning icons**.
- **Color-Coded Educational Zones:** Clear boxed headers (`[RED] POWER`, `[BLUE] COMM`, `[GREEN] SENSORS`, `[YELLOW] ACTUATORS`) paired with matching `User.Drawings` multi-color frames and color-coded 2.54mm pin headers.
- **Back-Side Classroom Cheat Sheet:** The rear silkscreen (`B.SilkS`) prints bold `18650 + / -` polarity graphics alongside a complete **I2C 7-Bit Address Quick Reference Table** (`PCF8574=0x20`, `LCD=0x27`, `AHT20=0x38`, `OLED=0x3C`, `PCA9685=0x40`, `LM75B=0x48`, `ADS1115=0x49`, `MPU6050=0x68`, `BMP280=0x76`) so students never need to search datasheets mid-workshop!

---

## 7. PCB Mechanical Dimensions & Ergonomics

| Mechanical Feature | Exact Dimension / Location |
| :--- | :--- |
| **Overall Bounding Box** | **`120.0 mm (W) × 100.0 mm (H)`** (`1.6 mm` FR-4 thickness) |
| **Contour Geometry** | 94-vertex C1-continuous Robot Mascot `Edge.Cuts` outline, 0 self-intersections |
| **Top Antenna Crest** | `X = 48.0..72.0 mm, Y = 0.0..8.0 mm` (houses `ESP32-WROOM-32E` antenna overhang) |
| **Left & Right Rounded Ears** | `X = 0.0..6.0 mm` (USB-C ear) & `X = 114.0..120.0 mm` (`Y = 28.0..54.0 mm`) |
| **Corner Radii (Child Safety)** | `R = 8.0 mm` shoulders, `R = 10.0 mm` bottom feet, `R = 4.0 mm` ear lobes — **zero sharp edges** |
| **M3 Mounting Holes (`H1..H4`)** | 4× `3.2 mm` NPTH (`5.5 mm` courtyard) symmetrically near the four corners for standoffs / 3D-printed chassis |
| **Central OLED Face (`DS1`)** | Centered at `(60.0, 42.8 mm)` with 4-pin THT header at `Y = 31.3 mm` (clear of back battery holder) |
| **Back 18650 Holder (`BT1`)** | Centered on `B.Cu` at `(60.0, 47.5 mm)` (`Y = 36.6..58.4 mm`) over an SMD-only front zone; all 3 NPTH bosses clear |

---

## 8. 3D Model Planning & Classroom Appearance

- **Visual Hierarchy:** The central `0.96"` OLED acts as the robot's expressive animated face surrounded by a **symmetric 8-LED `WS2812B` perimeter glow ring** (`LED1..LED8` on the crown, ears, and feet).
- **Tactile Controls:** `SW4..SW7` form an ergonomic game-controller D-pad on the lower-left torso; `TP1..TP4` form 4 golden/blue-masked capacitive touch buttons across the robot belly; `U16` joystick, `SW8` rotary encoder, and `RV1` potentiometer sit comfortably below the face.
- **3D Mechanical CAD Export:** Full `STEP` assembly exported to [`manufacturing/EduKit_v1_3D.step`](../manufacturing/EduKit_v1_3D.step) (`--subst-models`), enabling immediate 3D-printed back covers, robot stands, or classroom enclosure design in Fusion 360 / FreeCAD / SolidWorks.
- **Photorealistic Renders:** Front, Isometric, and Back renders are saved in [`docs/screenshots/`](screenshots/) using authentic board stackup colors (**Blue Soldermask / White Silkscreen / ENIG pads**).

---

## 9. Manufacturing Outputs Summary

All production files are generated directly via KiCad 10 / KiCad MCP and located in [`manufacturing/`](../manufacturing/):
- **Gerbers & Excellon Drills:** [`EduKit_v1_Gerbers_JLCPCB.zip`](../manufacturing/EduKit_v1_Gerbers_JLCPCB.zip) (`F.Cu, B.Cu, F.Mask, B.Mask, F.SilkS, B.SilkS, F.Paste, B.Paste, Edge.Cuts, F.Fab, B.Fab`, `PTH.drl`, `NPTH.drl`, `.gbrjob`).
- **BOMs:** [`EduKit_v1_BOM_JLCPCB.csv`](../manufacturing/EduKit_v1_BOM_JLCPCB.csv) (SMT PCBA) & [`EduKit_v1_BOM_Detailed.csv`](../manufacturing/EduKit_v1_BOM_Detailed.csv) (full 189-part BOM with pricing).
- **Pick & Place (CPL/POS):** [`EduKit_v1_CPL_JLCPCB.csv`](../manufacturing/EduKit_v1_CPL_JLCPCB.csv) (JLCPCB rotation-compensated), [`EduKit_v1_POS_top.csv`](../manufacturing/EduKit_v1_POS_top.csv), [`EduKit_v1_POS_bottom.csv`](../manufacturing/EduKit_v1_POS_bottom.csv).
- **3D Model:** [`EduKit_v1_3D.step`](../manufacturing/EduKit_v1_3D.step).
- **Printable Documentation:** [`EduKit_v1_Schematic.pdf`](../manufacturing/EduKit_v1_Schematic.pdf), [`EduKit_v1_Assembly_Top.pdf`](../manufacturing/EduKit_v1_Assembly_Top.pdf), [`EduKit_v1_Assembly_Bottom.pdf`](../manufacturing/EduKit_v1_Assembly_Bottom.pdf).
- **Verification Reports:** [`EduKit_v1_ERC_Report.json`](../manufacturing/EduKit_v1_ERC_Report.json), [`EduKit_v1_DRC_Report.json`](../manufacturing/EduKit_v1_DRC_Report.json).

---

## 10. Bill of Materials (BOM) Cost Summary (@ 100 pcs Medium Volume)

Full line-by-line component breakdown is in [`manufacturing/EduKit_v1_BOM_Detailed.csv`](../manufacturing/EduKit_v1_BOM_Detailed.csv):

| Cost Category | Component Count | Subtotal @ 100 pcs (USD) |
| :--- | :---: | :---: |
| Core MCU & USB (`ESP32-WROOM-32E`, `CH340C`, `USBLC6-2SC6`) | 3 | `$3.08` |
| Power & Protection (`TLV75733`, `TP4056`, `DW01A`, `FS8205A`, `TL431`, PTCs, MOSFETs, BJTs, SS34s) | 21 | `$1.00` |
| Sensors & Audio (`AHT20`, `BMP280`, `LM75B`, `MEMS Mic`, `LMV321`, `ADS1115`, `LDR`, `Buzzer`) | 8 | `$4.49` |
| Display & RGB (`0.96" OLED`, `8× WS2812B`) | 9 | `$2.29` |
| Actuators & Expander (`PCA9685`, `DRV8833`, `PCF8574`) | 3 | `$1.75` |
| Passives & Status LEDs (`41× Caps`, `64× Res`, `5× 0805 LEDs`) | 110 | `$0.72` |
| Controls, Holders & Connectors (`BT1`, `USB-C`, `Joystick`, `Encoder`, `Pot`, `Switches`, `Headers`, `Terminals`) | 35 | `$3.25` |
| **Components Subtotal (189 Physical Parts + 8 DNP PCB Features)** | **189 (+8 DNP)** | **`$16.58`** |
| **2-Layer 120×100mm PCB Fabrication (Blue/White @ 100 pcs)** | **1** | **`$1.35`** |
| **TOTAL MANUFACTURED UNIT COST (excl. PCBA labor)** | **190** | **`$17.93 USD` (< $20 Target!)** |

---

## 11. Assembly Instructions

See the dedicated step-by-step guide in [`docs/ASSEMBLY_AND_DFM_GUIDE.md`](ASSEMBLY_AND_DFM_GUIDE.md), covering JLCPCB single-sided Top SMT setup (`149` Top SMD parts), CPL rotation checks, THT lowest-to-tallest hand soldering order (`39` THT parts + back-side `BT1`), acoustic-port protection for `MK1`, and classroom bring-up verification.

---

## 12. DFM Review Summary

- **Minimum Trace/Space:** `0.15 mm / 0.15 mm` (~6 mil) — comfortably exceeds JLCPCB & PCBWay 5 mil (`0.127 mm`) minimums.
- **Minimum Via:** `0.50 mm` OD / `0.30 mm` drill (`0.10 mm` annular ring) — 100% standard drill tier (zero microvia/laser surcharge).
- **Single-Sided SMT Efficiency:** All machine-placed SMD components reside on `F.Cu`; only `BT1` (18650 holder) sits on `B.Cu` over an SMD-only front band with zero THT lead interference and zero NPTH boss conflicts.
- **MEMS Mic Port Safety:** `MK1` (`78.5, 31.0 mm`) sits strictly outside the `BT1` battery envelope so the 18650 cell never blocks the bottom sound port.

---

## 13. ERC & DRC Verification Checklist

| Verification Gate | Tool | Errors | Warnings / Notes | Report File |
| :--- | :--- | :---: | :--- | :--- |
| **Electrical Rules Check (ERC)** | KiCad 10.0.8 CLI & MCP | **0** | **0 warnings** across all 7 hierarchical sheets | [`EduKit_v1_ERC_Report.json`](../manufacturing/EduKit_v1_ERC_Report.json) |
| **Design Rules Check (DRC)** | KiCad 10.0.8 CLI & MCP | **0** | **0 DRC errors** · **0 unconnected items** (100% of 163 nets & 682 pads routed) | [`EduKit_v1_DRC_Report.json`](../manufacturing/EduKit_v1_DRC_Report.json) |

---

## 14. Ready-to-Manufacture Gerber Package Specification

The turnkey archive [`manufacturing/EduKit_v1_Gerbers_JLCPCB.zip`](../manufacturing/EduKit_v1_Gerbers_JLCPCB.zip) contains the complete Protel/RS-274X + Excellon file set accepted directly by JLCPCB, PCBWay, OSHPark, and Seeed Fusion:

| File Pattern | Layer / Role | Format |
| :--- | :--- | :--- |
| `EduKit_v1-F_Cu.gtl` / `EduKit_v1-B_Cu.gbl` | Top & Bottom Copper (1 oz) | RS-274X Gerber X2 |
| `EduKit_v1-F_Mask.gts` / `EduKit_v1-B_Mask.gbs` | Top & Bottom Soldermask (Blue) | RS-274X Gerber X2 |
| `EduKit_v1-F_Silkscreen.gto` / `EduKit_v1-B_Silkscreen.gbo` | Top & Bottom Silkscreen (White) | RS-274X Gerber X2 |
| `EduKit_v1-F_Paste.gtp` / `EduKit_v1-B_Paste.gbp` | SMT Solder Paste Stencil | RS-274X Gerber X2 |
| `EduKit_v1-Edge_Cuts.gm1` | 120×100mm Robot Mascot Outline | RS-274X Gerber X2 |
| `EduKit_v1-F_Fab.gbr` / `EduKit_v1-B_Fab.gbr` | Assembly Fabrication Layers | RS-274X Gerber X2 |
| `EduKit_v1-PTH.drl` / `EduKit_v1-NPTH.drl` | Plated & Non-Plated Drill Files | Excellon (mm, decimal) |
| `EduKit_v1-job.gbrjob` | Gerber Job Metadata (stackup/color) | JSON Gerber Job |

---

## 15. Complete 7-Point Engineering Verification Sign-Off

1. **ERC Review — PASS (0 Errors, 0 Warnings):** Every power rail (`+3V3`, `+5V`, `+5V_USB`, `DW01_VCC`, `BATT_NEG`, `+5V_ACT`, `DRV_VINT`) is cleanly driven/flagged, all unused pins have explicit no-connect markers, and all custom library symbols match cleanly.
2. **DRC Review — PASS (0 Errors, 0 Unconnected):** 100% copper connectivity across all 163 nets and 682 pads, zero clearance violations, zero courtyard overlaps, zero edge-clearance violations, and clean RF keepout.
3. **DFM Review — PASS:** Standard 2-layer 1.6mm FR-4 rules, 0805 passives, single-sided Top SMT + manual/THT bottom `BT1`, verified acoustic port and NPTH boss clearances.
4. **Assembly Review — PASS:** Rotation-compensated JLCPCB CPL, clear Top & Bottom Assembly PDFs, lowest-to-tallest hand-soldering sequence, socket-friendly OLED face.
5. **Educational Usability Review — PASS:** Color-coded zones (Red/Blue/Green/Yellow), silkscreen GPIO/ADC/PWM labels, back-side I2C address table, plug-and-play Grove/JST-PH headers, built-in 5V→3.3V dividers on HC-SR04 & MQ Gas.
6. **Child-Friendly Design Review — PASS:** Friendly 120×100mm Robot Mascot silhouette with large rounded corners (`R8–R10 mm`), zero sharp points, dual PTC resettable fuses (`1.5A/2A`), reverse-polarity Schottky protection, `DW01A+FS8205A` battery safety, and soldermask-insulated ESD-protected touch pads.
7. **`.NET nanoFramework` Compatibility Review — PASS:** Official `ESP32-WROOM-32E`, zero `ADC2` usage (WiFi-safe ADC1 + `ADS1115`), boot-safe `GPIO2/GPIO12` strapping, automatic `CH340C` flashing via `nanoff`, and complete verified starter firmware in [`firmware/EduKitSelfTest/Program.cs`](../firmware/EduKitSelfTest/Program.cs).
