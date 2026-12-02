# EduKit v1.0 — Pinout Reference & `.NET nanoFramework` Developer Guide

**Board Name:** EduKit v1.0  
**Signature:** Design by Gravicode Studios  
**MCU Module:** ESP32-WROOM-32E (4 MB / 8 MB Flash, WiFi 802.11 b/g/n + Bluetooth Classic + BLE)  
**Target Framework:** [.NET nanoFramework](https://www.nanoframework.net/) (C#), Arduino-ESP32, ESP-IDF, MicroPython  

---

## 1. Design Highlights for `.NET nanoFramework`

EduKit v1.0 was engineered from day one to eliminate the three classic classroom headaches on ESP32 boards:

1. **Zero ADC2 Usage (100% WiFi-Safe Analog Sampling):**  
   On the ESP32, `ADC2` cannot be read while WiFi is enabled. Every onboard analog input on EduKit v1.0 uses either **ESP32 `ADC1`** (`GPIO33, 34, 35, 36, 39`) or the onboard **16-bit I2C `ADS1115`** (`0x49`) — so students can stream live LDR, Microphone, Soil, Rain, Gas, Joystick, Potentiometer, and Battery voltage over WiFi/MQTT without ever encountering ADC lockups.
2. **Zero Strapping-Pin Boot Conflicts:**  
   - `GPIO0` (`SW2` BOOT) & `EN` (`SW1` RESET) use the official Espressif dual-NPN (`Q2, Q3` SS8050) auto-reset/auto-flash circuit with `CH340C`.
   - `GPIO12` (`MTDI`, flash voltage strap — must be LOW at boot) drives the passive buzzer NPN (`Q9`) with a dedicated `10 kΩ` pull-down (`R36`), guaranteeing `0 V` at reset.
   - `GPIO2` (`HCSR04_ECHO`, must be LOW during UART flash) is connected through a `1 kΩ / 2 kΩ` (`R41/R42`) 5V→3.3V divider to GND, guaranteeing `LOW` at boot even with an HC-SR04 plugged in.
3. **Zero I2C Address Collisions (9 Distinct Addresses):**  
   Every onboard and external I2C peripheral has a unique, permanently documented 7-bit address printed directly on the back silkscreen of the PCB.

---

## 2. Complete ESP32-WROOM-32E GPIO Mapping

| ESP32 Pin | GPIO | Net Name | Direction / Mode | Peripheral / Function | Color Zone | Notes |
| :---: | :---: | :--- | :--- | :--- | :---: | :--- |
| 3 | `EN` | `ESP_EN` | Reset (Active Low) | `SW1` RESET + `CH340C` auto-reset (`10k` + `1uF`) | Red | Clean RC power-on reset |
| 4 | `GPIO36` | `ADC_LDR` | Input Only (`ADC1_CH0`) | Onboard `GL5528` LDR light divider (`R33/R34`) | Green | WiFi-safe ADC1; broken out on `J24.4` |
| 5 | `GPIO39` | `ADC_POT` | Input Only (`ADC1_CH3`) | Onboard `10k` Rotary Potentiometer (`RV1`) | Blue | WiFi-safe ADC1; broken out on `J24.5` |
| 6 | `GPIO34` | `ADC_VBAT` | Input Only (`ADC1_CH6`) | Battery Monitor (`100k/100k`, `Vbat = 2 × Vadc`) | Red | WiFi-safe ADC1; broken out on `J24.6` |
| 7 | `GPIO35` | `ADC_MIC` | Input Only (`ADC1_CH7`) | `SPM0687LR5H-1` MEMS Mic + `LMV321` 11× preamp | Green | Biased at `1.65 V`; broken out on `J24.7` |
| 8 | `GPIO32` | `ENC_A` | Digital In (Pull-up) | `EC11` Rotary Encoder Channel A (`10k` + `100nF`) | Blue | Hardware RC debounce; `J24.8` |
| 9 | `GPIO33` | `JOY_VRY` | Analog In (`ADC1_CH5`) | 2-Axis Thumb Joystick Y-Axis (`U16.4`) | Blue | WiFi-safe ADC1; broken out on `J24.10` |
| 10 | `GPIO25` | `ENC_B` | Digital In (Pull-up) | `EC11` Rotary Encoder Channel B (`10k` + `100nF`) | Blue | Hardware RC debounce; `J24.9` |
| 11 | `GPIO26` | `WS2812_DIN` | RMT / Digital Out | 8× Onboard `WS2812B` RGB Ring (`330R` `R31`) + `J5` | Yellow | Daisy-chained to external strip `J5` |
| 12 | `GPIO27` | `TOUCH_4` | Capacitive Touch (`T7`) | Belly Touch Pad 4 (`TP4`, `1k` ESD `R62`) | Blue | Soldermask-insulated; `J25.6` |
| 13 | `GPIO14` | `TOUCH_3` | Capacitive Touch (`T6`) | Belly Touch Pad 3 (`TP3`, `1k` ESD `R61`) | Blue | Soldermask-insulated; `J25.5` |
| 14 | `GPIO12` | `BUZZER_PWM` | PWM Out | Passive Buzzer `BZ1` via `Q9` SS8050 + `D7` SS34 | Green | `10k` pull-down `R36` keeps boot-safe LOW |
| 16 | `GPIO13` | `TOUCH_2` | Capacitive Touch (`T4`) | Belly Touch Pad 2 (`TP2`, `1k` ESD `R60`) | Blue | Soldermask-insulated; `J25.4` |
| 23 | `GPIO15` | `HCSR04_TRIG` | Digital Out | Ultrasonic `HC-SR04` Trigger (`J6.2`) | Green | Broken out on `J25.9` |
| 24 | `GPIO2` | `HCSR04_ECHO` | Digital In | Ultrasonic `HC-SR04` Echo via `1k/2k` 5V→3.3V divider | Green | Pulled LOW at boot (`R42`); `J25.10` |
| 25 | `GPIO0` | `ESP_BOOT` | Boot Strap | `SW2` BOOT + `CH340C` auto-flash (`10k` pull-up) | Blue | Hold during manual flash if needed |
| 26 | `GPIO4` | `TOUCH_1` | Capacitive Touch (`T0`) | Belly Touch Pad 1 (`TP1`, `1k` ESD `R59`) | Blue | Soldermask-insulated; `J25.3` |
| 27 | `GPIO16` | `UART2_RX` | UART2 RX (`COM3`) | Grove UART2 Header (`J22.4`) | Blue | 3.3V logic (GPS, Bluetooth, LoRa, etc.) |
| 28 | `GPIO17` | `UART2_TX` | UART2 TX (`COM3`) | Grove UART2 Header (`J22.3`) | Blue | 3.3V logic |
| 29 | `GPIO5` | `SPI_CS` | VSPI CS (`SPI2`) | RFID `RC522` (`J12.8`) & SPI Breakout (`J23.6`) | Blue | Shared VSPI bus |
| 30 | `GPIO18` | `SPI_SCK` | VSPI SCK (`SPI2`) | RFID `RC522` (`J12.7`) & SPI Breakout (`J23.3`) | Blue | Shared VSPI bus |
| 31 | `GPIO19` | `SPI_MISO` | VSPI MISO (`SPI2`) | RFID `RC522` (`J12.5`) & SPI Breakout (`J23.4`) | Blue | Shared VSPI bus |
| 33 | `GPIO21` | `I2C_SDA` | I2C1 SDA (`4.7k` pull-up) | Primary I2C Bus (all 9 I2C peripherals) | Blue | Level-shifted to `5V` for `J4` LCD |
| 34 | `GPIO3` | `ESP_RX0` | UART0 RX (`COM1`) | USB-C Programming/Debug via `CH340C` (`470R` `R21`) | Blue | Automatic programming via USB-C |
| 35 | `GPIO1` | `ESP_TX0` | UART0 TX (`COM1`) | USB-C Programming/Debug via `CH340C` (`470R` `R20`) | Blue | Automatic programming via USB-C |
| 36 | `GPIO22` | `I2C_SCL` | I2C1 SCL (`4.7k` pull-up) | Primary I2C Bus (all 9 I2C peripherals) | Blue | Level-shifted to `5V` for `J4` LCD |
| 37 | `GPIO23` | `SPI_MOSI` | VSPI MOSI (`SPI2`) | RFID `RC522` (`J12.6`) & SPI Breakout (`J23.5`) | Blue | Shared VSPI bus |

---

## 3. Master I2C Address Map (Bus 1: `SDA = GPIO21`, `SCL = GPIO22`)

| 7-Bit Hex | Component | RefDes | Location | Voltage Domain | Function |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **`0x20`** | `PCF8574T` | `U15` | Onboard | 3.3V | 8-bit GPIO expander (D-pad `BTN1..4`, `ENC_SW`, `JOY_SW`, `PIR_IN`, `RFID_RST`) |
| **`0x27`** | `16x2 LCD I2C` | `J4` | External | **5V** (via `Q7, Q8` `BSS138`) | Standard PCF8574-backpack 16×2 character LCD |
| **`0x38`** | `AHT20` | `U8` | Onboard | 3.3V | Digital Relative Humidity (±2%) & Temperature (±0.3°C) |
| **`0x3C`** | `SSD1306 0.96"` | `DS1` | Onboard | 3.3V | 128×64 OLED Robot Face display |
| **`0x40`** | `PCA9685PW` | `U13` | Onboard | 3.3V logic / `5V_ACT` out | 16-ch 12-bit PWM controller (Servos, DRV8833, Stepper, Relay, Ext PWM) |
| **`0x48`** | `LM75B` | `U10` | Onboard | 3.3V | Precision digital temperature sensor (±1°C, 0.125°C resolution) |
| **`0x49`** | `ADS1115IDGS` | `U12` | Onboard | 3.3V (`ADDR = +3V3`) | 4-channel 16-bit ADC (Joystick X, Soil, Rain, MQ Gas) |
| **`0x68`** | `MPU6050` | `J11` | External | 3.3V (JST-PH) | 6-axis Accelerometer & Gyroscope IMU module |
| **`0x76`** | `BMP280` | `U9` | Onboard | 3.3V (`SDO = GND`) | Barometric Pressure & Altitude sensor |

---

## 4. Onboard I2C Expander Channel Assignments

### 4.1 `PCF8574T` (`U15`, Address `0x20`)
| Bit | Pin | Net Name | Type | Hardware Detail |
| :-: | :-: | :--- | :---: | :--- |
| `P0` | 4 | `BTN_1` | Input (Active Low) | `SW4` UP push button (`10k` pull-up + `100nF` debounce) |
| `P1` | 5 | `BTN_2` | Input (Active Low) | `SW5` DOWN push button (`10k` pull-up + `100nF` debounce) |
| `P2` | 6 | `BTN_3` | Input (Active Low) | `SW6` LEFT push button (`10k` pull-up + `100nF` debounce) |
| `P3` | 7 | `BTN_4` | Input (Active Low) | `SW7` RIGHT push button (`10k` pull-up + `100nF` debounce) |
| `P4` | 9 | `ENC_SW` | Input (Active Low) | `SW8` Rotary encoder push switch (`10k` pull-up) |
| `P5` | 10 | `JOY_SW` | Input (Active Low) | `U16` Thumb joystick push switch (`10k` pull-up) |
| `P6` | 11 | `PIR_IN` | Input (Active High) | `J7.2` External HC-SR501 PIR sensor (`3.3V` output compatible) |
| `P7` | 12 | `RFID_RST` | Output (Active Low) | `J12.2` External RC522 RFID module hardware reset |

### 4.2 `ADS1115` (`U12`, Address `0x49`)
| Channel | Pin | Net Name | Input Scaling | Connected Sensor |
| :---: | :-: | :--- | :--- | :--- |
| `AIN0` | 4 | `JOY_VRX` | Direct `0 – 3.3V` | `U16.3` Thumb Joystick X-axis |
| `AIN1` | 5 | `SOIL_AO` | Direct `0 – 3.3V` | `J8.3` Capacitive / Resistive Soil Moisture module |
| `AIN2` | 6 | `RAIN_AO` | Direct `0 – 3.3V` | `J9.3` Raindrop analog sensor module |
| `AIN3` | 7 | `GAS_AO_3V3` | `10k / 20k` divider (`×0.667`) | `J10.3` 5V MQ-2/MQ-135 Gas sensor safely scaled to `0 – 3.33V` |

### 4.3 `PCA9685PW` (`U13`, Address `0x40`)
| Channel | Pin | Net Name | Output Protection / Driver | Function |
| :---: | :-: | :--- | :--- | :--- |
| `LED0` | 6 | `SERVO1_PWM` | `330 Ω` (`R45`) | `J17` Servo Motor 1 (50 Hz standard RC PWM) |
| `LED1` | 7 | `SERVO2_PWM` | `330 Ω` (`R46`) | `J18` Servo Motor 2 (50 Hz standard RC PWM) |
| `LED2` | 8 | `MOT_A1` | `DRV8833` `AIN1` + `J16.3` | DC Motor A Forward / Stepper Coil A+ |
| `LED3` | 9 | `MOT_A2` | `DRV8833` `AIN2` + `J16.4` | DC Motor A Reverse / Stepper Coil A- |
| `LED4` | 10 | `MOT_B1` | `DRV8833` `BIN1` + `J16.5` | DC Motor B Forward / Stepper Coil B+ |
| `LED5` | 11 | `MOT_B2` | `DRV8833` `BIN2` + `J16.6` | DC Motor B Reverse / Stepper Coil B- |
| `LED6` | 12 | `RELAY_PWM` | `Q10` SS8050 + `D10` SS34 + `D11` LED | `J20` External Relay Module low-side driver |
| `LED7` | 13 | `PWM_EXT1` | Direct 3.3V PWM | `J19.3` Auxiliary PWM Output 1 |
| `LED8` | 15 | `PWM_EXT2` | Direct 3.3V PWM | `J19.4` Auxiliary PWM Output 2 |
| `LED9` | 16 | `DRV_SLEEP` | `DRV8833` `nSLEEP` (`10k` `R47` pull-up) | Enabled by default; drive LOW (`duty=0`) for ultra-low-power standby |

---

## 5. Color-Coded Connector Quick Reference

| Zone Color | RefDes | Connector Name | Pinout (Pin 1 → Pin N) |
| :---: | :---: | :--- | :--- |
| **RED (Power)** | `J1` | `USB-C 5V` | USB-C 16P (`5.1k` CC1/CC2, `1.5A` PTC, `USBLC6-2SC6` ESD) |
| **RED (Power)** | `J2` | `5V_EXT_IN` | `1: +5V_EXT`, `2: GND` (`2A` PTC + `SS34` reverse-polarity) |
| **RED (Power)** | `J3` | `JST_PH_BATT` | `1: BATT+`, `2: BATT-` (2.0mm JST-PH, protected by `DW01A` + `FS8205A`) |
| **RED (Power)** | `J13` | `VMOT_EXT_IN` | `1: VMOT+ (5–9V)`, `2: GND` (`SS34` OR-ing diode + `100uF` bulk cap) |
| **BLUE (Comm)** | `J21` | `I2C_GROVE` | `1: GND`, `2: +3V3`, `3: SDA (GPIO21)`, `4: SCL (GPIO22)` |
| **BLUE (Comm)** | `J22` | `UART2_GROVE` | `1: GND`, `2: +3V3`, `3: TX2 (GPIO17)`, `4: RX2 (GPIO16)` |
| **BLUE (Comm)** | `J23` | `SPI_BREAKOUT` | `1: +3V3`, `2: GND`, `3: SCK (18)`, `4: MISO (19)`, `5: MOSI (23)`, `6: CS (5)` |
| **BLUE (Comm)** | `J24` | `GPIO_BREAKOUT_L` | `1:+3V3, 2:+5V, 3:GND, 4:G36, 5:G39, 6:G34, 7:G35, 8:G32, 9:G25, 10:G33` |
| **BLUE (Comm)** | `J25` | `GPIO_BREAKOUT_R` | `1:+3V3, 2:GND, 3:G4, 4:G13, 5:G14, 6:G27, 7:G26, 8:G12, 9:G15, 10:G2` |
| **BLUE (Comm)** | `J4` | `LCD_16x2_I2C` | `1: GND`, `2: +5V`, `3: SDA_5V`, `4: SCL_5V` (Address `0x27`) |
| **GREEN (Sensors)** | `J6` | `HC-SR04` | `1: +5V`, `2: TRIG (GPIO15)`, `3: ECHO_5V (GPIO2 div)`, `4: GND` |
| **GREEN (Sensors)** | `J7` | `PIR_SENSOR` | `1: +5V`, `2: PIR_OUT (PCF8574 P6)`, `3: GND` |
| **GREEN (Sensors)** | `J8` | `SOIL_MOISTURE` | `1: GND`, `2: +3V3`, `3: AO (ADS1115 AIN1)`, `4: DO (J26.1)` |
| **GREEN (Sensors)** | `J9` | `RAIN_SENSOR` | `1: GND`, `2: +3V3`, `3: AO (ADS1115 AIN2)`, `4: DO (J26.2)` |
| **GREEN (Sensors)** | `J10` | `MQ_GAS_SENSOR` | `1: GND`, `2: +5V`, `3: AO_5V (ADS1115 AIN3 div)`, `4: DO (J26.3)` |
| **GREEN (Sensors)** | `J11` | `MPU6050_I2C` | `1: GND`, `2: +3V3`, `3: SDA`, `4: SCL` (Address `0x68`) |
| **GREEN (Sensors)** | `J12` | `RFID_RC522` | `1:+3V3, 2:RST(P7), 3:GND, 4:IRQ(NC), 5:MISO, 6:MOSI, 7:SCK, 8:CS` |
| **GREEN (Sensors)** | `J26` | `SENSOR_DO_EXT` | `1: SOIL_DO`, `2: RAIN_DO`, `3: GAS_DO` (for optional GPIO jumpering) |
| **YELLOW (Actuators)** | `J5` | `WS2812_STRIP_EXT` | `1: +5V`, `2: DOUT (from LED8)`, `3: GND` |
| **YELLOW (Actuators)** | `J14` | `DC_MOTOR_A` | `1: MOT_A1`, `2: MOT_A2` (`DRV8833` up to 1.5A RMS / 2A peak) |
| **YELLOW (Actuators)** | `J15` | `DC_MOTOR_B` | `1: MOT_B1`, `2: MOT_B2` (`DRV8833` up to 1.5A RMS / 2A peak) |
| **YELLOW (Actuators)** | `J16` | `STEPPER_DRV` | `1:+5V_ACT, 2:GND, 3:IN1, 4:IN2, 5:IN3, 6:IN4` (ULN2003 / A4988 bridge) |
| **YELLOW (Actuators)** | `J17` | `SERVO_1` | `1: GND`, `2: +5V_ACT`, `3: PWM (PCA9685 CH0, 330R)` |
| **YELLOW (Actuators)** | `J18` | `SERVO_2` | `1: GND`, `2: +5V_ACT`, `3: PWM (PCA9685 CH1, 330R)` |
| **YELLOW (Actuators)** | `J19` | `PWM_OUT_EXT` | `1: GND`, `2: +5V_ACT`, `3: PWM_EXT1 (CH7)`, `4: PWM_EXT2 (CH8)` |
| **YELLOW (Actuators)** | `J20` | `RELAY_MODULE` | `1: +5V_ACT`, `2: RLY_SINK (Q10 open-collector + flyback)`, `3: GND` |

---

## 6. Flashing `.NET nanoFramework` onto EduKit v1.0

1. Connect **EduKit v1.0** to your PC using a USB-C data cable (`J1`), and slide the master power switch `SW3` to **ON** (`D5` green PWR LED illuminates).
2. Install the official `nanoff` CLI tool:
   ```powershell
   dotnet tool install -g nanoff
   ```
3. Flash the latest `ESP32_REV0` / `ESP32_PSRAM_REV0` `.NET nanoFramework` image (auto-reset via `CH340C` works automatically; no manual button pressing needed!):
   ```powershell
   nanoff --target ESP32_REV0 --serialport COMx --update
   ```
4. Open Visual Studio 2022 with the **.NET nanoFramework Extension**, open [`firmware/EduKitSelfTest/Program.cs`](../firmware/EduKitSelfTest/Program.cs), install the NuGet packages listed at the top of the file, and press **F5** to deploy and debug live!
