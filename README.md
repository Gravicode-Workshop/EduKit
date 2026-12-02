# EduKit v1.0 — Educational IoT & Robotics Development Board

> **Design by Gravicode Studios**  
> Board pengembangan IoT, STEM, dan Robotika berbasis **ESP32-WROOM-32E** yang dirancang khusus ramah anak, siap pakai untuk **`.NET nanoFramework`**, dan siap produksi massal di **JLCPCB / PCBWay** dengan biaya BOM medium-volume di bawah **USD $20** (`$17.93 USD` @ 100 pcs).

<p align="center">
  <img src="docs/screenshots/pcb_3d_isometric.png" alt="EduKit v1.0 3D Isometric Render" width="88%" />
</p>

<p align="center">
  <img src="docs/screenshots/pcb_3d_front.png" alt="EduKit v1.0 Front 3D View" width="48%" />
  <img src="docs/screenshots/pcb_3d_back.png" alt="EduKit v1.0 Back 3D View (18650 Holder & I2C Cheat Sheet)" width="48%" />
</p>

---

## Ringkasan & Status Verifikasi

| Parameter | Spesifikasi EduKit v1.0 |
| :--- | :--- |
| **Mikrokontroler** | `ESP32-WROOM-32E` (WiFi 802.11 b/g/n, Bluetooth Classic, BLE) |
| **Target Framework** | **`.NET nanoFramework` (C#)**, Arduino-ESP32, ESP-IDF, MicroPython |
| **Dimensi & Bentuk PCB** | `120.0 mm × 100.0 mm` · 2-Layer FR-4 `1.6 mm` · **Siluet Maskot Robot** (sudut membulat `R8–R10 mm`, tanpa sudut tajam, 4× M3 mounting hole) |
| **Tampilan & Finishing** | Blue Soldermask · White Silkscreen (opsi Multi-Color UV Silkscreen) · ENIG / Lead-Free HASL |
| **Total Komponen** | **197 footprint** (`189` komponen fisik: `149` Top SMD + `1` Bottom SMD `BT1` + `39` THT, ditambah `4` lubang M3 + `4` Touch Pad PCB) · **163 Net** · **682 Pad** |
| **Verifikasi ERC** | **0 Error · 0 Warning** di seluruh 7 sheet skematik hierarkis ([`EduKit_v1_ERC_Report.json`](manufacturing/EduKit_v1_ERC_Report.json)) |
| **Verifikasi DRC** | **0 Error · 0 Unconnected** (100% rute terhubung & lulus aturan JLCPCB/PCBWay) ([`EduKit_v1_DRC_Report.json`](manufacturing/EduKit_v1_DRC_Report.json)) |
| **Estimasi Biaya BOM** | **`$16.58 USD` komponen + `$1.35 USD` PCB = `$17.93 USD`** @ 100 pcs (**hemat $2.07 di bawah target $20!**) |

---

## Fitur Utama

### 1. Manajemen Daya Aman untuk Kelas & Baterai (`[RED] POWER`)
- **4 Opsi Sumber Daya:** `USB-C 5V` (`J1`, `5.1k` CC1/CC2), `5V External` (`J2`), **Holder Baterai 18650 di sisi belakang** (`BT1` Keystone 1042), dan konektor baterai `JST-PH` (`J3`).
- **Proteksi Berlapis:** Resettable PTC fuse (`1.5A` USB `F1` & `2A` Ext `F2`), dioda reverse-polarity `SS34`, ESD `USBLC6-2SC6`, proteksi sel Li-Ion `DW01A` + `FS8205A`, serta auto power-path load-sharing (`AO3401A` + `SS34`).
- **Charging & Ultra-LDO 3.3V:** Charger `TP4056` (`780 mA`, LED `CHRG` merah & `FULL` hijau), saklar utama `SW3`, dan regulator **`TLV75733PDBV`** (`1 A`, dropout hanya `225 mV` — jauh lebih andal dari AMS1117 sehingga 18650 tetap stabil sampai `3.5 V` tanpa brownout).
- **Indikator Low-Battery Hardware & ADC:** Komparator `TL431` + `SS8050` menyalakan LED merah `LOW_BAT` (`D6`) tepat di **`3.42 V`**, plus pembacaan tegangan baterai di `GPIO34` (`ADC1`).

### 2. Display & Efek Visual Maskot Robot (`[BLUE] COMM` / `[YELLOW] ACTUATORS`)
- **Wajah Robot OLED 0.96" (`DS1` SSD1306, `0x3C`):** Terpasang di tengah wajah robot untuk ekspresi animasi, grafik sensor, dan menu interaktif.
- **8× Addressable RGB LED (`LED1..LED8` WS2812B):** Mengelilingi mahkota, telinga, dan kaki robot (`GPIO26`), serta dapat disambung berantai ke LED strip eksternal lewat header `J5`.
- **Header LCD 16×2 I2C 5V (`J4`, `0x27`):** Dilengkapi level-shifter I2C dua arah `BSS138` (`Q7, Q8`) agar aman berkomunikasi dengan ESP32 3.3V.

### 3. Sensor Onboard Lengkap & Header Plug-and-Play (`[GREEN] SENSORS`)
- **Sensor Onboard:** `AHT20` kelembaban & suhu (`0x38`), `BMP280` tekanan barometrik & ketinggian (`0x76`), `LM75B` sensor suhu presisi (`0x48`), `GL5528` LDR sensor cahaya (`GPIO36`), `SPM0687LR5H-1` MEMS Microphone + preamp 11× `LMV321` (`GPIO35`), `Passive Buzzer` (`GPIO12`), serta **`ADS1115` 16-bit ADC (`0x49`)**.
- **Header Eksternal (Grove / JST-PH / 2.54mm):** `HC-SR04` Ultrasonik (`J6`, dengan pembagi tegangan 5V→3.3V bawaan di pin ECHO!), `PIR` (`J7`), `Soil Moisture` (`J8`), `Rain Sensor` (`J9`), `MQ Gas Sensor` (`J10`, dengan pembagi tegangan 5V→3.3V bawaan!), `MPU6050 IMU` (`J11`, `0x68`), `RFID RC522` (`J12`, VSPI), dan `Sensor DO` (`J26`).

### 4. Aktuator & Motor Driver Terproteksi (`[YELLOW] ACTUATORS`)
- **Driver PWM & Motor:** `PCA9685PW` 16-channel 12-bit PWM (`0x40`) + `DRV8833PW` Dual H-Bridge (`1.5A RMS / 2A peak`) dengan resistor current-sense `0.22 Ω` (`R64, R65`) dan bulk capacitor `100 µF` (`C29`).
- **Output Lengkap:** 2× Terminal `DC Motor A/B` (`J14, J15`), header `Stepper Driver` (`J16`), 2× `Servo` (`J17, J18`, proteksi seri `330 Ω`), 2× `PWM Eksternal` (`J19`), dan driver `Relay` (`J20` via `Q10` + flyback `D10` + LED kuning `D11`), plus terminal suplai motor eksternal `VMOT_EXT` (`J13`, 5–9V).

### 5. Kontrol Input & Konektivitas Edukatif (`[BLUE] COMM`)
- **Kontrol Onboard:** Tombol `RESET` (`SW1`), `BOOT` (`SW2`), D-Pad 4 tombol (`SW4..SW7` via `PCF8574T 0x20` dengan hardware RC debounce), `2-Axis Joystick` (`U16`), `EC11 Rotary Encoder` (`SW8`), `Potensiometer 10k` (`RV1`), dan **4× Capacitive Touch Pad** (`TP1..TP4`, terlindung soldermask & resistor ESD `1 kΩ`).
- **Konektivitas & Breakout:** `I2C Grove` (`J21`), `UART2 Grove` (`J22`), `SPI Breakout` (`J23`), dan dua header `10-Pin GPIO Breakout` (`J24, J25`).
- **Bebas Konflik `.NET nanoFramework`:** **Nol penggunaan `ADC2`** (100% aman baca analog sambil WiFi aktif), **nol konflik strapping boot** (`GPIO2` & `GPIO12` otomatis LOW saat boot), dan **9 alamat I2C unik tanpa tabrakan** (tercetak rapi di cheat sheet silkscreen belakang!).

---

## Galeri Layout 2D & Skematik (7 Sheet Hierarkis)

<p align="center">
  <img src="docs/screenshots/pcb_2d_layout.png" alt="EduKit v1.0 2D PCB Copper Layout" width="48%" />
  <img src="docs/screenshots/pcb_2d_silkscreen.png" alt="EduKit v1.0 Silkscreen & Color-Coded Zones" width="48%" />
</p>

<details>
<summary><b>Klik untuk melihat seluruh 7 halaman Skematik KiCad (0 ERC Error / 0 Warning)</b></summary>

| Sheet | Nama Modul | Preview |
| :---: | :--- | :---: |
| 1/7 | **Root Hierarchy (`EduKit_v1.kicad_sch`)** | ![Root](docs/screenshots/sch_00_root.png) |
| 2/7 | **Power Management (`Power.kicad_sch`)** | ![Power](docs/screenshots/sch_01_power.png) |
| 3/7 | **ESP32 & USB-UART (`ESP32.kicad_sch`)** | ![ESP32](docs/screenshots/sch_02_esp32.png) |
| 4/7 | **Display & WS2812 RGB (`Display.kicad_sch`)** | ![Display](docs/screenshots/sch_04_display.png) |
| 5/7 | **Onboard & External Sensors (`Sensors.kicad_sch`)** | ![Sensors](docs/screenshots/sch_03_sensors.png) |
| 6/7 | **Actuators & Motor Driver (`Actuator.kicad_sch`)** | ![Actuators](docs/screenshots/sch_05_actuator.png) |
| 7/7 | **Input Controls & Connectors (`Connectors.kicad_sch`)** | ![Connectors](docs/screenshots/sch_06_connectors.png) |

</details>

---

## Peta Alamat I2C (`SDA = GPIO21`, `SCL = GPIO22`)

| Alamat 7-Bit | Perangkat | RefDes | Fungsi |
| :---: | :--- | :---: | :--- |
| `0x20` | `PCF8574T` | `U15` | 8-bit IO Expander (D-Pad `SW4..SW7`, `ENC_SW`, `JOY_SW`, `PIR`, `RFID_RST`) |
| `0x27` | `LCD 16×2 I2C` | `J4` | Header LCD Eksternal 5V (via `BSS138` level shifter) |
| `0x38` | `AHT20` | `U8` | Sensor Kelembaban & Suhu Onboard |
| `0x3C` | `OLED SSD1306` | `DS1` | Layar Wajah Robot 0.96" 128×64 |
| `0x40` | `PCA9685PW` | `U13` | 16-Channel 12-Bit PWM (Servo, DRV8833 Motor, Stepper, Relay) |
| `0x48` | `LM75B` | `U10` | Sensor Suhu Digital Presisi |
| `0x49` | `ADS1115IDGS` | `U12` | 4-Channel 16-Bit ADC (Joystick X, Soil, Rain, MQ Gas) |
| `0x68` | `MPU6050` | `J11` | Header IMU 6-Axis Eksternal (JST-PH) |
| `0x76` | `BMP280` | `U9` | Sensor Tekanan Udara & Ketinggian |

Lihat tabel pinout lengkap seluruh GPIO, ADC, PWM, SPI, UART, dan contoh kode C# di [`docs/PINOUT_AND_NANOFRAMEWORK.md`](docs/PINOUT_AND_NANOFRAMEWORK.md).

---

## Berkas Siap Cetak ke Manufaktur (`manufacturing/`)

Semua berkas produksi di bawah ini dihasilkan langsung dari proyek KiCad terverifikasi (`0 ERC / 0 DRC / 0 Unconnected`) dan siap diunggah ke **JLCPCB** atau **PCBWay**:

| Berkas | Deskripsi & Penggunaan |
| :--- | :--- |
| [`manufacturing/EduKit_v1_Gerbers_JLCPCB.zip`](manufacturing/EduKit_v1_Gerbers_JLCPCB.zip) | **Paket Utama Gerber RS-274X + Excellon Drill (PTH & NPTH) + Drill Maps + `.gbrjob`** — unggah langsung ke JLCPCB / PCBWay |
| [`manufacturing/EduKit_v1_BOM_JLCPCB.csv`](manufacturing/EduKit_v1_BOM_JLCPCB.csv) | BOM SMT PCBA siap unggah ke JLCPCB lengkap dengan nomor part LCSC (`150` baris SMD) |
| [`manufacturing/EduKit_v1_BOM_Detailed.csv`](manufacturing/EduKit_v1_BOM_Detailed.csv) | BOM lengkap `189` komponen fisik + MPN, manufaktur, kelas Basic/Extended, dan estimasi harga @ 100 pcs (`$17.93 USD` incl. PCB) |
| [`manufacturing/EduKit_v1_CPL_JLCPCB.csv`](manufacturing/EduKit_v1_CPL_JLCPCB.csv) | Pick-and-Place CPL format JLCPCB dengan kompensasi rotasi (`WS2812B`, `SS34`, LED 0805) |
| [`manufacturing/EduKit_v1_POS_top.csv`](manufacturing/EduKit_v1_POS_top.csv) / [`EduKit_v1_POS_bottom.csv`](manufacturing/EduKit_v1_POS_bottom.csv) | File posisi standar KiCad (Top & Bottom) untuk PCBWay / manufaktur umum |
| [`manufacturing/EduKit_v1_3D.step`](manufacturing/EduKit_v1_3D.step) | Model mekanikal 3D STEP penuh untuk desain casing / enclosure 3D-print |
| [`manufacturing/EduKit_v1_Schematic.pdf`](manufacturing/EduKit_v1_Schematic.pdf) | Dokumentasi skematik cetak 7 halaman resolusi vektor |
| [`manufacturing/EduKit_v1_Assembly_Top.pdf`](manufacturing/EduKit_v1_Assembly_Top.pdf) / [`EduKit_v1_Assembly_Bottom.pdf`](manufacturing/EduKit_v1_Assembly_Bottom.pdf) | Gambar perakitan cetak sisi atas & bawah (mirrored) |
| [`manufacturing/EduKit_v1_ERC_Report.json`](manufacturing/EduKit_v1_ERC_Report.json) & [`EduKit_v1_DRC_Report.json`](manufacturing/EduKit_v1_DRC_Report.json) | Laporan resmi verifikasi KiCad (`0 ERC errors/warnings`, `0 DRC errors`, `0 unconnected`) |

---

## Dokumentasi Lengkap & Firmware

- **Engineering Design Document (14 Bagian Lengkap + 7 Review Verifikasi):** [`docs/ENGINEERING_DESIGN_DOC.md`](docs/ENGINEERING_DESIGN_DOC.md)
- **Pinout & Panduan `.NET nanoFramework` (C#):** [`docs/PINOUT_AND_NANOFRAMEWORK.md`](docs/PINOUT_AND_NANOFRAMEWORK.md)
- **Panduan Order Manufaktur, Perakitan & DFM (JLCPCB/PCBWay):** [`docs/ASSEMBLY_AND_DFM_GUIDE.md`](docs/ASSEMBLY_AND_DFM_GUIDE.md)
- **Firmware Uji Mandiri `.NET nanoFramework`:** [`firmware/EduKitSelfTest/Program.cs`](firmware/EduKitSelfTest/Program.cs)
- **Proyek KiCad 9/10 Lengkap:** [`hardware/EduKit_v1.kicad_pro`](hardware/EduKit_v1.kicad_pro)

---

## Simulator 3D Interaktif (Blazor + Three.js + Blender 5.2)

EduKit v1.0 dilengkapi **aplikasi simulator hardware 3D interaktif** berbasis **ASP.NET Core Blazor (.NET 9)** dan **Three.js WebGL**, menggunakan model 3D PCB asli dari KiCad yang disempurnakan dan dikompresi Draco di **Blender 5.2** ([`edukit_v1.glb`](simulator/EduKitSimulator/wwwroot/models/edukit_v1.glb) — `1.41 MB`).

<p align="center">
  <img src="docs/screenshots/sim_3d_studio.png" alt="EduKit v1.0 Blazor + Three.js 3D Interactive Simulator" width="90%" />
</p>

<p align="center">
  <img src="docs/screenshots/sim_component_inspector.png" alt="EduKit v1.0 3D Component Inspector & Camera Focus" width="90%" />
</p>

### Fitur Simulator 3D
- **Interaksi 3D Langsung pada Board:** Klik tombol `SW1` (RESET), `SW2` (BOOT), `SW3` (Master Power Switch ON/OFF), D-Pad `SW4–SW7`, 4× `Touch Pad TP1–TP4`, `Joystick U16` (bergerak 2-axis), `EC11 Rotary Encoder SW8` (berputar 3D), `Potensiometer RV1` (berputar 0–270°), serta lihat `Servo SG90` & `Roda Motor DC TT` bergerak real-time!
- **Layar OLED 128×64 & Cincin 8× WS2812B Real-Time + Web Audio Buzzer:** Wajah robot OLED dan 8 LED RGB menyala langsung di atas model 3D, lengkap dengan suara buzzer pasif `BZ1` asli lewat Web Audio API browser.
- **6 Sample Project `.NET nanoFramework` Siap Jalankan + Live Code Editor:**
  1. `01. Robot Face & Rainbow Ring` — Animasi ekspresi wajah robot + cincin pelangi RGB
  2. `02. IoT Weather Station` — Simulasi `AHT20` (`0x38`), `BMP280` (`0x76`), `LM75B` (`0x48`), & `LDR`
  3. `03. Smart Servo & DC Motor Lab` — Kontrol `PCA9685` Servo SG90 & `DRV8833` Motor DC TT + Relay (`D11`)
  4. `04. Capacitive Touch Piano` — Mainkan nada musik C5–C6 langsung dari perut robot (`TP1–TP4`)
  5. `05. Ultrasonic & MQ Gas Safety Alarm` — Alarm `HC-SR04` + `MQ Gas` + `PIR` + strobo & kipas relay
  6. `06. Full Hardware Self-Test` — Pemindaian 7 alamat I2C & uji indikator `LOW_BAT` (`< 3.42 V`)
- **Ensiklopedia 34 Komponen Interaktif:** Klik pin callout berkode warna (Red/Blue/Green/Yellow) di 3D atau cari di tab **Komponen** untuk menerbangkan kamera 3D otomatis ke komponen tersebut beserta pinout, alamat I2C, nomor LCSC, harga BOM, dan snippet C# `.NET nanoFramework`.

### Cara Menjalankan Simulator 3D

```powershell
cd simulator/EduKitSimulator
dotnet run
```
Lalu buka **`http://localhost:5262`** di browser modern (Chrome / Edge / Firefox).

---

## Quick Start `.NET nanoFramework` (Hardware Fisik)

```powershell
# 1. Pasang nanoff CLI
dotnet tool install -g nanoff

# 2. Sambungkan USB-C (J1), geser saklar SW3 ke ON, lalu flash firmware nanoFramework
nanoff --target ESP32_REV0 --serialport COMx --update
```

Buka [`firmware/EduKitSelfTest/Program.cs`](firmware/EduKitSelfTest/Program.cs) di Visual Studio dengan ekstensi **.NET nanoFramework** dan tekan **F5** untuk menjalankan pemindaian otomatis seluruh 7 perangkat I2C onboard, melodi buzzer, pembacaan tegangan baterai, suhu `LM75B`, cahaya LDR, mikrofon MEMS, potensiometer, joystick, dan tombol D-Pad.

---

<p align="center">
  <b>EduKit v1.0 — Design by Gravicode Studios</b><br/>
  Dirancang dengan KiCad 10 + KiCad MCP · Siap Manufaktur JLCPCB &amp; PCBWay · Siap Kelas STEM &amp; .NET nanoFramework
</p>
