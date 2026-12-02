// ============================================================================
// EduKit v1.0 - Complete Hardware Bring-Up & Classroom Demo (.NET nanoFramework)
// Board: EduKit v1.0 — Design by Gravicode Studios
// MCU:   ESP32-WROOM-32E (100% WiFi-safe ADC1 + I2C Expander Architecture)
// ============================================================================
// Required NuGet Packages (nanoFramework):
//   - nanoFramework.CoreLibrary
//   - nanoFramework.Hardware.Esp32
//   - System.Device.Gpio
//   - System.Device.I2c
//   - System.Device.Adc
//   - System.Device.Pwm
//   - Iot.Device.Ssd13xx
//   - Iot.Device.Ws28xx.Esp32
//   - Iot.Device.Pcx857x
//   - Iot.Device.Pwm.Pca9685
//   - Iot.Device.Ads1115
//   - Iot.Device.Bmxx80
//   - Iot.Device.Ahtxx
// ============================================================================

using System;
using System.Diagnostics;
using System.Threading;
using System.Device.Adc;
using System.Device.Gpio;
using System.Device.I2c;
using System.Device.Pwm;
using nanoFramework.Hardware.Esp32;
using nanoFramework.Hardware.Esp32.Rmt;

namespace EduKitSelfTest
{
    public static class EduKitPins
    {
        // --- I2C Bus 1 (Shared 3.3V bus; 5V LCD via BSS138 level shifter) ---
        public const int I2cSda = 21;
        public const int I2cScl = 22;

        // --- I2C 7-Bit Device Addresses (Zero Collisions) ---
        public const byte AddrPcf8574 = 0x20; // D-Pad, ENC_SW, JOY_SW, PIR, RFID_RST
        public const byte AddrLcd16x2 = 0x27; // External 16x2 I2C LCD (5V bus)
        public const byte AddrAht20   = 0x38; // Onboard Humidity & Temperature
        public const byte AddrOled    = 0x3C; // Onboard 0.96" SSD1306 Robot Face
        public const byte AddrPca9685 = 0x40; // 16-ch PWM (Servos, DRV8833, Relay)
        public const byte AddrLm75b   = 0x48; // Onboard High-Accuracy Temp Sensor
        public const byte AddrAds1115 = 0x49; // 16-bit ADC (ADDR tied to +3V3)
        public const byte AddrMpu6050 = 0x68; // External IMU header (J11)
        public const byte AddrBmp280  = 0x76; // Onboard Barometric Pressure (SDO->GND)

        // --- SPI Bus 2 (RC522 RFID J12 & SPI Breakout J23) ---
        public const int SpiSck  = 18;
        public const int SpiMiso = 19;
        public const int SpiMosi = 23;
        public const int SpiCs   = 5;

        // --- UART2 Grove Connector (J22) ---
        public const int Uart2Rx = 16;
        public const int Uart2Tx = 17;

        // --- WiFi-Safe ADC1 Channels (Zero ADC2 Usage!) ---
        public const int AdcLdrPin  = 36; // ADC1_CH0 (VP)
        public const int AdcPotPin  = 39; // ADC1_CH3 (VN)
        public const int AdcVbatPin = 34; // ADC1_CH6 (100k/100k -> Vbat = Vadc * 2.0)
        public const int AdcMicPin  = 35; // ADC1_CH7 (LMV321 11x preamp, 1.65V DC bias)
        public const int AdcJoyYPin = 33; // ADC1_CH5 (Joystick Y-axis)

        // --- Digital IO, RGB Ring, Buzzer, Ultrasonic & Encoder ---
        public const int EncoderA    = 32;
        public const int EncoderB    = 25;
        public const int Ws2812Data  = 26; // 8x onboard WS2812B + J5 strip chain
        public const int BuzzerPwm   = 12; // Pulled LOW via 10k R36 (boot-safe)
        public const int HcSr04Trig  = 15;
        public const int HcSr04Echo  = 2;  // 5V->3.3V divider R41/R42 (boot-safe LOW)

        // --- Capacitive Touch Pads (1k ESD series protection) ---
        public const int Touch1 = 4;  // T0
        public const int Touch2 = 13; // T4
        public const int Touch3 = 14; // T6
        public const int Touch4 = 27; // T7

        // --- PCA9685 Channel Map (0x40) ---
        public const int PcaServo1    = 0;
        public const int PcaServo2    = 1;
        public const int PcaMotorA1   = 2;
        public const int PcaMotorA2   = 3;
        public const int PcaMotorB1   = 4;
        public const int PcaMotorB2   = 5;
        public const int PcaRelay     = 6;
        public const int PcaPwmExt1   = 7;
        public const int PcaPwmExt2   = 8;
        public const int PcaDrvSleep  = 9; // Set HIGH (4095) to wake DRV8833
    }

