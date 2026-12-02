# Localization

Worked example: Neuroscope `src/Neuroscope.Avalonia/Localization/{AppLanguages,LanguageManager,Localized}.cs`,
`Strings*.json`, `src/tests/Neuroscope.Avalonia.ViewTests/{LocalizationTests,XamlLocalizationGuardTests}.cs`.

## Catalogs

- One base-language catalog (the fallback) and one file per culture, turned into strongly typed keys at compile time
  where the stack allows (trim- and refactor-safe).
- Neuroscope: `Irihi.Lingua`, nested JSON per culture, a source generator emitting one observable string per key.
  Alternative with per-entry comments and mature translator tooling: `.resx` with the built-in typed generator plus a
  wrapper for live switching. Whatever the provider, prove culture switching in a published build of the chosen
  runtime model.
- XAML binds observably. ViewModel code that reads a string synchronously must say when it re-reads; if a language
  change rebuilds the page, preserve navigation and in-progress edit state, or bind observably instead.

## Keys

Semantic, `Page.Section.Role`. A `Common` group for identical UI roles (OK, Cancel, Back). Never share sentence
fragments across contexts: one English word can need different gender or part of speech elsewhere. Plurals follow the
locale's plural categories (CLDR), not a fixed One/Many pair. Each key can carry translator context (a sibling context
file, or comments where the format has them).

## Culture

One apply site sets UI culture, formatting culture and the catalog, and pushes labels into libraries that draw their
own text; it runs before the first window and on a language change.

- Persisted language `""` means follow the system, read on every apply. Match on the primary subtag; unknown values
  fall back to the base language. Language names in the selector are endonyms.
- Persisted and wire formats are invariant; display formatting is cultural. In .NET, make CA1305/CA1304/CA1311
  errors.
- Persist invariant identifiers (enum values, codes); localize at display (converters, error-code -> key maps).

## Checks

1. **Standalone catalog check**, independent of compiler caches and test binaries (`check-catalogs`, see
   `asset-map.md`): explicit list of loaded locales, identical key sets, duplicate keys detected before a JSON parser
   silently overwrites them, no empty values, compatible placeholders (reordering allowed, escaped braces
   understood). Optional: source-aware unused-key detection. Gating parity with a build-property toggle that adds
   codes to `NoWarn` is a trap: the toggle is not a compile input, so the next incremental build is green unchecked.
2. **Literal-caption guard** over views, with a self-check that it is not vacuous and the do-not-translate list as its
   allowlist. Accessible names are text too: check that interactive controls get a localized `Name` and a stable
   untranslated `AutomationId`.
3. **Error-code mapping test**: every user-facing code maps to a catalog key or sits on a developer-only list;
   parameterized messages included.
4. **Runtime checks**: a long-label pseudo-locale at the smallest supported window and largest scale; date and number
   formatting; fallback; persisted culture; switching while a page holds state.

## Do-not-translate

One checked-in list (units, acronyms, file extensions, labels printed on hardware, persisted captions) consumed by
the literal guard, the catalog check and the translator glossary. Text written to logs, exceptions or a console that
mangles Unicode may be restricted to ASCII; user-facing catalog text is Unicode.

## Translator flow

Features land in the base language; missing translations fail the catalog check, which a feature branch may filter
locally but CI never skips. Before merge, a translator skill does one batched pass per feature with a glossary,
per-key context and a script that lists missing or stale keys per culture. Language quality is reviewed in context,
separately from key coverage. Ship the skill in the repo.
