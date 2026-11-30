# LinDoes visual identity

Status: proposed (owner direction 2026-11-30: distinct, easy on the eyes, not hyper, different from Windows yet close enough to feel familiar, based on light purple). Final sign-off by the owner.

## Character

Calm, soft, and clear. Purple is the identity colour, used for accents and selection, never as large saturated areas. Large surfaces stay neutral so long sessions stay comfortable.

## Palette

### Light (default)

| Role | Colour | Hex |
| --- | --- | --- |
| Window background | Lavender mist | #F6F3FB |
| Surface (cards, dialogs) | White | #FFFFFF |
| Panel / taskbar | Soft lilac | #ECE6F6 |
| Border | Pale lilac | #E1D9EE |
| Accent (selection, buttons, focus) | LinDoes purple | #7C5CC4 |
| Accent hover | Deep purple | #6A4BB0 |
| Text | Ink | #1F1A2B |
| Secondary text | Slate | #5E566E |

### Dark

| Role | Colour | Hex |
| --- | --- | --- |
| Window background | Night | #1C1924 |
| Surface | Dusk | #262131 |
| Panel / taskbar | Plum shadow | #221D2C |
| Border | Muted plum | #3A3248 |
| Accent | Lilac | #B49CF0 |
| Text | Mist | #ECE8F4 |
| Secondary text | Haze | #A79FB6 |

Status colours (always paired with an icon and text, never colour alone): success #2E8B57, warning #B7791F, error #C0392B, information = accent.

Accent text on white and white text on the accent both meet WCAG AA contrast. Dark mode follows the system setting; users can pick any KDE accent colour.

## Shape and layout

- Rounded corners (8 px windows, 6 px controls), soft shadows, generous spacing.
- Bottom taskbar with a slightly translucent lilac panel, start menu bottom-left (Windows-familiar placement).
- Distinct from Windows through the colour, rounder shapes, and a floating-style panel with margins.
- Font: Inter for interface, with Noto for wide language coverage including Japanese.
- Icons: a clean, flat line icon set with purple folder accents.

## Implementation

Delivered in M4.3 as a KDE colour scheme, Plasma theme tint, global theme (look-and-feel package), wallpaper set, login and boot splash, all shipped under `/usr` so user changes always win. A "Reset to LinDoes defaults" option restores the look.