    public class Program
    {
        public static void Main()
        {
            Debug.WriteLine("================================================");
            Debug.WriteLine(" EduKit v1.0 - Self-Test (.NET nanoFramework)   ");
            Debug.WriteLine(" Design by Gravicode Studios                    ");
            Debug.WriteLine("================================================");

            // 1. Configure ESP32 Pin Muxing for I2C1, SPI2, and UART2
            Configuration.SetPinFunction(EduKitPins.I2cSda, DeviceFunction.I2C1_DATA);
            Configuration.SetPinFunction(EduKitPins.I2cScl, DeviceFunction.I2C1_CLOCK);
            Configuration.SetPinFunction(EduKitPins.SpiSck, DeviceFunction.SPI2_CLOCK);
            Configuration.SetPinFunction(EduKitPins.SpiMiso, DeviceFunction.SPI2_MISO);
            Configuration.SetPinFunction(EduKitPins.SpiMosi, DeviceFunction.SPI2_MOSI);
            Configuration.SetPinFunction(EduKitPins.Uart2Tx, DeviceFunction.COM3_TX);
            Configuration.SetPinFunction(EduKitPins.Uart2Rx, DeviceFunction.COM3_RX);

            // 2. Scan I2C Bus & Verify Onboard Devices
            ScanI2cBus();

            // 3. Play Startup Chime on Passive Buzzer (GPIO12)
            PlayStartupChime();

            // 4. Configure Onboard ADC1 Inputs (WiFi-safe!)
            using var adc = new AdcController();
            using var chLdr  = adc.OpenChannel(0); // GPIO36
            using var chPot  = adc.OpenChannel(3); // GPIO39
            using var chVbat = adc.OpenChannel(6); // GPIO34
            using var chMic  = adc.OpenChannel(7); // GPIO35
            using var chJoyY = adc.OpenChannel(5); // GPIO33

            // 5. Open LM75B Temperature Sensor (0x48) & PCF8574 Input Expander (0x20)
            using var lm75 = I2cDevice.Create(new I2cConnectionSettings(1, EduKitPins.AddrLm75b, I2cBusSpeed.FastMode));
            using var pcf  = I2cDevice.Create(new I2cConnectionSettings(1, EduKitPins.AddrPcf8574, I2cBusSpeed.FastMode));

            Debug.WriteLine("[OK] Entering live telemetry loop (every 1000 ms)...");
            while (true)
            {
                double vbat = (chVbat.ReadRatio() * 3.3) * 2.0; // 100k / 100k divider
                double ldrPct = chLdr.ReadRatio() * 100.0;
                double potPct = chPot.ReadRatio() * 100.0;
                double joyY   = chJoyY.ReadRatio() * 100.0;
                double micMv  = chMic.ReadRatio() * 3300.0;

                double tempC = ReadLm75bCelsius(lm75);
                byte buttons = ReadPcf8574Byte(pcf);

                bool btnUp    = (buttons & (1 << 0)) == 0;
                bool btnDown  = (buttons & (1 << 1)) == 0;
                bool btnLeft  = (buttons & (1 << 2)) == 0;
                bool btnRight = (buttons & (1 << 3)) == 0;
                bool encSw    = (buttons & (1 << 4)) == 0;
                bool joySw    = (buttons & (1 << 5)) == 0;
                bool pirHigh  = (buttons & (1 << 6)) != 0;

                Debug.WriteLine(
                    $"VBAT={vbat:F2}V | Temp(LM75B)={tempC:F1}C | LDR={ldrPct:F0}% | POT={potPct:F0}% | " +
                    $"JoyY={joyY:F0}% | Mic={micMv:F0}mV | PIR={pirHigh} | " +
                    $"BTN[U:{btnUp} D:{btnDown} L:{btnLeft} R:{btnRight} E:{encSw} J:{joySw}]"
                );

                Thread.Sleep(1000);
            }
        }

        private static void ScanI2cBus()
        {
            Debug.WriteLine("[I2C] Scanning bus 1 (SDA=GPIO21, SCL=GPIO22)...");
            byte[] expected = {
                EduKitPins.AddrPcf8574, EduKitPins.AddrAht20, EduKitPins.AddrOled,
                EduKitPins.AddrPca9685, EduKitPins.AddrLm75b, EduKitPins.AddrAds1115,
                EduKitPins.AddrBmp280
            };

            SpanByte dummy = new byte[1];
            foreach (byte addr in expected)
            {
                using var dev = I2cDevice.Create(new I2cConnectionSettings(1, addr, I2cBusSpeed.StandardMode));
                var res = dev.Read(dummy);
                string status = res.Status == I2cTransferStatus.FullTransfer ? "FOUND" : "MISSING";
                Debug.WriteLine($"  0x{addr:X2} -> {status}");
            }
        }

        private static void PlayStartupChime()
        {
            Configuration.SetPinFunction(EduKitPins.BuzzerPwm, DeviceFunction.PWM1);
            int[] notesHz = { 523, 659, 784, 1047 }; // C5 - E5 - G5 - C6
            foreach (int freq in notesHz)
            {
                using var pwm = PwmChannel.CreateFromPin(EduKitPins.BuzzerPwm, freq, 0.5);
                pwm.Start();
                Thread.Sleep(90);
                pwm.Stop();
                Thread.Sleep(25);
            }
        }

        private static double ReadLm75bCelsius(I2cDevice dev)
        {
            SpanByte reg = new byte[] { 0x00 };
            SpanByte buf = new byte[2];
            var res = dev.WriteRead(reg, buf);
            if (res.Status != I2cTransferStatus.FullTransfer) return double.NaN;
            short raw = (short)((buf[0] << 8) | buf[1]);
            return (raw >> 5) * 0.125;
        }

        private static byte ReadPcf8574Byte(I2cDevice dev)
        {
            SpanByte buf = new byte[1];
            var res = dev.Read(buf);
            return res.Status == I2cTransferStatus.FullTransfer ? buf[0] : (byte)0xFF;
        }
    }
}
