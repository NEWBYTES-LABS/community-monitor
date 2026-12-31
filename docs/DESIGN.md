# Design System

Flat, minimal, utilitarian. Source of truth is `src/frontend/src/styles/` (`tokens.css`, `base.css`, `layout.css`, `components.css`, `map.css`, `admin.css`), imported via `src/frontend/src/index.css`.

## Principles
- No gradients, glass or blur, glow shadows, or hover lifts.
- One accent color, used flat: primary buttons, links, focus ring, active tab or nav underline.
- Structure comes from 1px borders and spacing, not shadows or cards.
- Status never relies on color alone (always a text label or icon).

## Tokens
| Token | Light | Dark |
|---|---|---|
| `--color-bg` | `#f7f7f5` | `#161615` |
| `--color-surface` | `#ffffff` | `#1e1e1c` |
| `--color-surface-2` | `#efefec` | `#292927` |
| `--color-border` | `#dcdcd8` | `#3a3a36` |
| `--color-fg` | `#1c1c1a` | `#ecece8` |
| `--color-secondary` | `#5f6368` | `#b0b0aa` |
| `--color-primary` | `#8c52ff` (override with `VITE_THEME_PRIMARY_COLOR`) | same |
| `--color-primary-text` | `var(--color-primary)` | `color-mix(in srgb, var(--color-primary) 45%, #ffffff)` |
| `--color-danger` | `#b42318` | `#f97066` |

Radii: 4px (badges, chips), 6px (controls, panels), 8px (modals). Shadows: `--shadow-1` for floating map controls, `--shadow-2` for popups, menus and modals.

## Type
Ubuntu 400/500/700, self-hosted (`@fontsource/ubuntu`). Tabular numerals for counts.

## Map data colors
Category and urgency colors are muted data encodings (`map/categoryMeta.ts`, zone and cluster layers). Always paired with an icon or label.

## Components
- **Navigation:** text links, active state is a 2px primary underline. On mobile the menu opens as a panel under the header.
- **Tabs:** flat underline bar.
- **Lists:** one bordered container with dividers, hover tint.
- **Modals:** opaque, 8px radius, scrim `rgb(0 0 0 / 0.4)`, no blur.
- **Motion:** 120–150ms color or opacity only. Respects `prefers-reduced-motion`.
