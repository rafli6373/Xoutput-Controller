# XOutput Design Direction (`DESIGN.md`)

## Identity & Concept

**Style Name:** Tactile Telemetry Manual (fusion of *Carbon Telemetry Pit* and *Tactile Console Manual*)

XOutput is a hardware input utility that converts DirectInput, RawInput, and browser gamepad inputs into virtual Xbox 360 and DualShock 4 controllers. The interface treats the user's gamepad like a calibrated instrument: live 2D analog stick radars (`LX/LY`, `RX/RY`), 16-bit tabular telemetry readouts, solid schematic borders, and clear console manual labels.

**Dial:** `ENERGY 2 / RHYTHM 3 / MOTION 1`

- **ENERGY 2 (Balanced):** Grounded hardware-instrument presence with strong contrast and clear active highlights, without promotional noise.
- **RHYTHM 3 (Varied / Asymmetric):** Deliberate structural contrast across screens and regions: full-width command strip, asymmetric 2-column telemetry radar + mapping matrix, and dense tactile button/trigger bays.
- **MOTION 1 (Calm / Functional):** Tactile hover, active, and focus feedback plus live input value bars only. No decorative loops or ambient pulses; honors `prefers-reduced-motion: reduce`.

## Palette (WCAG AA Verified)

Active core palette: **2 neutral surfaces + 1 deliberate accent** (`Racing Amber`), plus semantic status tones (`Success` and `Danger`) used strictly for real hardware/emulation state.

### Dark Mode (Default: Carbon Telemetry Surface)
- `--bg`: `#101214` (Carbon base canvas; text `#F3F5F8` = 17.19:1)
- `--surface`: `#181C20` (Primary instrument panel; text `#F3F5F8` = 15.69:1)
- `--surface-2`: `#21272D` (Inset telemetry bay / secondary control)
- `--border`: `#677280` (Tactile `1.5px` interactive border; 3.50:1 non-text contrast on `#181C20`)
- `--border-control`: `#6F7B8A` (Control outline on `#21272D`; 3.50:1)
- `--border-subtle`: `#2E353E` (Structural section divider only, non-interactive)
- `--text`: `#F3F5F8` (Primary foreground)
- `--muted`: `#A5AEBA` (Secondary label/metadata; 7.64:1 on `#181C20`)
- `--accent`: `#F0AD2E` (Racing Amber; 8.75:1 on `#181C20`)
- `--accent-fg`: `#101214` (Foreground on accent buttons; 9.58:1)
- `--danger`: `#F87171` (Destructive / error; 6.19:1 on `#181C20`)
- `--success`: `#4ADE80` (Active driver / connected status; 9.83:1 on `#181C20`)

### Light Mode (Warm Console Manual Surface)
- `--bg`: `#EFECE4` (Warm matte ivory manual sheet; text `#1C1E21` = 14.15:1)
- `--surface`: `#FAF8F3` (Elevated schematic card; text `#1C1E21` = 15.74:1)
- `--surface-2`: `#E5E0D4` (Inset bay / secondary control)
- `--border`: `#2B2E33` (Tactile `1.5px` schematic ink border; 12.84:1 on `#FAF8F3`)
- `--border-control`: `#2B2E33` (Crisp control outline)
- `--border-subtle`: `#CFC9BA` (Structural divider)
- `--text`: `#1C1E21` (Ink primary foreground)
- `--muted`: `#50565F` (Secondary label/metadata; 6.97:1 on `#FAF8F3`)
- `--accent`: `#8F5900` (Deep Amber; 5.50:1 on `#FAF8F3`)
- `--accent-fg`: `#FAF8F3` (Foreground on accent buttons; 5.50:1)
- `--danger`: `#B91C1C` (Destructive / error; 6.10:1 on `#FAF8F3`)
- `--success`: `#166534` (Active driver / connected status; 6.72:1 on `#FAF8F3`)

## Typography & Identity Motif

- **Headings & Schematic Labels:** `"Bahnschrift", "DIN Alternate", "Barlow Semi Condensed", "Segoe UI", system-ui, sans-serif` (condensed technical precision for compact controller/channel labels without loading heavy third-party webfonts).
- **Body & Controls:** `"Segoe UI Variable", "Segoe UI", system-ui, -apple-system, sans-serif` (matches Windows desktop WPF seamlessly so WebApp and Desktop App feel like one tool).
- **Live Telemetry Numbers:** `font-variant-numeric: tabular-nums` so `0.50` / `-32768` axis readouts never jitter horizontally as sticks move.
- **Identity Motif:** Numbered manual section index (`01 / CONTROLLERS`, `02 / INPUT HARDWARE`, `03 / WEB GAMEPAD`, `04 / NOTIFICATIONS`) paired with crisp `1.5px` schematic borders (`4px` radius for panels, `4px` for controls, `999px` only for analog stick indicator dots).

## Decision Log (R-31)

- **Color:** Carbon dark default suits long gaming sessions without glare, while warm ivory light mode delivers readable manual-style contrast in daylight; one Racing Amber accent marks active emulation and live stick coordinates.
- **Layout:** Asymmetric 2-column controller workspace puts the 2D RX/RY & LX/LY radar next to the interactive mapping matrix so users can test drift and flip `Invert RY` while watching values update immediately.
- **Borders & Radii:** `1.5px` schematic borders with `4px` radius give hardware precision and clear WCAG 1.4.11 control edges without floating shadows or glass blur.
- **Navigation Shell:** Persistent left rail on desktop collapses cleanly to an accessible modal drawer with Escape/backdrop dismiss on mobile, marking the active route with both amber bar shape and bold text (never color alone).
- **Theme Toggle:** Persisted in `localStorage`, synced with `color-scheme` and `data-theme`, keeping both dark and light modes verified end-to-end.
