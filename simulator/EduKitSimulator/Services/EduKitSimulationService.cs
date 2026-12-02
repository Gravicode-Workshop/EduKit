using System.Globalization;
using System.Text.RegularExpressions;
using EduKitSimulator.Models;

namespace EduKitSimulator.Services;

/// <summary>
/// Virtual ESP32-WROOM-32E + .NET nanoFramework hardware runtime for EduKit v1.0.
/// Executes the 6 built-in interactive sample apps AND parses user-edited C# / parameter changes live!
/// </summary>
public sealed class EduKitSimulationService : IDisposable
{
    public EduKitHardwareState State { get; } = new();
    public List<string> SerialLog { get; } = new();
    public string ActiveSampleId { get; private set; } = "robot-face";
    public string EditableCode { get; set; } = string.Empty;
    public bool IsRunning { get; private set; } = true;
    public double SimulationSeconds { get; private set; }

    public event Action? OnStateChanged;

    private PeriodicTimer? _timer;
    private CancellationTokenSource? _cts;
    private int _tick;
    private int _lastLogTick = -100;
    private bool _playedStartup;
    private string? _lastTouchTone;

    // Parsed live overrides from user-edited C# code!
    private double _parsedSpeed = 1.0;
    private double _parsedGasThreshold = 450.0;
    private double _parsedDistThreshold = 20.0;
    private string? _parsedCustomOledTitle;
    private string? _parsedCustomOledLine;
    private string? _parsedSolidHex;
    private int? _parsedServoFixed;
    private double? _parsedMotorFixed;
    private bool? _parsedRelayFixed;

