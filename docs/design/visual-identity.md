# LinDoes visual identity

Status: accepted direction (owner, 2026-11-30): distinct, easy on the eyes, not hyper, different from Windows yet familiar, light purple base, light and dark modes. The OS itself is named **LinDoes**.

## Character

Calm, soft, and clear. Purple is the identity colour, used for accents and selection, never as large saturated areas. Large surfaces stay neutral so long sessions stay comfortable.

## Logo and brand marks

- **Logo:** a purple round badge (#7C5CC4, inner ring #B49CF0) with **LinDoes** in pink (#FFC6E5).
- **Text mark:** wherever only text is possible (terminal, console, ASCII art), "LinDoes" is shown in purple.
- The OS reports itself as LinDoes everywhere: os-release `NAME="LinDoes"`, `PRETTY_NAME="LinDoes (Fedora NN base)"`, `LOGO=lindoes-logo`, purple `ANSI_COLOR`, default host name `lindoes`. `ID` stays `fedora` so Fedora tooling keeps working.

| Place | Treatment | Stage |
| --- | --- | --- |
| os-release, KDE Info Center, system-information tools | LinDoes name, logo, purple colour | M4.3 (delivered first) |
| Console login | "LinDoes" in purple | M4.3 (delivered first) |
| Terminal system information (fastfetch) | LinDoes ASCII logo in purple | M4.3 (delivered first) |
| Boot menu (GRUB) | LinDoes theme: dark plum background, purple selection, logo | M4.3 |
| Boot splash (Plymouth) | Logo centred on plum background, subtle purple progress | M4.3 |
| Login screen | LinDoes wallpaper and logo, light or dark | M4.3 |
| Desktop | Wallpaper set, colour schemes, panel tint, icons | M4.3 |
| Installer and first-boot wizard | Same palette and logo | M4.7 |
| Live USB "what works on this PC" report | Same palette and logo | M4.6 |
| Gaming session | Same palette in a console-style layout | M4.5 |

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

Brand pink (logo text only): #FFC6E5.

Status colours (always paired with an icon and text, never colour alone): success #2E8B57, warning #B7791F, error #C0392B, information = accent.

## Shape and layout

- Rounded corners (8 px windows, 6 px controls), soft shadows, generous spacing.
- Bottom taskbar with a slightly translucent lilac panel, start menu bottom-left.
- Distinct from Windows through the colour, rounder shapes, and a floating-style panel with margins.
- Font: Inter for interface, Noto for wide language coverage including Japanese.

## Gaming view

The gaming variant's console-style session and launcher use the same palette, logo, and shapes in a large-tile, controller-friendly layout. Dark mode is its default.

## Customisation

These are defaults, there to make the system feel polished from the first boot. Everything can be recoloured: any KDE colour scheme, accent colour, wallpaper, icon theme, or global theme. User settings always win and survive updates. A **Reset to LinDoes defaults** option restores this look.
