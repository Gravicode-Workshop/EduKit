namespace EduKitSimulator.Models;

public sealed record EduKitComponentInfo(
    string Id,
    string RefDes,
    string Name,
    string Zone,          // "POWER" | "COMM" | "SENSORS" | "ACTUATORS"
    string ShortRole,
    string Description,
    string PinOrAddress,
    string Specs,
    string LcscPart,
    string BomCostUsd,
    string NanoFrameworkSnippet,
    double PcbX,          // mm on 120x100 board (0..120)
    double PcbY,          // mm on 120x100 board (0..100)
    double HoverHeightMm, // mm above PCB top for callout pin / camera target
    bool IsBackSide = false,
    string? InteractiveAction = null
)
{
    // Exact Three.js world coordinates matching Blender export (scale 100 -> 1 unit = 10mm)
    public double ThreeX => (PcbX - 60.0) * 0.1;
    public double ThreeY => IsBackSide ? -(HoverHeightMm * 0.1) : (0.16 + HoverHeightMm * 0.1);
    public double ThreeZ => (PcbY - 50.0) * 0.1;

    public string ZoneColorHex => Zone switch
    {
        "POWER" => "#EF4444",
        "COMM" => "#3B82F6",
        "SENSORS" => "#10B981",
        "ACTUATORS" => "#F59E0B",
        _ => "#94A3B8"
    };

    public string ZoneLabel => Zone switch
    {
        "POWER" => "RED · POWER",
        "COMM" => "BLUE · COMM & CTRL",
        "SENSORS" => "GREEN · SENSORS",
        "ACTUATORS" => "YELLOW · ACTUATORS",
        _ => Zone
    };
}

