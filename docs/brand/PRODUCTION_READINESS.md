# Production brand delivery — CostOfStaying

**Checkpoint: 2026-12-14.** The original QARAR ZIP is present in the current execution workspace and was independently checked locally. Brand documentation, Figma foundations and baseline contrast checks have been added. The original binary package is **not yet committed to this repository**, and runtime integration is not verified.

## Source facts
- Archive SHA-256: `d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f`.
- Archive contains 13 RGB PNG files and one 8-page PDF profile.
- All 14 files passed byte-size, SHA-256 and PNG-dimension verification locally.
- All PNGs are opaque RGB images with no alpha channel.
- Source profile: QARAR is the umbrella studio; CostOfStaying is a narrative survival game about decision cost, balance and tension.
- Source rules: preserve proportions; clear space equals Q-mark height; do not stretch, recolor, bevel or alter tagline; no extra text inside app icons.
- Source colors: charcoal `#1A1A1A`, white `#FFFFFF`, black `#000000`, and amber values `#E39A1B` / `#D99A1F`.

## Work completed
- Source inventory in [ASSET_MANIFEST.md](ASSET_MANIFEST.md).
- Product-specific visual system in [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md).
- Research decisions in [RESEARCH_AND_DECISIONS.md](RESEARCH_AND_DECISIONS.md).
- Production flow in [WORKFLOW.md](WORKFLOW.md).
- Editable Figma foundation and screen concepts in [FIGMA_DESIGN_HANDOFF.md](FIGMA_DESIGN_HANDOFF.md).
- Baseline contrast report in [CONTRAST_AUDIT.md](CONTRAST_AUDIT.md).
- fixed-path ZIP verifier in `tools/brand/verify_brand_assets.py`.
- Machine-readable DTCG 2025.10 token export (`TOKENS.json`) and CSS reference (`TOKENS.css`).
- DTCG token verifier in `tools/brand/verify_brand_tokens.py`.
- Contrast regression checker in `tools/brand/check_brand_contrast.py`.
- CI workflow in `.github/workflows/brand-asset-verification.yml`.

## Binary repository gate
The source ZIP must be committed unchanged at `docs/brand/source/QARAR_Full_Brand_Kit.zip`. The connected GitHub writer in this session supports UTF-8 source-file writes but does not provide a binary upload path from the attached runtime file. Do not claim the archive is already in GitHub. CI verifies it when the exact path exists.

## Icon suitability
The supplied 1600×1600 icons are flattened, opaque RGB images. They are useful as references and previews, but are not complete native platform icon packages:
- Android adaptive icons require separate foreground/background layers and optional monochrome artwork.
- Apple accepts non-layered bitmap PNGs and layered Icon Composer files. Its system masks square icon artwork and supports default/dark/clear/tinted appearances. These supplied icons are opaque and visibly pre-rounded, so do not treat them as native-ready masters; prefer unmasked editable layers and Icon Composer output. Test any bitmap fallback for double-masking and edge artifacts.
Do not install the flattened source icons directly into native launcher catalogs and call them platform-complete.

## Typography
The source PDF specifies no typeface. Noto Sans (Latin) and Noto Sans Arabic are selected for the first UI pass because upstream Noto repositories publish them under SIL OFL 1.1. Keep OFL notices if font binaries are bundled. Final approval requires actual runtime rendering tests.

## Release gates
- [x] Archive SHA-256 verified in current execution workspace.
- [x] All 14 source files passed local size/hash/dimension checks.
- [x] Editable Figma foundations and six product screen concepts created.
- [x] 17 selected source-aligned text/background pairs passed 4.5:1 contrast.
- [ ] Original source ZIP committed unchanged to this repository.
- [ ] Figma palette refresh to the source-PNG-derived near-black / plum / gold direction; original source marks imported.
- [ ] Editable vector masters / native icon layers obtained or produced with provenance.
- [ ] Typeface licensing notices and runtime Arabic/Latin rendering verified.
- [ ] Complete component states and product screen families finished.
- [ ] Android adaptive foreground/background/monochrome layers, iOS AppIcon output and Google Play 512×512 PNG (32-bit sRGB, ≤1 MB) validated on target toolchains; see [RESEARCH_AND_DECISIONS.md](RESEARCH_AND_DECISIONS.md).
- [ ] Unity runtime integration and device screenshots verified.
- [ ] Store/marketing assets produced from actual product captures.
- [ ] Design/engineering review and relevant CI checks pass.

## Verification
```bash
python tools/brand/verify_brand_assets.py
python tools/brand/check_brand_contrast.py
```
