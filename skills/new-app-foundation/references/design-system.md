# Design system: themes, tokens, icons, fonts

Worked example: Neuroscope `src/Neuroscope.Avalonia/Styles/{Colors,Controls,Icons,Brand}.axaml`, `App.axaml`,
`Services/ThemeService.cs`, `src/tests/Neuroscope.Avalonia.ViewTests/ModalityTintTests.cs`, `.agents/skills/ns-penpot/`.

## Tiers

Raw palette -> semantic light/dark roles -> control styles -> views.

```
Styles/
  AppStyles.axaml          the one bundle App and TestApp both include
  Palette.axaml            invariant color ramps (neutral, brand, accent, status + soft fills)
  Theme.axaml              ThemeDictionaries Light/Dark: semantic brushes aliasing the palette; role table header
  Typography.axaml         type ramp + text classes; font family resources
  Spacing.axaml            spacing scale and radii
  ThirdPartyOverrides.axaml  base-theme and library leaf keys re-tinted to semantic roles
  Controls/*.axaml         style classes and owned control themes, one widget family per file
  Icons.axaml              icon geometry (generated once the set warrants it)
```

Start with fewer files and split along these lines as the bundle grows.

Rules:
- Views use semantic roles only, through dynamic resource lookup so theme changes apply live. Raw colors live only in
  the palette; semantic entries alias with `StaticResource`, never a retyped hex.
- Brushes that are the same in both themes are defined once outside the theme dictionaries.
- A role added to Light is added to Dark in the same change.
- View-local styles are for layout only, never color or typography.
- Where include order decides precedence, comment it at the include; prefer a more specific selector or the control's
  own theme so order stops mattering.
- A role table at the top of `Theme.axaml` ("what you are painting -> which key") is the documentation agents read
  before choosing a brush.
- Never share a parented control through a resource; share geometry and create the `PathIcon` where it is used.

## Base theme and control templates

Choose the base theme up front from product constraints (`FluentTheme` is the conservative default). Keep stock
templates and re-tint them by overriding leaf resource keys. Own a control theme only when layout, interaction or
accessibility needs require it (Neuroscope replaced `ListBoxItem` because the base theme's row metrics broke
header-aligned tables), and cover owned themes with keyboard and focus tests. Leaf keys are undocumented internals:
one render test per re-tinted family catches renames on a package bump.

## Theme switching

`AppTheme { System = 0, Light, Dark }` for a new app; `System` maps to `ThemeVariant.Default`. Apply the persisted
preference at the ready point of the app lifecycle and assert the applied variant in a UI test. Code never caches a
resolved brush: bind, or subscribe to the variant change. When migrating an existing persisted enum, map legacy
values explicitly.

## Icons

- Provenance always: source set, license, and a notices entry.
- Single-color geometry on a fixed grid rendered with `PathIcon`, so color follows `Foreground` and state. Fill rules
  explicit (a mismatch renders holes or solids).
- Once the set grows: SVG sources in `Assets/icons/<set>/`, a `LICENSE` per set, and a generator that writes
  `Icons.axaml` and fails on unsupported SVG. One maintained icon package can replace both for a large catalog.
- Multi-color marks (logo) are drawings with their fill rule noted.

## Fonts

Package the UI font so metrics match on every machine, and reference it through a resource pointing at the embedded
face. Embed a monospace font when numeric readouts must align identically everywhere. Record licenses, glyph coverage
for the supported languages, and the fallback chain.

## Data visualization

Chart palettes are their own token set (light, dark, greyscale, high contrast, color-blind safe, print), selected per
chart, defaulting from the app theme. Do not mirror them as unused UI roles.

## Checks

- Light/Dark semantic key parity and type equality.
- Contrast by role and state against the chosen standard (text on surface, text on accent, focus ring on surface),
  in both themes. Not every token pair is a text pair.
- No raw colors in views or code outside the token files, with an allowlist for illustrations.
- Every role in the role table exists in both themes and is used.
- Category colors by naming convention (`{EnumMember}Brush`) exist for every enum member in both themes.
- Render tests for re-tinted library controls and opened custom popups.

## Live iteration

Dev builds carry markup hot reload and the UI driver: edit a role or style, save, the app reloads, the agent
screenshots both themes, then confirms on a fresh launch.

## Design-tool mirror (optional)

Pick one authority. Code-first: the app's `Styles/` is the source and a design library mirrors its roles, components
and states under the same names; proposals are mocked from the library and implemented in code, and code changes are
mirrored back (Neuroscope: Penpot through its MCP, driven by the `ns-penpot` skill). Design-first: a versioned token
export (W3C DTCG) generates the code tokens. Either way, the export and review step is small and deterministic, and
parity checks run on the code side. Components and states stay a manual review; do not promise zero drift.