    public static readonly IReadOnlyList<EduKitSampleProject> Samples = new List<EduKitSampleProject>
    {
        new("robot-face", "01", "Robot Face & Rainbow Ring",
            "Ekspresi OLED + Cincin 8× WS2812B + Buzzer + D-Pad/Encoder",
            "Display & RGB",
"""
// Sample 01: Robot Face & Rainbow WS2812B Ring (.NET nanoFramework)
// Coba ubah Speed, OledTitle, atau tekan D-Pad / Touch Pad di board 3D!
using System.Device.I2c;
using Iot.Device.Ws28xx.Esp32;

const double Speed = 1.2;
const string OledTitle = "EduKit v1.0";
const string OledMessage = "Halo! Gravicode";

// Setup: OLED 0x3C (GPIO21/22), 8x WS2812B (GPIO26), Buzzer (GPIO12)
// Interaksi 3D:
//   - Tekan D-Pad UP/DOWN/LEFT/RIGHT -> ubah ekspresi mata robot!
//   - Putar Encoder (SW8) atau Pot (RV1) -> ubah kecepatan pelangi RGB!
//   - Sentuh Pad TP1..TP4 -> bunyikan nada ceria di Buzzer BZ1!
"""),

        new("weather-station", "02", "IoT Weather Station (AHT20 + BMP280)",
            "Baca AHT20 (0x38), BMP280 (0x76), LM75B (0x48) & LDR (GPIO36)",
            "Sensors & I2C",
"""
// Sample 02: Environmental Weather Station (.NET nanoFramework)
// Geser slider Temp, Humidity, Pressure & LDR di tab 'Sensors & Power'!
using Iot.Device.Ahtxx;
using Iot.Device.Bmxx80;

const string OledTitle = "WEATHER IOT";
// I2C Bus 1 (SDA=GPIO21, SCL=GPIO22):
//   - AHT20  (0x38): Suhu & Kelembaban Relatif
//   - BMP280 (0x76): Tekanan Barometrik (hPa) & Estimasi Ketinggian
//   - LM75B  (0x48): Suhu Referensi 11-Bit (0.125°C)
//   - GL5528 LDR (GPIO36 ADC1): Intensitas Cahaya (100% WiFi-safe!)
// Warna WS2812B otomatis berubah: Biru (<22°C) -> Hijau -> Oranye -> Merah (>34°C)
"""),

        new("motor-servo-lab", "03", "Smart Servo & DC Motor Lab",
            "Kontrol Servo SG90 (PCA9685) + Motor DC TT (DRV8833) + Relay",
            "Robotics & Actuators",
"""
// Sample 03: PCA9685 Servo & DRV8833 Motor Lab (.NET nanoFramework)
// Putar Potensiometer RV1 / Joystick U16 / tekan D-Pad untuk gerak 3D!
using Iot.Device.Pwm.Pca9685;

const string OledTitle = "ACTUATOR LAB";
// PCA9685 (I2C 0x40):
//   - CH0 -> Servo SG90 3D (J17): mengikuti sudut Potensiometer RV1 (0°-180°)
//   - CH2/CH3 -> DRV8833 DC Motor A (J14): dikontrol Joystick Y / D-Pad UP-DOWN!
//   - CH6 -> Relay Module (J20 + LED Kuning D11): toggle dengan D-Pad RIGHT / Touch TP4!
// Tips: Kamu juga bisa tulis 'const int ServoAngle = 135;' atau 'const double MotorSpeed = 0.8;'
"""),

        new("touch-piano", "04", "Capacitive Touch Piano (4-Key)",
            "Sentuh TP1–TP4 di perut robot untuk mainkan melodi Web Audio!",
            "Touch & Audio",
"""
// Sample 04: Capacitive Touch Piano (.NET nanoFramework)
// Klik langsung 4 Touch Pad (TP1..TP4) di perut robot 3D!
// Pastikan suara speaker/browser aktif untuk mendengar Buzzer BZ1!
using System.Device.Pwm;

const string OledTitle = "TOUCH PIANO";
// Pemetaan Nada & Pad Kapasitif (Proteksi ESD 1kΩ):
//   - TP1 (GPIO4  / T0) -> Do  (C5 = 523 Hz) · Cyan
//   - TP2 (GPIO13 / T4) -> Mi  (E5 = 659 Hz) · Emerald
//   - TP3 (GPIO14 / T6) -> Sol (G5 = 784 Hz) · Amber
//   - TP4 (GPIO27 / T7) -> Do' (C6 = 1047 Hz) · Magenta
// Putar Encoder SW8 untuk menggeser oktaf nada (+1 / -1)!
"""),

        new("safety-alarm", "05", "Ultrasonic & MQ Gas Safety Alarm",
            "HC-SR04 (GPIO15/2) + MQ Gas (ADS1115 AIN3) + PIR + Relay",
            "Smart Security",
"""
// Sample 05: Smart Ultrasonic & Gas Alarm (.NET nanoFramework)
// Turunkan jarak HC-SR04 < 20 cm atau naikkan MQ Gas > 450 ppm di panel Sensors!
using Iot.Device.Ads1115;

const string OledTitle = "SAFETY GUARD";
const double GasThreshold = 450.0;
const double DistThreshold = 20.0;

// Proteksi Hardware Bawaan EduKit v1.0:
//   - HC-SR04 ECHO -> 1k/2k 5V->3.3V divider ke GPIO2 (boot-safe LOW)
//   - MQ Gas AO    -> 10k/20k 5V->3.3V divider ke ADS1115 AIN3 (0x49)
//   - PIR Motion   -> PCF8574 P6 (0x20)
// Saat bahaya terdeteksi: Strobo Merah WS2812B + Alarm BZ1 + Relay Kipas ON (D11)!
"""),

        new("self-test", "06", "Full Hardware Self-Test (Program.cs)",
            "Scan 7 Perangkat I2C + Monitor VBAT 3.42V + Telemetri Penuh",
            "Diagnostics",
"""
// Sample 06: EduKit v1.0 Official Self-Test (firmware/EduKitSelfTest/Program.cs)
// Sesuai 100% dengan kode .NET nanoFramework siap-flash di folder firmware/!
using System.Diagnostics;
using System.Device.I2c;
using System.Device.Adc;

const string OledTitle = "SELF-TEST OK";
// Memindai seluruh 7 perangkat I2C onboard tanpa konflik alamat:
//   0x20 PCF8574 | 0x38 AHT20 | 0x3C OLED | 0x40 PCA9685
//   0x48 LM75B   | 0x49 ADS1115 | 0x76 BMP280
// Coba turunkan Battery Voltage < 3.42V di tab 'Sensors & Power'
// untuk menguji LED Merah LOW_BAT (D6 via TL431DBZ)!
""")
    };

    public EduKitSimulationService()
    {
        SelectSample("robot-face", autoStart: true);
    }

