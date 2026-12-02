# EduKit v1.0 - KiCad AI Design Prompt

You are a world-class Electronic Hardware Engineer, KiCad PCB Designer, Embedded Systems Architect, ESP32 Expert, and Manufacturing DFM Specialist.

Your task is to design a COMPLETE educational IoT development board named:

**Board Name:** EduKit v1.0  
**Signature:** Design by Gravicode Studios

The final output must include:

1. System architecture
2. Component selection
3. Schematic design
4. KiCad project structure
5. PCB layout recommendation
6. Silkscreen artwork
7. PCB mechanical dimensions
8. 3D model planning
9. Manufacturing outputs
10. BOM
11. Assembly instructions
12. DFM review
13. ERC and DRC checklist
14. Ready-to-manufacture Gerber package specification

The board is intended for:
- Elementary school students
- Junior high school students
- High school students
- University students
- Makers
- STEM workshops
- Robotics clubs
- NanoFramework learning

---

## MAIN REQUIREMENTS

### Microcontroller

- ESP32-WROOM-32
- Fully compatible with .NET nanoFramework
- USB programming support
- Auto reset and auto boot circuitry
- Stable power delivery
- Educational and beginner friendly

---

## CONNECTIVITY

Include:

- WiFi (ESP32 internal)
- Bluetooth Classic
- BLE
- UART
- SPI
- I2C
- ADC inputs
- PWM outputs
- GPIO breakout headers

---

## POWER SECTION

Input options:

- USB-C
- 18650 battery holder support
- JST battery connector
- 5V external input
- Onboard power switch

Power features:

- Reverse polarity protection
- Over-current protection
- Battery charging circuit
- Charging indication LED
- Low battery indication

Recommended low-cost components:

- TP4056
- DW01A
- FS8205A
- AMS1117 or better low-dropout regulator
- USB-C 5V implementation

---

## DISPLAY SECTION

Include:

1. OLED SSD1306 0.96"
2. 16x2 LCD I2C Header
3. WS2812 RGB LEDs

At least:

- 8 addressable RGB LEDs
- Positioned decoratively around board perimeter
- Suitable for animations and learning projects

---

## SENSORS

Include onboard:

1. DHT22 or AHT20
2. LDR light sensor
3. BMP280 pressure sensor
4. Passive buzzer
5. MEMS microphone
6. Temperature sensor

Expose headers for:

- HC-SR04
- PIR
- Soil Moisture
- Rain sensor
- MQ Gas sensors
- MPU6050
- RFID RC522

Use Grove-compatible or JST-SH connectors where possible.

---

## ACTUATORS

Include support for:

- Servo motors
- DC motors
- Relay modules
- Stepper motor drivers
- WS2812 strips

Provide:

- PWM headers
- Power terminals
- Protection circuitry

---

## INPUT CONTROLS

Include:

- Reset button
- Boot button
- User push button x4
- Joystick module
- Capacitive touch pads x4
- Rotary encoder
- Potentiometer

---

## EDUCATIONAL FEATURES

The board must be visually educational.

Add PCB labels:

- GPIO numbers
- Analog pins
- PWM pins
- Power rails
- Communication buses

Use color-coded silkscreen strategy:

- Blue = Communication
- Red = Power
- Green = Sensors
- Yellow = Actuators

Create beginner-friendly labels.

---

## PCB DESIGN REQUIREMENTS

Board shape:

- Fun and attractive for children
- Inspired by robot mascot
- Rounded corners
- No sharp edges

Dimensions:

- Approximately 120mm x 100mm

PCB:

- 2-layer PCB
- JLCPCB compatible
- PCBWay compatible

Use:

- Large component spacing
- Easy solder access
- Good debugging access

Mounting holes:

- M3 x4

---

## 3D APPEARANCE

Create a premium educational appearance.

Requirements:

- Attractive RGB ring effect
- Friendly robot face style
- Visible OLED as robot face
- Buttons integrated into aesthetic design
- Suitable for classroom demonstrations

Silkscreen text:

- EduKit v1.0
- Design by Gravicode Studios

Integrate decorative graphics:

- Robot mascot
- Learning icons
- WiFi icon
- Bluetooth icon
- Cloud icon

---

## LOW COST TARGET

Target BOM Cost:

- Under USD $20 in medium volume
- Components should be:
  - Easy to source
  - Widely available
  - LCSC preferred
  - JLCPCB assembly friendly

---

## KICAD REQUIREMENTS

Generate:

1. Full KiCad schematic hierarchy

Example:

- Power.kicad_sch
- ESP32.kicad_sch
- Sensors.kicad_sch
- Display.kicad_sch
- Actuator.kicad_sch
- Connectors.kicad_sch

2. Footprint recommendations
3. Design rules

Track widths:

- Signal traces
- Power traces
- Battery traces

Ground plane strategy

EMI considerations

Decoupling capacitor placement

Crystal placement guidance

USB routing guidance

---

## MANUFACTURING OUTPUTS

Generate:

- BOM
- CPL
- Gerber layers
- Drill files
- Assembly drawings
- 3D STEP export requirements
- Printable documentation

---

## VERIFICATION

Perform a complete engineering review:

- ERC review
- DRC review
- DFM review
- Assembly review
- Educational usability review
- Child-friendly design review
- NanoFramework compatibility review

Identify and resolve all potential issues before finalizing the design.

Final deliverable must be production-ready for:

- KiCad 9
- JLCPCB Manufacturing
- PCBWay Manufacturing
- .NET nanoFramework projects
- Classroom STEM education
- Robotics workshops
- IoT demonstrations

Provide all outputs in a detailed engineering design document format suitable for direct implementation.
