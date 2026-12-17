# CostOfStaying — Visual Design System

**Status:** editable design foundation exists in Figma; product UI palette remains a controlled proposal pending runtime and gameplay review. No runtime UI or native icon has been replaced.

## Brand architecture
- QARAR is the studio/endorsement layer only.
- CostOfStaying remains an independent product identity.
- Never combine the two game marks or substitute the QARAR Q mark for a product mark.
- Product symbol: balance scale / coins.
- Positioning: narrative survival game about decision cost, balance and tension.

## Source colors and product tokens
| Token | Value | Status / role |
|---|---|---|
| QARAR charcoal | `#1A1A1A` | Source profile |
| QARAR amber A | `#E39A1B` | Source; primary working accent by listing order |
| QARAR amber B | `#D99A1F` | Source; alternate retained, role not explicit |
| QARAR white / black | `#FFFFFF` / `#000000` | Source profile |
| Product canvas | `#171717` | Sampled from supplied dark logo artwork |
| Product secondary surface | `#251A29` | Sampled from supplied light app icon |
| Product secondary text | `#B9A58A` | UI proposal; verify in runtime |
| Product paper | `#F1EBDD` | UI proposal; verify in runtime |
| Critical surface | `#8A4650` | Semantic UI proposal; white text measured at 6.83:1 |

The source profile lists two amber values without assigning semantic roles. Use `#E39A1B` as the primary working accent and retain `#D99A1F` as the alternate. The near-black and plum values are sampled from the actual CostOfStaying logo/icon PNGs; they are not additional colors specified in the PDF.

## Machine-readable token exports
- `TOKENS.json`: structured studio and product tokens in DTCG 2025.10 format with source/proposal provenance (schema: https://www.designtokens.org/schemas/2025.10/format.json).
- `TOKENS.css`: CSS custom properties for prototypes and web-facing handoff only; these are not wired into the game runtime.
- Validate the DTCG export with `python tools/brand/verify_brand_tokens.py`.

## Typography
- Initial pairing: Noto Sans (Latin) and Noto Sans Arabic (Arabic).
- The source profile does not specify a font. These families are selected for the first UI pass based on upstream SIL OFL 1.1 licensing; retain notices if bundled.
- Verify target-runtime shaping, mixed-script bidirectional order, fallback glyphs, truncation, line-height, numerals and text scaling.

## Layout and components
- Spacing: 4, 8, 16, 24, 32, 48, 64.
- Radius: 4, 8, 16, 24; use pill/full only where semantically appropriate.
- Define buttons, inputs, cards, dialogs, toasts, badges, navigation, loading, empty and error states.
- Interactive components require default, pressed, focus-visible, disabled and loading states.
- Respect safe areas and platform navigation.

## Accessibility baseline
- Run `python tools/brand/check_brand_contrast.py`.
- 17 selected source-aligned pairs pass 4.5:1 normal-text contrast.
- Critical `#8A4650` is a surface, not small text on `#171717` (2.62:1); use white or paper text on that surface.
- Do not use white text on amber fill; use charcoal.
- Never use color as the only status or consequence cue.
- Test focus, icons, borders, disabled states, grayscale, color vision, reduced motion and actual screens.

## Product surface map
| Surface | Required treatment | Acceptance |
|---|---|---|
| App icon | Product symbol, mask-safe and appearance-aware | Native catalog validated |
| Launch/loading | Minimal, branded, non-blocking | Real device startup |
| Main menu | Product identity and clear primary action | Usability review |
| Decision UI | Cost, gain and consequence hierarchy | Narrative/playtest review |
| Inventory/status | Resource/state semantics | Domain and accessibility review |
| Settings | Familiar controls and explicit states | Accessibility review |
| Store listing | Real captures and accurate claims | Product-owner approval |
| Web/social | Correct product mark and studio endorsement | Brand review |

## Asset pipeline
- Keep original ZIP immutable at `docs/brand/source/QARAR_Full_Brand_Kit.zip` once binary upload is available.
- Editable masters: `docs/brand/masters/`.
- Derivatives: `docs/brand/exports/{android,ios,unity,web,social}/`.
- Record source, dimensions, format, color space, alpha, intended use, license, approval and SHA-256.
- Source PNGs are opaque RGB, not transparent.

## Platform restrictions
- Android adaptive icons need separate foreground/background and optional monochrome layers.
- Apple accepts bitmap PNGs or layered Icon Composer files; system masking and appearance variants apply. The supplied opaque, pre-rounded PNG is not a layered master. Prefer unmasked editable source layers and Icon Composer; test any bitmap fallback for double-masking and edge artifacts.
- Unity import type, max size, compression, mipmaps and platform overrides must be set per actual usage.
- Do not label auto-traced raster art as an original vector master.

## Approval boundary
This specification and Figma concept do not establish trademark clearance, final production UI, store acceptance or runtime readiness. Replace runtime assets only after source transfer, rights review, native export validation, device QA and reviewed PR.