    public void StartLoop()
    {
        if (_cts != null) return;
        _cts = new CancellationTokenSource();
        _timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50)); // 20 Hz silky-smooth simulation
        _ = RunLoopAsync(_cts.Token);
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        try
        {
            while (_timer != null && await _timer.WaitForNextTickAsync(ct))
            {
                if (IsRunning && State.SystemPowered)
                {
                    SimulationSeconds += 0.05;
                    _tick++;
                    StepSimulation();
                }
                else if (!State.SystemPowered)
                {
                    for (int i = 0; i < 8; i++) State.RgbLeds[i] = "#090D16";
                    State.MotorASpeed = 0;
                    State.MotorBSpeed = 0;
                    State.RelayOn = false;
                }
                OnStateChanged?.Invoke();
            }
        }
        catch (OperationCanceledException) { }
    }

    public void SelectSample(string sampleId, bool autoStart = true)
    {
        var sample = Samples.FirstOrDefault(s => s.Id == sampleId) ?? Samples[0];
        ActiveSampleId = sample.Id;
        EditableCode = sample.Code;
        ParseUserCodeDirectives(EditableCode);
        _tick = 0;
        _lastLogTick = -100;
        _playedStartup = false;
        SimulationSeconds = 0;

        Log($"[IDE] Loaded Sample {sample.Number}: {sample.Title}");
        if (autoStart)
        {
            IsRunning = true;
            if (State.SystemPowered)
            {
                State.TriggerBuzzer(880, 75);
            }
        }
        OnStateChanged?.Invoke();
    }

    public void RunEditedCode()
    {
        ParseUserCodeDirectives(EditableCode);
        IsRunning = true;
        _tick = 0;
        _lastLogTick = -100;
        _playedStartup = false;
        Log($"[BUILD] Compiled .NET nanoFramework script ({ActiveSampleId}) -> Deploying to virtual ESP32-WROOM-32E...");
        if (!string.IsNullOrEmpty(_parsedCustomOledTitle))
            Log($"[CFG] OledTitle = \"{_parsedCustomOledTitle}\"");
        if (Math.Abs(_parsedSpeed - 1.0) > 0.01)
            Log($"[CFG] Speed = {_parsedSpeed:F2}x");
        if (!string.IsNullOrEmpty(_parsedSolidHex))
            Log($"[CFG] Solid RGB override = {_parsedSolidHex}");
        if (State.SystemPowered)
            State.TriggerBuzzer(1047, 85);
        OnStateChanged?.Invoke();
    }

    public void StopExecution()
    {
        IsRunning = false;
        State.MotorASpeed = 0;
        State.MotorBSpeed = 0;
        State.RelayOn = false;
        Log("[MCU] Execution paused.");
        OnStateChanged?.Invoke();
    }

    public void ResetMcu()
    {
        State.BtnReset = true;
        _tick = 0;
        _lastLogTick = -100;
        _playedStartup = false;
        SimulationSeconds = 0;
        State.EncoderSteps = 0;
        State.RelayOn = false;
        State.MotorASpeed = 0;
        State.MotorBSpeed = 0;
        Log("[ESP32] rst:0x1 (POWERON_RESET), boot:0x13 (SPI_FAST_FLASH_BOOT)");
        Log("[nanoCLR] EduKit v1.0 — Design by Gravicode Studios | Ready!");
        if (State.SystemPowered)
            State.TriggerBuzzer(659, 80);
        OnStateChanged?.Invoke();

        _ = Task.Delay(220).ContinueWith(_ =>
        {
            State.BtnReset = false;
            OnStateChanged?.Invoke();
        });
    }

    public void Handle3DInteraction(string action, string? payload = null)
    {
        switch (action)
        {
            case "TOGGLE_POWER":
                State.PowerSwitchOn = !State.PowerSwitchOn;
                Log(State.PowerSwitchOn ? "[PWR] SW3 Master Switch -> ON (+3V3 TLV75733 active)" : "[PWR] SW3 Master Switch -> OFF");
                if (State.SystemPowered) State.TriggerBuzzer(784, 70);
                break;

            case "TOGGLE_USB":
                State.UsbConnected = !State.UsbConnected;
                Log(State.UsbConnected ? "[USB] USB-C 5V Connected (TP4056 Load-Sharing active)" : "[USB] USB-C Disconnected -> Running on 18650 Battery");
                break;

            case "BTN_RESET":
                ResetMcu();
                return;

            case "BTN_BOOT":
                PulseFlag(v => State.BtnBoot = v);
                Log("[GPIO0] BOOT button pressed");
                break;

            case "BTN_UP":
                PulseFlag(v => State.BtnUp = v);
                State.OledEmotion = "excited";
                if (ActiveSampleId == "motor-servo-lab") State.MotorASpeed = Math.Clamp(State.MotorASpeed + 0.35, -1.0, 1.0);
                Log("[PCF8574 P0] BTN1_UP pressed");
                State.TriggerBuzzer(659, 60);
                break;

            case "BTN_DOWN":
                PulseFlag(v => State.BtnDown = v);
                State.OledEmotion = "sleepy";
                if (ActiveSampleId == "motor-servo-lab") State.MotorASpeed = Math.Clamp(State.MotorASpeed - 0.35, -1.0, 1.0);
                Log("[PCF8574 P1] BTN2_DOWN pressed");
                State.TriggerBuzzer(440, 60);
                break;

            case "BTN_LEFT":
                PulseFlag(v => State.BtnLeft = v);
                State.OledEmotion = "wink";
                if (ActiveSampleId == "motor-servo-lab") State.MotorASpeed = 0;
                Log("[PCF8574 P2] BTN3_LEFT pressed");
                State.TriggerBuzzer(523, 60);
                break;

            case "BTN_RIGHT":
                PulseFlag(v => State.BtnRight = v);
                State.OledEmotion = "happy";
                if (ActiveSampleId == "motor-servo-lab") State.RelayOn = !State.RelayOn;
                Log("[PCF8574 P3] BTN4_RIGHT pressed");
                State.TriggerBuzzer(784, 60);
                break;

            case "TOUCH_1": TriggerTouch(0, 523, "TP1 (GPIO4 · C5)"); break;
            case "TOUCH_2": TriggerTouch(1, 659, "TP2 (GPIO13 · E5)"); break;
            case "TOUCH_3": TriggerTouch(2, 784, "TP3 (GPIO14 · G5)"); break;
            case "TOUCH_4": TriggerTouch(3, 1047, "TP4 (GPIO27 · C6)"); break;

            case "ENCODER_STEP":
                int delta = int.TryParse(payload, out var d) ? d : 1;
                State.EncoderSteps += delta;
                Log($"[EC11] Rotary Encoder step -> {State.EncoderSteps}");
                State.TriggerBuzzer(delta > 0 ? 1100 : 880, 35);
                break;

            case "POT_STEP":
                State.PotPercent = (State.PotPercent + 15.0) % 105.0;
                if (State.PotPercent > 100.0) State.PotPercent = 0.0;
                Log($"[ADC1_CH3] RV1 Potentiometer -> {State.PotPercent:F0}%");
                break;

            case "JOY_NUDGE":
                // Cycle joystick direction cleanly when clicked directly on 3D cap
                if (Math.Abs(State.JoystickX) < 0.1 && Math.Abs(State.JoystickY) < 0.1) { State.JoystickX = 0.85; State.JoystickY = 0.7; }
                else if (State.JoystickX > 0.1) { State.JoystickX = -0.85; State.JoystickY = -0.7; }
                else { State.JoystickX = 0.0; State.JoystickY = 0.0; }
                Log($"[JOYSTICK] X={State.JoystickX:F2} (ADS1115 AIN0), Y={State.JoystickY:F2} (GPIO33)");
                break;

            case "BEEP":
                State.TriggerBuzzer(880, 140);
                Log("[GPIO12] BZ1 Passive Buzzer beep (880 Hz, 140 ms)");
                break;
        }
        OnStateChanged?.Invoke();
    }

    private void TriggerTouch(int idx, int baseFreq, string label)
    {
        State.TouchPads[idx] = true;
        int octaveShift = Math.Clamp(State.EncoderSteps / 4, -1, 1);
        double mult = octaveShift == 1 ? 2.0 : (octaveShift == -1 ? 0.5 : 1.0);
        int freq = (int)(baseFreq * mult);
        _lastTouchTone = $"{label} ({freq} Hz)";
        State.TriggerBuzzer(freq, 180);
        if (ActiveSampleId == "motor-servo-lab" && idx == 3)
            State.RelayOn = !State.RelayOn;
        Log($"[TOUCH] {label} touched -> Buzzer {freq} Hz");

        _ = Task.Delay(380).ContinueWith(_ =>
        {
            State.TouchPads[idx] = false;
            OnStateChanged?.Invoke();
        });
    }

    private void PulseFlag(Action<bool> setter)
    {
        setter(true);
        _ = Task.Delay(260).ContinueWith(_ =>
        {
            setter(false);
            OnStateChanged?.Invoke();
        });
    }

    private void ParseUserCodeDirectives(string code)
    {
        _parsedSpeed = 1.0;
        _parsedGasThreshold = 450.0;
        _parsedDistThreshold = 20.0;
        _parsedCustomOledTitle = null;
        _parsedCustomOledLine = null;
        _parsedSolidHex = null;
        _parsedServoFixed = null;
        _parsedMotorFixed = null;
        _parsedRelayFixed = null;

        if (string.IsNullOrWhiteSpace(code)) return;

        var mSpeed = Regex.Match(code, @"Speed\s*=\s*([0-9]+(?:\.[0-9]+)?)");
        if (mSpeed.Success && double.TryParse(mSpeed.Groups[1].Value, CultureInfo.InvariantCulture, out var spd))
            _parsedSpeed = Math.Clamp(spd, 0.1, 5.0);

        var mGas = Regex.Match(code, @"GasThreshold\s*=\s*([0-9]+(?:\.[0-9]+)?)");
        if (mGas.Success && double.TryParse(mGas.Groups[1].Value, CultureInfo.InvariantCulture, out var gas))
            _parsedGasThreshold = Math.Clamp(gas, 50, 950);

        var mDist = Regex.Match(code, @"DistThreshold\s*=\s*([0-9]+(?:\.[0-9]+)?)");
        if (mDist.Success && double.TryParse(mDist.Groups[1].Value, CultureInfo.InvariantCulture, out var dist))
            _parsedDistThreshold = Math.Clamp(dist, 4, 250);

        var mTitle = Regex.Match(code, @"OledTitle\s*=\s*""([^""]{1,18})""");
        if (mTitle.Success) _parsedCustomOledTitle = mTitle.Groups[1].Value;

        var mMsg = Regex.Match(code, @"OledMessage\s*=\s*""([^""]{1,22})""");
        if (mMsg.Success) _parsedCustomOledLine = mMsg.Groups[1].Value;

        var mCol = Regex.Match(code, @"LedColor\s*=\s*""(#[0-9A-Fa-f]{6})""");
        if (mCol.Success) _parsedSolidHex = mCol.Groups[1].Value;

        var mSrv = Regex.Match(code, @"ServoAngle\s*=\s*([0-9]+)");
        if (mSrv.Success && int.TryParse(mSrv.Groups[1].Value, out var ang))
            _parsedServoFixed = Math.Clamp(ang, 0, 180);

        var mMot = Regex.Match(code, @"MotorSpeed\s*=\s*(-?[0-9]+(?:\.[0-9]+)?)");
        if (mMot.Success && double.TryParse(mMot.Groups[1].Value, CultureInfo.InvariantCulture, out var ms))
            _parsedMotorFixed = Math.Clamp(ms, -1.0, 1.0);

        var mRly = Regex.Match(code, @"RelayOn\s*=\s*(true|false)", RegexOptions.IgnoreCase);
        if (mRly.Success) _parsedRelayFixed = mRly.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private void StepSimulation()
    {
        double t = SimulationSeconds;
        switch (ActiveSampleId)
        {
            case "robot-face":
                StepRobotFace(t);
                break;
            case "weather-station":
                StepWeatherStation(t);
                break;
            case "motor-servo-lab":
                StepMotorServoLab(t);
                break;
            case "touch-piano":
                StepTouchPiano(t);
                break;
            case "safety-alarm":
                StepSafetyAlarm(t);
                break;
            case "self-test":
                StepSelfTest(t);
                break;
        }

        // Apply optional explicit user overrides from code editor!
        if (!string.IsNullOrEmpty(_parsedSolidHex))
        {
            for (int i = 0; i < 8; i++) State.RgbLeds[i] = _parsedSolidHex;
        }
        if (_parsedServoFixed.HasValue) State.Servo1Angle = _parsedServoFixed.Value;
        if (_parsedMotorFixed.HasValue) State.MotorASpeed = _parsedMotorFixed.Value;
        if (_parsedRelayFixed.HasValue) State.RelayOn = _parsedRelayFixed.Value;
    }

    private void StepRobotFace(double t)
    {
        State.OledMode = "face";
        State.OledTitle = _parsedCustomOledTitle ?? "EduKit v1.0";
        State.OledLine1 = _parsedCustomOledLine ?? "Design by Gravicode";
        State.OledLine2 = $"ENC:{State.EncoderSteps:+#;-#;0} POT:{State.PotPercent:F0}%";
        State.OledLine3 = State.LowBatteryHardware ? "LOW BAT < 3.42V!" : $"VBAT:{State.BatteryVoltage:F2}V WiFi OK";

        // Periodic friendly wink animation if no button overrides
        if (!State.BtnUp && !State.BtnDown && !State.BtnLeft && !State.BtnRight)
        {
            double cycle = t % 5.0;
            State.OledEmotion = cycle > 4.55 ? "wink" : "happy";
        }

        double speed = _parsedSpeed * (0.4 + (State.PotPercent / 100.0) * 1.8);
        for (int i = 0; i < 8; i++)
        {
            double hue = ((t * 90.0 * speed) + i * 45.0 + State.EncoderSteps * 15.0) % 360.0;
            if (hue < 0) hue += 360.0;
            State.RgbLeds[i] = HslToHex(hue, 0.95, 0.55);
        }

        // Subtle friendly servo wave + gentle motor idle
        State.Servo1Angle = 90.0 + Math.Sin(t * 1.8 * _parsedSpeed) * 28.0;
        State.MotorASpeed = 0;
        State.RelayOn = false;

        if (_tick - _lastLogTick >= 40)
        {
            _lastLogTick = _tick;
            Log($"[ROBOT] Emotion={State.OledEmotion} | Rainbow={speed:F1}x | VBAT={State.BatteryVoltage:F2}V");
        }
    }

    private void StepWeatherStation(double t)
    {
        State.OledMode = "weather";
        double altM = 44330.0 * (1.0 - Math.Pow(State.PressureHpa / 1013.25, 0.1903));
        State.OledTitle = _parsedCustomOledTitle ?? "WEATHER IOT";
        State.OledLine1 = $"T:{State.TempCelsius:F1}C  H:{State.HumidityPct:F0}%";
        State.OledLine2 = $"P:{State.PressureHpa:F1}hPa ({altM:F0}m)";
        State.OledLine3 = $"LDR:{State.LdrLightPct:F0}% SOIL:{State.SoilMoisturePct:F0}%";

        // Color ring reflects temperature gradient (Blue -> Emerald -> Amber -> Red)
        double normTemp = Math.Clamp((State.TempCelsius - 15.0) / 25.0, 0.0, 1.0);
        double hue = 210.0 - normTemp * 210.0;
        int litCount = Math.Clamp((int)Math.Round((State.HumidityPct / 100.0) * 8.0), 1, 8);
        for (int i = 0; i < 8; i++)
        {
            double pulse = 0.45 + 0.15 * Math.Sin(t * 3.0 + i * 0.7);
            State.RgbLeds[i] = i < litCount ? HslToHex(hue, 0.92, pulse) : "#0D1526";
        }
        State.Servo1Angle = 15.0 + normTemp * 150.0; // Analog gauge needle on SG90 servo!
        State.MotorASpeed = 0;
        State.RelayOn = State.TempCelsius >= 34.0; // Auto cooling fan relay if > 34C!

        if (_tick - _lastLogTick >= 35)
        {
            _lastLogTick = _tick;
            Log($"[AHT20 0x38] {State.TempCelsius:F1}C, {State.HumidityPct:F0}%RH | [BMP280 0x76] {State.PressureHpa:F1}hPa | [LDR] {State.LdrLightPct:F0}%");
        }
    }

    private void StepMotorServoLab(double t)
    {
        State.OledMode = "motors";
        // Potentiometer controls Servo 1 (0..180°), Joystick X adds fine trim
        double targetAngle = Math.Clamp((State.PotPercent / 100.0) * 180.0 + State.JoystickX * 30.0, 0.0, 180.0);
        State.Servo1Angle = targetAngle;
        State.Servo2Angle = 180.0 - targetAngle;

        // Joystick Y or D-Pad controls DRV8833 Motor A speed
        if (Math.Abs(State.JoystickY) > 0.08)
            State.MotorASpeed = State.JoystickY;
        else if (State.BtnUp)
            State.MotorASpeed = 0.85;
        else if (State.BtnDown)
            State.MotorASpeed = -0.85;

        State.OledTitle = _parsedCustomOledTitle ?? "ACTUATOR LAB";
        State.OledLine1 = $"SERVO1:{State.Servo1Angle:F0}deg (CH0)";
        State.OledLine2 = $"MOT_A:{State.MotorASpeed * 100:+0;-0;0}% (DRV8833)";
        State.OledLine3 = $"RELAY(J20): {(State.RelayOn ? "ON [D11]" : "OFF")}";

        // Visualize motor speed & direction as chasing yellow/cyan comet on WS2812B ring!
        double spd = Math.Abs(State.MotorASpeed);
        int head = ((int)(t * (2.0 + spd * 14.0) * (State.MotorASpeed >= 0 ? 1 : -1)) % 8 + 8) % 8;
        for (int i = 0; i < 8; i++)
        {
            if (spd < 0.05)
                State.RgbLeds[i] = State.RelayOn ? "#F59E0B" : "#1E3A5F";
            else if (i == head)
                State.RgbLeds[i] = State.MotorASpeed > 0 ? "#10B981" : "#F43F5E";
            else if (i == (head + 7) % 8)
                State.RgbLeds[i] = "#F59E0B";
            else
                State.RgbLeds[i] = "#101B33";
        }

        if (_tick - _lastLogTick >= 35)
        {
            _lastLogTick = _tick;
            Log($"[PCA9685 0x40] Servo1={State.Servo1Angle:F0}° | [DRV8833] MotorA={State.MotorASpeed * 100:F0}% | Relay={State.RelayOn}");
        }
    }

    private void StepTouchPiano(double t)
    {
        State.OledMode = "piano";
        int oct = Math.Clamp(State.EncoderSteps / 4, -1, 1);
        State.OledTitle = _parsedCustomOledTitle ?? "TOUCH PIANO";
        State.OledLine1 = $"Octave: {oct:+#;-#;0} (Turn EC11)";
        State.OledLine2 = _lastTouchTone ?? "Tap TP1..TP4 on PCB!";
        State.OledLine3 = "C5   E5   G5   C6";

        string[] padColors = { "#06B6D4", "#10B981", "#F59E0B", "#EC4899" };
        for (int i = 0; i < 4; i++)
        {
            bool active = State.TouchPads[i];
            State.RgbLeds[i * 2] = active ? padColors[i] : "#0E172A";
            State.RgbLeds[i * 2 + 1] = active ? padColors[i] : "#0E172A";
            State.OledBars[i * 2] = active ? 28 : (int)(4 + 3 * Math.Sin(t * 4 + i));
            State.OledBars[i * 2 + 1] = active ? 24 : (int)(4 + 3 * Math.Cos(t * 4 + i));
        }

        // Play welcoming arpeggio once on load
        if (!_playedStartup && _tick == 4)
        {
            _playedStartup = true;
            State.TriggerBuzzer(523, 90);
            Log("[PIANO] Ready! Click Touch Pads TP1 (GPIO4) .. TP4 (GPIO27) on the 3D robot belly.");
        }
        State.MotorASpeed = 0;
        State.RelayOn = false;
    }

    private void StepSafetyAlarm(double t)
    {
        bool gasDanger = State.GasPpm >= _parsedGasThreshold;
        bool distDanger = State.UltrasonicCm <= _parsedDistThreshold;
        bool pirAlert = State.PirMotion;
        bool alarm = gasDanger || distDanger || pirAlert;

        State.OledMode = "alarm";
        State.OledEmotion = alarm ? "alert" : "happy";
        State.OledTitle = alarm ? "!! ALERT !!" : (_parsedCustomOledTitle ?? "SAFETY GUARD");
        State.OledLine1 = $"DIST:{State.UltrasonicCm:F0}cm (J6)";
        State.OledLine2 = $"GAS:{State.GasPpm:F0}ppm (AIN3)";
        State.OledLine3 = alarm
            ? (gasDanger ? "GAS HIGH -> FAN ON!" : (distDanger ? "OBSTACLE CLOSE!" : "PIR MOTION DETECT!"))
            : "Status: ALL CLEAR";

        State.RelayOn = alarm;
        State.MotorASpeed = gasDanger ? 0.9 : 0.0; // Exhaust fan motor spins when gas > threshold!
        State.Servo1Angle = alarm ? 165.0 : 25.0;  // Safety barrier gate opens/closes!

        if (alarm)
        {
            bool flash = ((int)(t * 8.0) % 2) == 0;
            for (int i = 0; i < 8; i++)
                State.RgbLeds[i] = ((i % 2 == 0) == flash) ? "#EF4444" : "#3B0A0A";
            if (_tick % 14 == 0)
                State.TriggerBuzzer(flash ? 1480 : 1120, 120);
        }
        else
        {
            for (int i = 0; i < 8; i++)
                State.RgbLeds[i] = "#059669";
        }

        if (_tick - _lastLogTick >= 35)
        {
            _lastLogTick = _tick;
            Log($"[GUARD] Dist={State.UltrasonicCm:F0}cm | Gas={State.GasPpm:F0}ppm | PIR={State.PirMotion} | Alarm={alarm}");
        }
    }

    private void StepSelfTest(double t)
    {
        State.OledMode = "selftest";
        State.OledTitle = _parsedCustomOledTitle ?? "SELF-TEST 7/7";
        State.OledLine1 = "I2C: 20 38 3C 40 48 49 76";
        State.OledLine2 = $"VBAT:{State.BatteryVoltage:F2}V {(State.LowBatteryHardware ? "[LOW!]" : "[OK]")}";
        State.OledLine3 = $"T:{State.TempCelsius:F1}C LDR:{State.LdrLightPct:F0}%";

        // Sequential green verification sweep around all 8 WS2812B LEDs
        int step = (int)(t * 6.0) % 8;
        for (int i = 0; i < 8; i++)
            State.RgbLeds[i] = i == step ? "#38BDF8" : (State.LowBatteryHardware ? "#EF4444" : "#10B981");

        State.Servo1Angle = 90.0 + Math.Sin(t * 2.5) * 45.0;
        State.MotorASpeed = 0.35;
        State.RelayOn = ((int)t % 4) == 0;

        if (!_playedStartup && _tick == 3)
        {
            _playedStartup = true;
            Log("================================================");
            Log(" EduKit v1.0 - Self-Test (.NET nanoFramework)   ");
            Log(" Design by Gravicode Studios                    ");
            Log("================================================");
            Log("[I2C] Scanning bus 1 (SDA=GPIO21, SCL=GPIO22)...");
            foreach (var addr in new[] { "0x20 PCF8574", "0x38 AHT20", "0x3C SSD1306", "0x40 PCA9685", "0x48 LM75B", "0x49 ADS1115", "0x76 BMP280" })
                Log($"  {addr} -> FOUND");
            State.TriggerBuzzer(1047, 100);
        }
        else if (_tick - _lastLogTick >= 40)
        {
            _lastLogTick = _tick;
            Log($"VBAT={State.BatteryVoltage:F2}V | Temp={State.TempCelsius:F1}C | LDR={State.LdrLightPct:F0}% | POT={State.PotPercent:F0}% | Mic={State.MicDb:F0}dB");
        }
    }

    public void Log(string msg)
    {
        var stamp = DateTime.Now.ToString("HH:mm:ss");
        SerialLog.Add($"[{stamp}] {msg}");
        if (SerialLog.Count > 120)
            SerialLog.RemoveRange(0, SerialLog.Count - 120);
    }

    public void ClearLog()
    {
        SerialLog.Clear();
        OnStateChanged?.Invoke();
    }

    private static string HslToHex(double h, double s, double l)
    {
        double c = (1.0 - Math.Abs(2.0 * l - 1.0)) * s;
        double x = c * (1.0 - Math.Abs(((h / 60.0) % 2.0) - 1.0));
        double m = l - c / 2.0;
        double r = 0, g = 0, b = 0;
        if (h < 60) { r = c; g = x; }
        else if (h < 120) { r = x; g = c; }
        else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; }
        else if (h < 300) { r = x; b = c; }
        else { r = c; b = x; }
        int ri = Math.Clamp((int)Math.Round((r + m) * 255), 0, 255);
        int gi = Math.Clamp((int)Math.Round((g + m) * 255), 0, 255);
        int bi = Math.Clamp((int)Math.Round((b + m) * 255), 0, 255);
        return $"#{ri:X2}{gi:X2}{bi:X2}";
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _timer?.Dispose();
        _cts?.Dispose();
    }
}
