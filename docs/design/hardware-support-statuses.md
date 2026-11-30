# Hardware and peripheral support statuses

Status: accepted (owner, 2026-11-30).

## Principle

We never promise that every device works. We aim to be as broad and generic as possible, perform well where we can, and tell users the truth per feature.

## What users see

Every device shows one overall result and a per-feature breakdown:

| Overall result | Meaning |
| --- | --- |
| **Works** | All features we know about work |
| **Partially works** | Basic use works; the features listed as not working do not |
| **Doesn't work** | The device is not usable |
| **Not tested yet** | No evidence either way. Never shown as working or broken |

The feature breakdown lists each capability (for example: buttons, rumble, gyro, RGB, battery level, onboard profiles, firmware updates, force feedback, extra keys, DPI switching, surround audio) with **Works**, **Doesn't work**, or **Not tested yet**, plus the Linux tool or driver that provides it when relevant.

This maps directly onto the existing capability-level catalog used by M1 (`full`, `partial`, `alternative_available`, `experimental`, `unknown`, `unsupported`), so the Windows assistant, the live USB report, and the Hardware Center all show the same answer.

## Evidence

- *Tested by LinDoes* (owner or CI on real hardware), *Reported by users* (opt-in, later), or *Upstream documentation*. Each record keeps its source and date.
- A device without evidence stays **Not tested yet**.

## Priorities

Graphics are the most predictable and come first. Peripherals follow in this order:

1. **Gamepads:** Xbox (wired, wireless, Bluetooth), PlayStation (DualShock 4, DualSense), Nintendo Switch Pro and Joy-Con, 8BitDo, and generic XInput/DirectInput controllers. Smaller brands usually use generic HID drivers, so generic support covers most of them.
2. **Mice and keyboards:** Logitech (including Unifying and Bolt receivers), Razer, Corsair, SteelSeries, HyperX/HP, ASUS ROG.
3. **Headsets and audio:** wireless dongles, surround, battery reporting, sidetone.
4. **Racing wheels and flight controls:** Logitech, Thrustmaster, Fanatec.
5. **RGB and vendor extras:** through OpenRGB, OpenRazer, libratbag/Piper, ckb-next, and similar projects, where they exist.

## Testing

The owner checklist gets a peripheral section: connect, check basic input, then each listed feature, and record Works / Partially works / Doesn't work plus which features failed. Those results become catalog records.
