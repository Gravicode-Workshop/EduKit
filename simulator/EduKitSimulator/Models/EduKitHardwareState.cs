namespace EduKitSimulator.Models;

public sealed class EduKitHardwareState
{
    // --- Power Subsystem ---
    public bool PowerSwitchOn { get; set; } = true;
    public bool UsbConnected { get; set; } = true;
    public double BatteryVoltage { get; set; } = 3.92; // 3.00 .. 4.20V (Low-Bat triggers < 3.42V!)
    public bool Charging => UsbConnected && BatteryVoltage < 4.16;
    public bool ChargeFull => UsbConnected && BatteryVoltage >= 4.16;
    public bool LowBatteryHardware => BatteryVoltage < 3.42; // Matches TL431 + 10k/27k exact hardware threshold!
    public bool SystemPowered => PowerSwitchOn && (UsbConnected || BatteryVoltage >= 3.10);

    // --- 8x WS2812B RGB Ring (#RRGGBB hex strings) ---
    public string[] RgbLeds { get; } = Enumerable.Repeat("#00E5FF", 8).ToArray();

    // --- Status LEDs ---
    public bool LedPwr => SystemPowered;
    public bool LedChrg => Charging;
    public bool LedFull => ChargeFull;
    public bool LedLowBat => SystemPowered && LowBatteryHardware;
    public bool LedRelay => SystemPowered && RelayOn;

    // --- OLED 128x64 Virtual Frame Descriptor ---
    public string OledMode { get; set; } = "face"; // "off" | "face" | "weather" | "motors" | "piano" | "alarm" | "selftest" | "custom"
    public string OledEmotion { get; set; } = "happy"; // "happy" | "wink" | "excited" | "alert" | "sleepy"
    public string OledTitle { get; set; } = "EduKit v1.0";
    public string OledLine1 { get; set; } = "Gravicode Studios";
    public string OledLine2 { get; set; } = ".NET nanoFramework";
    public string OledLine3 { get; set; } = "Ready! Click Run ->";
    public int[] OledBars { get; set; } = new int[8];

    // --- Interactive Inputs ---
    public bool BtnUp { get; set; }
    public bool BtnDown { get; set; }
    public bool BtnLeft { get; set; }
    public bool BtnRight { get; set; }
    public bool BtnBoot { get; set; }
    public bool BtnReset { get; set; }
    public bool[] TouchPads { get; } = new bool[4]; // TP1..TP4
    public double JoystickX { get; set; } = 0.0;    // -1.0 .. +1.0
    public double JoystickY { get; set; } = 0.0;    // -1.0 .. +1.0
    public bool JoystickBtn { get; set; }
    public int EncoderSteps { get; set; } = 0;      // unbounded integer detent count
    public double PotPercent { get; set; } = 42.0;  // 0 .. 100 %

    // --- Virtual Environment Sensors ---
    public double TempCelsius { get; set; } = 26.4;
    public double HumidityPct { get; set; } = 58.0;
    public double PressureHpa { get; set; } = 1012.4;
    public double LdrLightPct { get; set; } = 72.0;
    public double MicDb { get; set; } = 44.0;
    public double UltrasonicCm { get; set; } = 48.0;
    public double GasPpm { get; set; } = 145.0;
    public double SoilMoisturePct { get; set; } = 64.0;
    public double RainPct { get; set; } = 5.0;
    public bool PirMotion { get; set; } = false;

    // --- Actuators ---
    public double Servo1Angle { get; set; } = 90.0; // 0 .. 180 deg
    public double Servo2Angle { get; set; } = 90.0; // 0 .. 180 deg
    public double MotorASpeed { get; set; } = 0.0;  // -1.0 .. +1.0
    public double MotorBSpeed { get; set; } = 0.0;  // -1.0 .. +1.0
    public bool RelayOn { get; set; } = false;

    // --- Audio Buzzer Event (monotonic counter + freq/duration for Web Audio API) ---
    public long BuzzerSeq { get; set; }
    public int BuzzerFreqHz { get; set; }
    public int BuzzerDurationMs { get; set; }
    public bool AudioMuted { get; set; } = false;

    public void TriggerBuzzer(int freqHz, int durationMs)
    {
        if (!SystemPowered || AudioMuted) return;
        BuzzerFreqHz = Math.Clamp(freqHz, 80, 5000);
        BuzzerDurationMs = Math.Clamp(durationMs, 30, 1500);
        BuzzerSeq++;
    }

    public object ToJsSnapshot() => new
    {
        powered = SystemPowered,
        powerSwitchOn = PowerSwitchOn,
        rgb = RgbLeds,
        leds = new
        {
            pwr = LedPwr,
            chrg = LedChrg,
            full = LedFull,
            lowBat = LedLowBat,
            rly = LedRelay
        },
        oled = new
        {
            mode = SystemPowered ? OledMode : "off",
            emotion = OledEmotion,
            title = OledTitle,
            line1 = OledLine1,
            line2 = OledLine2,
            line3 = OledLine3,
            bars = OledBars
        },
        inputs = new
        {
            up = BtnUp,
            down = BtnDown,
            left = BtnLeft,
            right = BtnRight,
            boot = BtnBoot,
            reset = BtnReset,
            touch = TouchPads,
            joyX = JoystickX,
            joyY = JoystickY,
            encSteps = EncoderSteps,
            potPct = PotPercent
        },
        actuators = new
        {
            servo1 = Servo1Angle,
            servo2 = Servo2Angle,
            motorA = MotorASpeed,
            motorB = MotorBSpeed,
            relay = RelayOn
        },
        buzzer = new
        {
            seq = BuzzerSeq,
            freq = BuzzerFreqHz,
            ms = BuzzerDurationMs,
            muted = AudioMuted
        }
    };
}

public sealed record EduKitSampleProject(
    string Id,
    string Number,
    string Title,
    string Subtitle,
    string Category,
    string Code
);
