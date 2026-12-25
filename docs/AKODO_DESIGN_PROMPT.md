# Design prompt: Akodo redesign of "Izračunaj Me"

Copy everything below into your other agent.

---

## Your role

You are a senior product designer and .NET MAUI UI engineer. Redesign the entire mobile app "Izračunaj Me" (repo: DCFormaCalc) so it looks professional, modern, and consistent. You own the design system, every screen, the app icon, and the splash screen. Produce design specs AND implement them in the existing .NET MAUI project.

## Product context

- "Izračunaj Me" is a furniture and kitchen-cabinet design and manufacturing calculator.
- Users: kitchen makers, carpenters, joinery workshops.
- Platform: .NET MAUI 10, Android first (`net10.0-android`), dark theme today.
- UI language: English. Product name stays "Izračunaj Me".
- Tech: XAML pages + ViewModels (CommunityToolkit.Mvvm). Styles live in `src/DCFormaCalc.Mobile/Resources/Styles/`. There is only `Colors.xaml` today; no `Styles.xaml`, no custom fonts, no brand assets.

### Screens that exist (keep all features, improve all UI)

1. **LoginPage** — sign in / register (display name, email, password), mode toggle, error text.
2. **MainPage** — landing / workspace entry: app title, subtitle, version tag, API host, "Verify API Connection", "Open Workspace".
3. **ProjectsPage** — project list: create new project (name + notes), refresh, logout, project cards.
4. **ProjectDetailPage** — project info, notes, metadata, actions: Open Blueprint Viewer, Open Cut List, Create Kitchen.
5. **BlueprintPage** — 2D SVG and 3D (Three.js in WebView) blueprint viewer, toolbar toggle, status, export SVG / export 3D. WebView canvases stay white/light so drawings are readable.
6. **CutListPage** — optimization and export format pickers, summary cards (parts, sheets, area, edgebanding), parts table (13 columns), "by material" table, generate/export actions.
7. **OnboardingPage** — 6-step setup wizard: Units & Standards, Construction, Materials, Cabinet Types, Hardware, Naming & Export. Progress bar, card sections, back/next/finish, skip, busy overlay.

## Non-negotiable brand requirements (must have)

1. **Akodo purple is the primary brand color.** Every key action, active state, focus ring, highlight, progress bar, slider, check state, selected tab, and brand accent uses Akodo purple. Do not keep the old gold `#F5C35E`. Do not mix in unrelated bright colors as primary.
2. **The app must clearly say it was made by Akodo Agency.** Show "Made by Akodo Agency" in these places:
   - Login/register screen: wordmark style, under the product name or at the bottom.
   - MainPage: a visible "Made by Akodo Agency" credit near the title/version area.
   - OnboardingPage: small credit at the bottom of the first step (and/or wizard footer).
   - Splash screen: Akodo brand mark.
   - App icon: Akodo-branded mark (purple background, clean geometric utensil/cabinet or "A" monogram — no placeholder crosshair grid).
   - A reusable footer credit on other screens is welcome.
   Also use "Akodo" as the visual signature of the brand system: consistent purple, logo mark, and tone.
3. Keep the app name "Izračunaj Me" visible as the product name. Akodo Agency is the maker/brand.

## Design direction

- One coherent, refined **dark theme** with a purple-tinted near-black base. Premium, calm, precise — like a professional CAD/manufacturing tool, not a casino.
- High clarity for dense data (cut-list table, numeric inputs). Good contrast, readable numbers, tabular alignment.
- Modern rounded corners (10–14 dp), subtle 1 dp outlines, soft purple glow only on primary actions/selected states. No heavy drop shadows.
- Remove all emoji icons and arrow characters from buttons. Use clean vector/line icons (SVG or MAUI Path/FontImage). If you cannot add an icon font, draw simple geometry in XAML, but do not use emoji.
- Use one consistent spacing scale and one type scale everywhere.

## Design tokens (use these exact values; extend only if needed)

