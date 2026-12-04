# LinDoes look: restrained cyberpunk

Status: approved by the owner (2026-12-04). Extends `docs/design/visual-identity.md`.

## Direction

Same layout and the same lavender/plum palette, with neon used only on details. Comfortable for long sessions: no flicker, no scanlines, no large glowing surfaces.

## Elements

- **Focus/active glow:** thin pink-to-cyan glow on the focused or selected item only.
- **Taskbar:** neon edge line along the top border.
- **Shapes:** slightly angled (chamfered) corners on windows, panels, and buttons.
- **Typography:** unchanged (Inter / Noto); window titles may use letter-spacing.

## Modes

| Mode | Accent | Neon | Glow |
| --- | --- | --- | --- |
| Light (default) | `#7C5CC4` | `#C2408A`, focus only | None |
| Dark | `#B49CF0` | `#FF5FA2` | Soft |
| Gaming | `#4FE3E0` (cyan second accent) | `#4FE3E0` | Stronger, still static |

## Implementation (M4.3 look, part 2)

KDE window decoration, Plasma style, and colour schemes, packaged as the LinDoes global theme with Light, Dark, and Gaming variants. Users can still recolour everything; "Reset to LinDoes defaults" restores this look.
