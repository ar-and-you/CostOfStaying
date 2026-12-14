# CostOfStaying — Brand Research and Decisions

**Research snapshot:** 2026-12-14. Design research and technical guidance, not trademark clearance or legal advice.

## Primary references
- Apple HIG — App icons: https://developer.apple.com/design/human-interface-guidelines/app-icons/
- Android Developers — Adaptive icons: https://developer.android.com/develop/ui/compose/system/icon_design_adaptive
- W3C WCAG 2.2: https://www.w3.org/TR/WCAG22/
- Noto Arabic upstream project and SIL OFL 1.1: https://github.com/notofonts/arabic
- Noto Sans metadata: https://github.com/google/fonts/tree/main/ofl/notosans
- Unity Manual — Importing assets: https://docs.unity3d.com/Manual/ImportingAssets.html
- Google Play — Store listing assets: https://support.google.com/googleplay/android-developer/answer/9866151

## Source-derived findings
- QARAR is the umbrella studio; the products remain distinct.
- CostOfStaying is a narrative survival game about decision cost, balance and tension; its source motif is a balance scale with coins.
- Source palette: charcoal `#1A1A1A`, amber `#E39A1B` and `#D99A1F`, white and black.
- Clear space equals the Q-mark height. Do not stretch, recolor, bevel or change the tagline.
- Source app icons are opaque RGB images, not transparent.

## External research applied
- Android adaptive icons require separate foreground/background layers and may include monochromatic themed icon artwork.
- Apple HIG supports non-layered bitmap PNGs and layered Icon Composer files. The system masks square icon edges and supports default/dark/clear/tinted appearances; layered artwork gives finer control. These supplied opaque, pre-rounded PNGs are not layered masters, so do not call them native-ready without a masking/edge test.
- WCAG 2.2 AA normal text target is 4.5:1; selected palette pairs are measured by the local checker.
- Noto Sans and Noto Sans Arabic are available under SIL OFL 1.1; preserve license notices when distributing font binaries.

## Decisions
| ID | Decision | Status | Rationale |
|---|---|---|---|
| BR-01 | QARAR is studio layer; product mark stays independent | Adopted from source | Correct product separation |
| BR-02 | Preserve balance / coins motif | Adopted from source | Avoid speculative logo redesign |
| BR-03 | Use `#E39A1B` as primary working amber; retain `#D99A1F` alternate | Adopted for design pass | Deterministic while preserving both source values |
| BR-04 | Product palette remains separate from studio palette | Adopted | Prevent brand drift |
| BR-05 | Noto Sans + Noto Sans Arabic for first UI pass | Adopted candidate; runtime approval pending | Arabic/Latin coverage and OFL 1.1 |
| BR-06 | 14 baseline text/background pairs pass 4.5:1 | Implemented and locally tested | Measurable accessibility |
| BR-07 | Do not integrate flattened icons as native platform layers | Adopted | Android/iOS need platform-specific source layers |
| BR-08 | No fabricated store captures or gameplay claims | Adopted | Accuracy and trust |

## Open production gates
- Commit original ZIP unchanged to `docs/brand/source/`.
- Import source assets into Figma and replace wordmark placeholders.
- Confirm commercial/trademark rights for QARAR and product marks.
- Test font rendering in the target runtime and preserve OFL notices.
- Obtain editable masters or create approved Android/iOS icon layers with provenance.
- Complete product screen families and verify with real runtime captures.

## Change control
Changes to product name, symbol, studio/product relationship, canonical palette or type family require a recorded decision and updated Figma tokens/manifest. Use the existing brand PR chain; no direct main edits or auto-merge.