public static class EduKitCatalog
{
    public static readonly IReadOnlyList<EduKitComponentInfo> All = new List<EduKitComponentInfo>
    {
        // ==================== CORE MCU & COMM (BLUE) ====================
        new("U2", "U2", "ESP32-WROOM-32E MCU", "COMM",
            "Otak Utama IoT (WiFi + BT + BLE)",
            "Modul mikrokontroler dual-core Xtensa 240 MHz dengan WiFi 802.11 b/g/n, Bluetooth Classic, dan BLE. Antena PCB ditempatkan menjorok ke puncak mahkota robot dengan zona bebas tembaga (RF Keepout) untuk sinyal maksimal. Sepenuhnya kompatibel dengan .NET nanoFramework tanpa memakai ADC2.",
            "3.3V · I2C(21/22) · SPI(18/19/23/5) · UART2(16/17)",
            "240 MHz Dual-Core · 4 MB Flash · WiFi/BT/BLE", "C701341", "$2.55",
            "Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);\nConfiguration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);",
            60.0, 17.0, 4.5),

        new("DS1", "DS1", "OLED 0.96\" SSD1306 (Wajah Robot)", "COMM",
            "Layar Ekspresi Robot & Telemetri 128×64",
            "Layar OLED monokrom 0.96 inci beresolusi 128×64 piksel di tengah wajah robot. Berkomunikasi via I2C (0x3C) dan dipasang di atas header/standoff agar mudah diganti di ruang kelas. Menampilkan ekspresi wajah robot, grafik sensor, dan menu interaktif.",
            "I2C 0x3C (SDA=GPIO21, SCL=GPIO22)",
            "128×64 px · SSD1306 · 3.3V I2C", "C5248080", "$1.65",
            "using var oled = new Ssd1306(I2cDevice.Create(new(1, 0x3C)));\noled.DrawString(10, 24, \"EduKit v1.0!\", 1);",
            60.0, 42.8, 8.2),

        new("U3", "U3", "CH340C USB-UART Bridge", "COMM",
            "Konverter USB ke Serial (Crystal-less)",
            "IC USB-to-UART tanpa kristal eksternal (osilator 12 MHz internal) yang dikombinasikan dengan sirkuit auto-reset & auto-boot dual NPN SS8050 (Q2, Q3). Siswa cukup tekan F5 di Visual Studio atau jalankan nanoff tanpa perlu menekan tombol BOOT manual.",
            "UART0 (TX=GPIO1, RX=GPIO3, 470Ω)",
            "SOIC-16 · Auto-Reset/Auto-Boot · Built-in Clock", "C84681", "$0.42",
            "// Flashing otomatis via CLI:\n// nanoff --target ESP32_REV0 --serialport COMx --update",
            41.95, 42.89, 2.5),

        new("U15", "U15", "PCF8574T 8-Bit I/O Expander", "COMM",
            "Ekspander Tombol D-Pad, PIR & RFID Reset",
            "Menambah 8 jalur I/O digital lewat bus I2C (alamat 0x20) agar pin GPIO ESP32 tetap lega. Menangani 4 tombol D-Pad (SW4–SW7 dengan RC debounce), tombol klik Encoder, tombol klik Joystick, input PIR (J7), dan pin RST RFID RC522.",
            "I2C 0x20 · P0–P3 D-Pad · P4 ENC · P5 JOY · P6 PIR · P7 RFID",
            "SOIC-16 · 8-Bit Quasi-Bidirectional I/O", "C86832", "$0.32",
            "using var pcf = I2cDevice.Create(new(1, 0x20));\nbyte buttons = ReadByte(pcf); // bit 0..3 = UP/DN/L/R",
            10.50, 61.50, 2.5),

        new("SW1", "SW1", "Tombol RESET (EN)", "COMM",
            "Reset Hardware ESP32",
            "Tombol taktil merah untuk me-restart ESP32 secara instan. Dilengkapi rangkaian RC 10kΩ + 1µF agar sinyal reset bebas pantulan (bounce-free).",
            "Pin EN (Active-Low)",
            "6×6 mm Tactile Switch · Red Cap", "C318884", "$0.03",
            "// Tekan di 3D untuk me-reboot firmware simulasi",
            22.00, 31.50, 5.8, false, "BTN_RESET"),

        new("SW2", "SW2", "Tombol BOOT (GPIO0)", "COMM",
            "Mode Bootloader / Tombol Ekstra",
            "Menarik GPIO0 ke LOW saat reset untuk masuk mode download firmware manual, atau dapat dipakai sebagai tombol fungsi tambahan setelah board menyala.",
            "GPIO0 (Pull-up 10kΩ)",
            "6×6 mm Tactile Switch · Blue Cap", "C318884", "$0.03",
            "var bootPin = gpio.OpenPin(0, PinMode.InputPullUp);",
            32.98, 31.63, 5.8, false, "BTN_BOOT"),

        new("DPAD", "SW4–SW7", "D-Pad 4 Tombol Pengguna", "COMM",
            "Navigasi UP / DOWN / LEFT / RIGHT",
            "Empat tombol taktil ergonomis bergaya konsol game di sisi kiri tubuh robot. Masing-masing dilengkapi filter RC debounce (10kΩ + 100nF) menuju PCF8574T (0x20) P0–P3. Klik langsung di model 3D untuk berinteraksi!",
            "PCF8574 (0x20) P0=UP, P1=DN, P2=LEFT, P3=RIGHT",
            "4× Tactile 6mm · Hardware RC Debounce", "C318884", "$0.12",
            "bool up = (pcfState & 0x01) == 0;\nbool right = (pcfState & 0x08) == 0;",
            22.50, 69.20, 6.2, false, "DPAD"),

        new("U16", "U16", "Thumb Joystick 2-Axis", "COMM",
            "Kontrol Analog Sumbu X/Y + Klik",
            "Joystick analog 2 sumbu bergaya gamepad. Sumbu X masuk ke ADS1115 AIN0 (16-bit presisi tinggi), sumbu Y ke ESP32 GPIO33 (ADC1 aman WiFi), dan tombol tekan ke PCF8574 P5. Gerakkan joystick di panel kontrol atau klik langsung di 3D!",
            "VRX=ADS1115 AIN0 · VRY=GPIO33 · SW=PCF8574 P5",
            "2-Axis Analog Gimbal + Tactile Click", "C2908689", "$0.48",
            "double joyY = adc.OpenChannel(5).ReadRatio(); // GPIO33\nshort joyX = ads1115.ReadRaw(InputMultiplexer.AIN0);",
            49.50, 74.00, 19.5, false, "JOYSTICK"),

        new("SW8", "SW8", "EC11 Rotary Encoder", "COMM",
            "Knob Putar Digital + Tombol Tekan",
            "Rotary encoder kuadratur 20-detent dengan tombol tekan internal. Dilengkapi filter RC 10kΩ + 100nF pada pin ENC_A (GPIO32) & ENC_B (GPIO25) sehingga pembacaan putaran super halus untuk navigasi menu atau kontrol kecepatan.",
            "ENC_A=GPIO32 · ENC_B=GPIO25 · SW=PCF8574 P4",
            "Alps EC11E · 20 Pulses/Rev + Push Switch", "C470766", "$0.35",
            "// Baca kuadratur pada GPIO32 & GPIO25\n// Klik atau scroll pada knob di simulator!",
            89.00, 66.20, 21.0, false, "ENCODER"),

        new("RV1", "RV1", "Potensiometer 10 kΩ Linear", "COMM",
            "Pengatur Analog Putar (0–3.3V)",
            "Potensiometer linear 10 kΩ vertikal untuk praktikum ADC, dimmer LED, pengatur sudut servo, atau threshold alarm. Terhubung ke GPIO39 (ADC1_CH3) yang 100% aman dipakai bersamaan dengan WiFi.",
            "GPIO39 (ADC1_CH3 / Sensor VN)",
            "Alps RK09K · 10 kΩ Linear Taper · 270°", "C226087", "$0.22",
            "double pct = adc.OpenChannel(3).ReadRatio() * 100.0;",
            105.30, 66.20, 20.0, false, "POT"),

        new("TOUCH", "TP1–TP4", "4× Capacitive Touch Pads", "COMM",
            "Pad Sentuh Kapasitif Aman ESD di Perut Robot",
            "Empat pad sentuh tembaga 10×10 mm yang dilapisi soldermask (tanpa tembaga terbuka, aman untuk anak) dan diproteksi resistor seri 1 kΩ (R59–R62) terhadap listrik statis (ESD). Klik masing-masing pad di 3D untuk memainkan nada piano sentuh!",
            "TP1=GPIO4(T0) · TP2=GPIO13(T4) · TP3=GPIO14(T6) · TP4=GPIO27(T7)",
            "4× 10mm Soldermask-Insulated Touch · 1kΩ ESD", "DNP (PCB)", "$0.00",
            "var touch = new TouchPad(0); // GPIO4 = TP1\nif (touch.Read() < threshold) PlayNote(523);",
            58.75, 64.00, 1.5, false, "TOUCH"),

        new("J21", "J21/J22", "Grove I2C & UART2 Ports", "COMM",
            "Konektor Ekspansi Standar Grove/JST-PH",
            "Port JST-PH 4-pin anti-terbalik untuk modul eksternal I2C 3.3V (J21) dan perangkat serial UART2 seperti modul GPS, LoRa, atau Bluetooth eksternal (J22: TX=GPIO17, RX=GPIO16).",
            "J21: I2C(21/22) · J22: UART2(TX=17, RX=16)",
            "JST-PH 2.0mm 4P Shrouded · 3.3V Logic", "C131340", "$0.12",
            "Configuration.SetPinFunction(17, DeviceFunction.COM3_TX);\nConfiguration.SetPinFunction(16, DeviceFunction.COM3_RX);",
            88.00, 21.95, 6.5),

        new("J4", "J4", "Header LCD 16×2 I2C (5V)", "COMM",
            "Port LCD Karakter 5V w/ Level Shifter",
            "Header 4-pin untuk LCD karakter 16×2 backpack I2C (0x27). Dilengkapi level shifter dua arah BSS138 (Q7, Q8) yang mengonversi sinyal I2C 3.3V ESP32 ke 5V secara aman.",
            "I2C 0x27 (5V via Q7/Q8 BSS138)",
            "2.54mm 4P Header · 5V Level-Shifted I2C", "C2883719", "$0.03",
            "using var lcd = new Lcd1602(new Pcf8574(I2cDevice.Create(new(1, 0x27))));",
            94.19, 12.50, 7.0),

        new("J24", "J24/J25", "Dual 10-Pin GPIO Breakouts", "COMM",
            "Header Breakout Semua Pin Utama & Power",
            "Dua baris header 10-pin 2.54 mm di kaki robot untuk eksperimen breadboard dan debugging dengan osiloskop/logic analyzer. Label lengkap (+3V3, +5V, GND, ADC, Touch, PWM, Ultrasonic) tercetak jelas di silkscreen.",
            "J24: 3V3,5V,G,36,39,34,35,32,25,33 · J25: 3V3,G,4,13,14,27,26,12,15,2",
            "2× 10P 2.54mm Color-Coded Pin Headers", "C2883725", "$0.12",
            "// Semua sinyal penting tersedia untuk probe & jumper breadboard",
            48.50, 96.80, 7.0),

        // ==================== POWER MANAGEMENT (RED) ====================
        new("J1", "J1", "USB-C 5V Power & Data", "POWER",
            "Port Programming, Daya & Pengisian Baterai",
            "Konektor USB-C 16-pin lengkap dengan resistor CC1/CC2 5.1 kΩ (kompatibel kabel USB-C to USB-C laptop modern), PTC fuse resettable 1.5A (F1), dan chip TVS ESD USBLC6-2SC6 (U6).",
            "VBUS 5V (1.5A PTC) + USB D+/D- (USBLC6 ESD)",
            "TYPE-C-31-M-12 · 5.1kΩ CC · 1.5A PTC", "C165948", "$0.14",
            "// Colok USB-C untuk daya, debug serial, dan isi baterai 18650",
            4.24, 41.00, 4.0, false, "TOGGLE_USB"),

        new("SW3", "SW3", "Master Power Switch", "POWER",
            "Saklar Utama ON / OFF Board",
            "Saklar geser SPDT yang memutus/menyambung jalur suplai utama ke regulator 3.3V dan beban board. Pengisian baterai TP4056 via USB-C tetap bekerja meski SW3 di posisi OFF! Klik di 3D untuk mematikan/menyalakan board.",
            "VSYS_PRE ↔ +5V System Rail",
            "SPDT Slide Switch · Red Actuator", "C431540", "$0.09",
            "// Klik saklar merah ini di 3D untuk ON/OFF simulasi EduKit!",
            18.00, 23.00, 6.5, false, "TOGGLE_POWER"),

        new("U1", "U1", "TLV75733PDBV Ultra-LDO 3.3V", "POWER",
            "Regulator 3.3V 1A Low-Dropout (225 mV)",
            "Upgrade utama di atas AMS1117! Dengan dropout hanya 225 mV pada 1A, ESP32-WROOM-32E dapat beroperasi stabil menggunakan baterai 18650 tunggal hingga tegangan turun ke 3.5V tanpa mengalami brownout saat WiFi memancarkan paket.",
            "IN: +5V/VBAT → OUT: +3V3 (1.0A max)",
            "SOT-23-5 · 1A · 225 mV Dropout · TI", "C485532", "$0.28",
            "// Memasok rel +3V3 bersih (22uF + 100nF bypass) ke ESP32 & sensor",
            28.33, 39.75, 2.5),

        new("U4", "U4", "TP4056 + DW01A + FS8205A", "POWER",
            "Charger Li-Ion 780mA & Proteksi Sel 18650",
            "Sistem baterai lengkap: TP4056 mengisi baterai 18650/LiPo pada arus aman ~780 mA (R17=1.5kΩ) dengan LED indikator CHRG (merah) & FULL (hijau), diproteksi DW01A + dual MOSFET FS8205A dari overcharge, over-discharge, dan hubung singkat.",
            "USB 5V → VBAT_PROT (4.2V max, 780mA)",
            "ESOP-8 + SOT-23-6 + TSSOP-8 · Load-Sharing AO3401A", "C16581", "$0.24",
            "// Cek tegangan baterai real-time lewat GPIO34 (pembagi 100k/100k):\ndouble vbat = adc.OpenChannel(6).ReadRatio() * 3.3 * 2.0;",
            21.00, 42.50, 2.5),

        new("U7", "U7/D6", "Low-Battery Hardware Detector", "POWER",
            "Indikator Baterai Lemah Otomatis (3.42V)",
            "Komparator presisi menggunakan referensi TL431DBZ + pembagi 10kΩ/27kΩ + transistor SS8050 yang otomatis menyalakan LED merah LOW_BAT (D6) ketika tegangan baterai turun di bawah 3.42V — bekerja meski MCU sedang tidur!",
            "Trip Threshold: 3.42 V (D6 Red LED)",
            "TL431 + SS8050 · Analog Comparator", "C181103", "$0.05",
            "// Geser slider Baterai < 3.42V di panel Sensors & Power untuk melihat D6 menyala!",
            25.50, 56.50, 2.5),

        new("BT1", "BT1", "18650 Battery Holder (Sisi Belakang)", "POWER",
            "Dudukan Baterai 18650 3.7V Keystone 1042",
            "Terpasang rapi di sisi belakang PCB agar permukaan depan robot bersih dan aman untuk anak-anak. Dudukan berada di atas area SMD-only (tanpa kaki solder tajam di bawah baterai) dengan tanda polaritas +/- super jelas dan cheat sheet I2C di bawahnya.",
            "3.7V Li-Ion 18650 (Back Side · Protected)",
            "Keystone 1042 · Back-Mounted · NPTH Bosses", "C2918238", "$0.58",
            "// Klik tombol kamera 'Back 18650' untuk melihat sisi belakang PCB!",
            60.00, 47.50, 14.0, true),

        new("J2", "J2/J3", "5V Ext Terminal & JST-PH Batt", "POWER",
            "Opsi Suplai 5V Eksternal & Baterai LiPo",
            "Terminal sekrup J2 untuk catu daya 5V eksternal (terproteksi PTC fuse 2A F2 + dioda anti-terbalik SS34 D2) dan konektor JST-PH 2-pin J3 untuk baterai LiPo 3.7V standar.",
            "J2: 5V Ext (2A PTC + SS34) · J3: LiPo 3.7V",
            "3.5mm Phoenix Terminal + 2.0mm JST-PH", "C8465", "$0.12",
            "// Jangan gunakan 18650 (BT1) dan LiPo (J3) secara bersamaan!",
            24.00, 17.50, 7.5),

        // ==================== SENSORS (GREEN) ====================
        new("U8", "U8", "AHT20 Humidity & Temp Sensor", "SENSORS",
            "Sensor Suhu & Kelembaban Digital Presisi",
            "Sensor kelembaban relatif (±2% RH) dan suhu (±0.3°C) generasi modern pengganti DHT22 yang jauh lebih mungil, cepat, dan akurat. Berkomunikasi melalui bus I2C standar pada alamat 0x38.",
            "I2C 0x38 (SDA=GPIO21, SCL=GPIO22)",
            "ASAIR AHT20 · ±2% RH · ±0.3°C · SMD-6", "C704628", "$0.68",
            "using var aht = new Aht20(I2cDevice.Create(new(1, 0x38)));\nvar temp = aht.GetTemperature().DegreesCelsius;",
            78.50, 42.50, 2.2),

        new("U9", "U9", "BMP280 Barometric Pressure", "SENSORS",
            "Sensor Tekanan Udara & Altimeter",
            "Sensor tekanan barometrik presisi tinggi dari Bosch Sensortec untuk proyek stasiun cuaca dan pengukuran ketinggian (altimeter). Pin SDO ditarik ke GND via R63 (10kΩ) untuk mengunci alamat I2C di 0x76.",
            "I2C 0x76 (SDO → GND via 10kΩ R63)",
            "Bosch LGA-8 · 300–1100 hPa · ±1 m Alt", "C83291", "$1.15",
            "using var bmp = new Bmp280(I2cDevice.Create(new(1, 0x76)));\nvar hPa = bmp.Read().Pressure.Hectopascals;",
            78.50, 48.00, 2.2),

        new("U10", "U10", "LM75B Digital Temp Sensor", "SENSORS",
            "Sensor Suhu Presisi 11-Bit (0.125°C)",
            "Sensor suhu digital I2C beresolusi 0.125°C di alamat 0x48. Ideal untuk demonstrasi kalibrasi multi-sensor bersama AHT20 dan BMP280 di kelas STEM.",
            "I2C 0x48 (A0=A1=A2=GND)",
            "NXP SOIC-8 · ±1°C · 0.125°C Resolution", "C12824", "$0.24",
            "var lm75 = I2cDevice.Create(new(1, 0x48));\n// Register 0x00: 11-bit two's complement * 0.125°C",
            86.50, 40.50, 2.5),

        new("U12", "U12", "ADS1115 16-Bit 4-Ch ADC", "SENSORS",
            "Ekspander ADC 16-Bit Aman WiFi",
            "Konverter analog-ke-digital presisi 16-bit dengan PGA internal (alamat 0x49, ADDR ke +3V3 agar tidak bentrok dengan LM75B). Membaca Joystick X (AIN0), Soil Moisture (AIN1), Rain Sensor (AIN2), dan MQ Gas Sensor (AIN3 dengan pembagi 5V→3.3V).",
            "I2C 0x49 · AIN0..AIN3 (16-Bit PGA)",
            "TI MSOP-10 · 860 SPS · 16-Bit Resolution", "C37593", "$1.35",
            "using var ads = new Ads1115(I2cDevice.Create(new(1, 0x49)));\nvar gasVolts = ads.ReadVoltage(InputMultiplexer.AIN3);",
            86.50, 48.00, 2.2),

        new("MK1", "MK1", "Knowles MEMS Mic + LMV321", "SENSORS",
            "Mikrofon Suara & Preamp AC 11×",
            "Mikrofon MEMS Knowles (SPM0687LR5H-1) dengan preamp op-amp rail-to-rail LMV321 (penguatan 11×, bias DC 1.65V) menuju GPIO35 (ADC1_CH7). Posisi lubang akustik bebas dari holder baterai belakang sehingga suara jernih untuk deteksi tepuk tangan/VU meter.",
            "GPIO35 (ADC1_CH7 · 1.65V Mid-Rail Bias)",
            "Knowles LGA-6 + TI LMV321 · 11× AC Gain", "C2847985", "$0.84",
            "double micMv = adc.OpenChannel(7).ReadRatio() * 3300.0;",
            78.50, 31.00, 2.5),

        new("BZ1", "BZ1", "Passive Buzzer (Melodi PWM)", "SENSORS",
            "Buzzer Musik & Alarm Terproteksi",
            "Buzzer pasif 12mm yang digerakkan transistor NPN SS8050 (Q9) + dioda flyback SS34 (D7). Pin kontrol GPIO12 memiliki pull-down 10kΩ (R36) agar selalu LOW saat ESP32 boot. Mendukung Web Audio API langsung di browser simulator ini!",
            "GPIO12 (PWM · Boot-Safe 10kΩ Pull-down R36)",
            "12×9.5 mm Passive 16Ω · Play Any Frequency", "C96134", "$0.18",
            "using var pwm = PwmChannel.CreateFromPin(12, 880, 0.5);\npwm.Start(); Thread.Sleep(150); pwm.Stop();",
            102.14, 26.23, 10.5, false, "BEEP"),

        new("R33", "R33", "GL5528 LDR Light Sensor", "SENSORS",
            "Sensor Intensitas Cahaya Onboard",
            "Resistor peka cahaya (CdS Photoresistor) yang dirangkai sebagai pembagi tegangan bersama R34 (10kΩ) ke GPIO36 (ADC1_CH0) untuk proyek lampu otomatis dan pemantau cahaya ruangan.",
            "GPIO36 (ADC1_CH0 / Sensor VP)",
            "5mm CdS LDR · 10kΩ Divider · WiFi-Safe ADC1", "C539773", "$0.05",
            "double lightPct = adc.OpenChannel(0).ReadRatio() * 100.0;",
            98.00, 17.20, 6.0),

        new("J6", "J6–J12", "Header Sensor Eksternal Lengkap", "SENSORS",
            "HC-SR04, PIR, Soil, Rain, MQ Gas, MPU6050, RFID",
            "Deretan konektor siap colok di bagian bawah-kiri: HC-SR04 (J6 dgn divider 5V→3.3V bawaan di ECHO!), PIR (J7), Soil (J8), Rain (J9), MQ Gas (J10 dgn divider 5V→3.3V bawaan!), MPU6050 I2C 0x68 (J11), dan RFID RC522 VSPI (J12).",
            "G15/G2(HC-SR04) · ADS1115(Soil/Rain/Gas) · VSPI(RFID)",
            "Built-in 5V→3.3V Level Protection · Grove/JST-PH", "C131340", "$0.48",
            "// Semua sensor 5V (HC-SR04 & MQ Gas) sudah aman lewat divider onboard!",
            34.50, 86.00, 7.0),

        // ==================== ACTUATORS (YELLOW) ====================
        new("LED_RING", "LED1–LED8", "8× WS2812B RGB Perimeter Ring", "ACTUATORS",
            "Cincin 8 LED RGB Addressable + Strip Eksternal",
            "Delapan LED pintar WS2812B-V5 mengelilingi mahkota, telinga, dan kaki robot pada satu jalur data GPIO26 (resistor pelindung 330Ω R31 + 8× kapasitor 100nF), dan bersambung ke header J5 untuk LED strip tambahan. Menyala real-time di simulator 3D!",
            "GPIO26 (RMT/NeoPixel) → LED1..LED8 → J5 Strip",
            "8× PLCC-4 5050 · 24-Bit True Color · 5V", "C2761795", "$0.64",
            "var neo = new Ws2812b(26, 8);\nneo.Image.SetPixel(0, 0, Color.Cyan); neo.Update();",
            88.50, 12.50, 3.0),

        new("U13", "U13", "PCA9685 16-Ch 12-Bit PWM", "ACTUATORS",
            "Kontroler Servo, Motor, Stepper & Relay (0x40)",
            "IC generator PWM 16-channel 12-bit hardware via I2C (0x40) yang menghasilkan sinyal 50 Hz bebas jitter untuk Servo 1/2 (J17/J18, proteksi 330Ω), driver H-bridge DRV8833 (CH2–CH5), Relay (CH6), dan PWM eksternal (J19).",
            "I2C 0x40 · CH0–1 Servo · CH2–5 Motor · CH6 Relay",
            "NXP TSSOP-28 · 12-Bit (4096 steps) · 24–1526 Hz", "C53139", "$0.78",
            "using var pca = new Pca9685(I2cDevice.Create(new(1, 0x40)));\npca.SetDutyCycle(0, 0.075); // Servo 1 -> 90 derajat",
            71.50, 76.20, 2.5),

        new("U14", "U14", "DRV8833 Dual H-Bridge + Terminals", "ACTUATORS",
            "Driver 2× DC Motor / Stepper (1.5A RMS)",
            "Dual H-bridge tegangan rendah 2.7–10.8V yang mampu menggerakkan 2 motor DC bolak-balik (J14, J15) atau 1 motor stepper bipolar (J16). Dilengkapi resistor current-sense 0.22Ω (R64/R65), kapasitor bulk 100µF (C29), dan terminal VMOT eksternal (J13).",
            "PCA9685 CH2–CH5 + nSLEEP CH9 · Out: J14, J15, J16",
            "TI TSSOP-16 · 1.5A RMS / 2A Peak · 0.22Ω Sense", "C50506", "$0.65",
            "// Gerakkan Motor DC A maju 75%:\npca.SetDutyCycle(2, 0.75); pca.SetDutyCycle(3, 0.0);",
            93.00, 82.00, 8.5),

        new("J20", "J20/Q10/D11", "Protected Relay Output & LED", "ACTUATORS",
            "Driver Relay Low-Side + Flyback + LED Kuning",
            "Stage penggerak relay terproteksi menggunakan transistor SS8050 (Q10), dioda flyback SS34 (D10), dan indikator LED kuning (D11) yang menyala saat relay aktif via PCA9685 Channel 6.",
            "PCA9685 CH6 → Q10 → J20 + D11 Yellow LED",
            "Open-Collector 500mA · SS34 Flyback · Yellow LED", "C2150", "$0.08",
            "pca.SetDutyCycle(6, 1.0); // Relay ON & LED D11 Kuning menyala!",
            77.96, 87.60, 7.0),

        new("EXT_ACT", "VIRTUAL", "Bench Servo SG90 & TT DC Motor", "ACTUATORS",
            "Aktuator 3D Virtual Terhubung ke J17 & J14",
            "Periferal simulasi 3D di sisi kanan board (Mini Servo SG90 pada J17 & Roda Motor DC TT pada J14) agar siswa langsung melihat gerakan fisik sudut servo (0°–180°) dan kecepatan/arah putar roda saat menjalankan kode!",
            "Servo → J17 (PCA9685 CH0) · Motor → J14 (DRV8833 A)",
            "Virtual 3D Bench Twin · Real-Time Kinematics", "VIRTUAL", "Included",
            "// Jalankan Sample #3 'Smart Servo & DC Motor Lab' untuk menggerakkannya!",
            142.0, 53.0, 16.0),
    };
}