### Color
| Token | Value | Use |
|---|---|---|
| `AkodoPurple` (Primary) | `#6D28D9` | primary buttons, active states, progress, selection |
| `AkodoPurpleBright` | `#8B5CF6` | accent text, hover/focus, icons, glow |
| `AkodoPurpleDeep` | `#4C1D95` | pressed state, deep gradient start |
| `AkodoPurpleSoft` | `#A78BFA` | secondary accent, chips, links |
| `AkodoPurpleTint` | `#2A1B4D` | selected card background, badge background |
| `Background` | `#0F0B1A` | page background |
| `Surface` | `#181226` | cards, panels |
| `SurfaceRaised` | `#221A33` | inputs, elevated cards, table headers |
| `Outline` | `#33284A` | borders, dividers |
| `OnSurface` | `#F3EFFB` | primary text |
| `OnSurfaceMuted` | `#A79FC0` | labels, secondary text, placeholders |
| `Success` | `#34D399` | success states |
| `Warning` | `#FBBF24` | warnings |
| `Error` | `#F87171` | errors, destructive |
| `OnPrimary` | `#FFFFFF` | text on purple |

- Add a very subtle purple radial/linear tint on the page background (top highlight) if it fits MAUI cheaply.
- Contrast: body text ≥ 4.5:1. Purple buttons use white text. Muted text must still pass on `Surface`.
- Blueprint/CutList drawing canvas: keep white or light paper inside the WebView so lines stay readable. Frame it with dark UI chrome and purple accents. Fix the current mixed hardcoded light palettes on those pages.

### Typography
- One clean sans family already available on Android (e.g. Roboto / system sans). If you add a font, add it consistently to `Resources/Fonts` and the csproj.
- Display: 30–32 sp bold.
- Screen title: 20 sp bold, letter spacing small (do not over-space).
- Section title: 13 sp semibold/bold, title case (not ALL CAPS everywhere; use caps only for micro-labels or drop it).
- Micro-label: 11 sp, muted.
- Body: 14–15 sp.
- Table text: 11–12 sp, numbers right- or center-aligned, consistent column widths.
- Numbers/measurements: align with tabular feel; avoid wrapping dimensions.

### Shape, spacing, size
- Corner radius: cards 14, buttons/inputs 10, chips/badges 8, sheet/pill 999.
- Spacing scale: 4, 8, 12, 16, 20, 24, 32. Page padding 20. Card padding 16–20.
- Touch targets ≥ 44 dp. Button height: primary 48, secondary 44.
- Divider: 1 dp `Outline`.

## Required components (define once, reuse everywhere)

- Primary button (filled Akodo purple, white text, radius 10, height 48).
- Secondary button (transparent / SurfaceRaised, 1 dp purple or outline border, purple or OnSurface text).
- Ghost/text button (links, toggles).
- Destructive/quiet button (logout: muted or error style — not a harsh red block).
- Text input / labeled entry / labeled picker: consistent label, background `SurfaceRaised`, 1 dp outline, focus border `AkodoPurpleBright`, radius 10, height 48, padding 12.
- Card: `Surface`, 1 dp `Outline`, radius 14, padding 16–20.
- Section header, status banner (info/success/error), chip/badge, stat card, table header + rows, empty state, busy overlay, progress bar.
- Top bar pattern: back button (icon), screen title, right action.
- Brand elements: Akodo logo mark, wordmark, "Made by Akodo Agency" credit, splash screen, app icon.

## Screen-by-screen instructions

