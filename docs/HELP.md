# MHS5200A Studio Help

[Türkçe](YARDIM.md) | **English**

[Connection](#connection) · [Signal Control](#signal-control) · [Sweep and Pulse](#sweep-and-pulse) · [Waveform Editor](#waveform-editor) · [XY Drawing](#xy-drawing) · [Troubleshooting](#troubleshooting)

The graphs are previews calculated from the settings; measure the real output with an oscilloscope.

## Connection

1. Install the CH340 driver and connect the device over USB.
2. Find the COM port with **Scan Ports**, select it and click **Connect**.

- The program starts in Turkish. Select **English** from the language list at the top; your choice is remembered.
- Connecting only reads the current device settings. Nothing is changed.
- Disconnecting or closing the program does not change the output state.
- After changing settings on the front panel, click **Refresh Device** to read them.
- The **Log** button at the bottom right shows the serial communication.

## Signal Control

![Signal Control](images/en/signal-control.png)

- Type a value or scroll the mouse wheel over the box; changes are sent immediately.
- The wheel changes the digit to the right of the cursor. **Ctrl** makes the step 10 times finer, **Shift** 10 times coarser.
- **−20 dB** divides the amplitude by 10.
- While the phase box is selected, CH1 and CH2 are overlaid on the same graph.
- **Output** is shared by both channels. The CH1/CH2 selector is not a separate output switch.
- **Power Out** only works on devices fitted with the optional power amplifier.
- The maximum amplitude is 20 Vpp, or 2 Vpp with −20 dB on. The software frequency limit is 25 MHz; your device model may have a lower limit.

## Sweep and Pulse

![Sweep and Pulse](images/en/sweep-pulse.png)

- **Sweep:** Set the start and end frequency, the time (1–999 s), linear or logarithmic mode and the channel, then start. The dot on the graph is the current frequency read from the device.
- **Pulse:** Enter the width and period in ns and the amplitude in Vpp. The pulse is output on CH1, but the frequency of both channels changes. Stopping does not restore the previous frequencies.
- Sweep and pulse cannot run at the same time.
- Turn the output on from the Signal Control tab.

## Waveform Editor

![Waveform Editor](images/en/waveform-editor.png)

- Draw on the graph with the left mouse button, or combine signals A and B by addition, subtraction, multiplication, division, average, minimum or maximum.
- With **Live** on, the result updates automatically. Nothing is written to the device automatically.
- File formats: `.mhswave`, CSV and TXT with 2048 lines.
- **Write Device** overwrites the selected Arb slot (00–15). It asks for confirmation first, then verifies the data by reading it back.
- To write to a slot that is in use by the output, turn the output off first.

## XY Drawing

![XY Drawing](images/en/xy-drawing.png)

The source can be a preset shape, text (up to 32 characters), an image or a freehand drawing.

1. Connect generator CH1 to oscilloscope CH1, and generator CH2 to oscilloscope CH2.
2. On the oscilloscope, select XY mode, DC coupling and the same V/div on both channels, with Invert off.
3. Start with 100 Hz and 4 Vpp, then click **Write Pair / Prepare XY**.

> **Caution:** This overwrites the two selected Arb slots and turns the output on automatically after verification.

The beam cannot be turned off, so thin connecting lines are visible between separate letters and strokes. Simple drawings, logos and short text give the best results.

![XY text](images/en/xy-text.png)

## Troubleshooting

| Problem | Solution |
|---|---|
| The COM port is not listed | Check the CH340 driver and the USB cable, then click **Scan Ports**. |
| Selecting an Arb waveform is slow | This is normal; the device does not respond for about 2 seconds while loading the waveform. |
| The Arb graph fills slowly | Reading all 2048 samples takes about 8 seconds. |
| "Empty Slot" is shown | No waveform is stored in the selected slot. |
| The signal looks inverted | Check the **Invert** switch of the channel and the Invert setting of the oscilloscope. |

Protocol details and test records (in Turkish): [GELISTIRME.md](GELISTIRME.md)
