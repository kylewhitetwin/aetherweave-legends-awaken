# Aetherweave fonts for Unity

No custom font needs to be made. The Style 1 kit uses two open-license
Google Fonts families (SIL Open Font License 1.1, license files included),
which can be embedded in a commercial Unity game:

- **Cinzel** (Regular / Bold / Black) — display: logo, hero names, banner
  titles, section headings. Carved Roman capitals; avoid long body text.
- **Alegreya Sans** (Regular / Medium / Bold / ExtraBold / Italic) — UI body:
  stats, buttons, filters, numbers, settings.
- **Alegreya Italic / Medium Italic** — quotes and dialogue emphasis only.

## Unity setup
1. Copy the .ttf files into `Assets/Fonts/`.
2. TextMeshPro: Window > TextMeshPro > Font Asset Creator; generate an SDF
   atlas per weight actually used (Cinzel Bold/Black, Alegreya Sans
   Regular/Bold are the core four). Dynamic atlas population mode is fine
   for prototype; bake a static atlas for release.
3. UI Toolkit: create Font Assets from the same TTFs and reference them in
   USS with `-unity-font-definition`.
4. Suggested TMP material: gold face (#e3b341) with slight bevel/outline for
   Cinzel headings; parchment (#f2e6d8) face, dark outline for body text
   over artwork. Keep the aether turquoise (#2ed3c6) for Summon/magic text.

## Coverage note
These are Latin subsets with full punctuation, but they do not include
★ ♥ ✦ glyphs. Use sprites/icons for stars and hearts (as the mockups do),
or add a small symbol fallback font in TMP's fallback list.