1. **LoginPage**: Branded hero at top — Akodo logo mark + "Izračunaj Me" + "Made by Akodo Agency". Card with mode title (Sign in / Create account), inputs with labels, inline error banner, full-width purple primary button, quiet toggle button. Center vertically, comfortable spacing. Remove the sharp-corner look.
2. **MainPage**: Replace the technical "workspace" table look with a clean branded landing. Hero card with app mark, product name, subtitle, version chip, "Made by Akodo Agency" credit. Info rows (Domain, Platform, API host) as clean key/value list. Connection status as a badge/banner. Secondary "Verify API Connection" + primary "Open Workspace". Remove the crosshair placeholder icon.
3. **ProjectsPage**: Sticky top bar with title, refresh icon button, logout quiet button. "New project" as a collapsible/compact card with inline inputs and one purple button. Project list as clean cards: name, description, updated date + subtle chevron; pressed state uses purple tint. Add a proper empty state ("No projects yet" + CTA). Status message as a banner only when non-empty (not a permanently empty line that shifts layout).
4. **ProjectDetailPage**: Top bar with back icon, title, refresh icon. Project header card (name large, notes). Metadata row (ID, created, updated). Action card: Blueprint (primary purple), Cut List (secondary), Create Kitchen (tertiary/outline). Keep all commands and bindings.
5. **BlueprintPage**: Top bar + view toggle (2D/3D) as a segmented control with purple active state, refresh icon. Status banner only when relevant. Drawing canvas framed as a card (radius, outline) with light paper. Bottom info/export card: summary line + two buttons. Unify colors with the dark theme; remove page-local light colors.
6. **CutListPage**: Top bar with export icon + refresh. Controls card: Optimization and Export format pickers side by side (or stacked on narrow screens) with consistent styling. Summary stat cards: 4 cards with purple-tinted backgrounds/icons — do not use four unrelated colors (purple, gold, green, red). Parts table: horizontal scroll allowed; header `SurfaceRaised` with purple-accented title; zebra or divider rows; fixed consistent column widths; readable numbers; highlight qty/edgebanding sensibly. "By material" card. Bottom export bar with primary purple button. Provide a clear empty state with "Generate Cut List". Keep all 13 columns of data.
7. **OnboardingPage**: Clean top bar (step title, "Step X of 6", Skip quiet button). Thin progress bar in Akodo purple with rounded ends; completion in `Success`. Step header with icon in a purple-tinted circle, title, description. Cards for each group; 2-column grids where space allows, with 12 dp gaps. Sticky bottom bar: Back (secondary) and Next/Finish (primary purple). Busy overlay uses dark scrim + purple spinner. Keep all 6 steps and every field.

## Implementation rules for the MAUI code

- Put ALL colors in `Resources/Styles/Colors.xaml` and ALL reusable control styles in a new `Resources/Styles/Styles.xaml`, merged in `App.xaml`.
- Reference tokens with `StaticResource` / `DynamicResource`. Remove hardcoded hex codes (`#F5C35E`, `#12161B`, etc.) from page XAML, `CardView`, `LabeledEntry`, `LabeledPicker`, and `AppShell`.
- Update `CardView`, `LabeledEntry`, `LabeledPicker` to match tokens and radius.
- Update `AppShell` background/foreground/colors to tokens.
- Update `MauiIcon`, `MauiSplashScreen` colors in the csproj to Akodo purple/dark, and replace `appicon.svg`, `appiconfg.svg`, `splash.svg` with the new Akodo-branded artwork.
- Keep every ViewModel command, binding, and feature. Do not delete screens or fields.
- Keep the app building for `net10.0-android`.
- No emoji glyphs in UI.

## Deliverables

1. A short design system summary (tokens, type, components).
2. Updated `Colors.xaml` + new `Styles.xaml`.
3. Updated all 7 page XAML files + shared controls + `AppShell`.
4. New app icon and splash SVG (Akodo purple, "Made by Akodo Agency" identity).
5. A per-screen checklist confirming: Akodo purple used, "Made by Akodo Agency" visible, no hardcoded legacy colors, no emoji, all bindings intact, build passes.

## Acceptance checklist

- Akodo purple is the unmistakable primary color across the app.
- "Made by Akodo Agency" is visible on login, main, onboarding, splash/app identity.
- All 7 screens share the same dark purple theme, spacing, radius, and type scale.
- Blueprint and Cut List no longer use their old conflicting light palettes (only the drawing canvas is light).
- Inputs, buttons, cards, tables, and status messages look like one system.
- No legacy gold (`#F5C35E`, `#FFD700`, `#B8860B`, `#DAA520`) remains.
- App icon and splash are not the placeholder grid.
- Project builds with `dotnet build` for the Android target.
