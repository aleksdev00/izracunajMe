# Furniture Cutting Assistant — UX/UI Specification

**Document:** `09\_UX\_UI\_SPECIFICATION.md`  
**Version:** 1.0  
**Status:** V1 Final UI/UX Specification  
**Visual Source of Truth:** `furniture-cutting-app-design-standalone.html`  
**Platform:** .NET MAUI — Android-first  
**Language:** Serbian (Latin)  
**Primary Goal:** Reproduce the approved mobile design faithfully while preserving native usability and maintainable MAUI implementation.


## 1. Purpose

This document translates the approved HTML mobile design into implementation requirements for the .NET MAUI application.

The HTML design is the visual source of truth for:

- screen structure;

- navigation;

- card hierarchy;

- typography emphasis;

- spacing direction;

- input layout;

- edge-banding interaction;

- bottom-sheet behavior;

- validation states;

- empty states;

- destructive confirmation states;

- primary and secondary actions.

The implementation does not need to reproduce the HTML/CSS mechanically.

The goal is to reproduce the same user experience using maintainable .NET MAUI controls and reusable components.


# 2. General Visual Direction

The approved design uses a restrained professional workshop-tool aesthetic.

The application should feel:

- minimalist;

- calm;

- modern;

- professional;

- practical;

- highly readable.

The design must avoid decorative complexity.

Priority is given to:

1. data readability;

2. dimensions;

3. clear actions;

4. fast input;

5. visible hierarchy.


# 3. Mobile Layout

The design reference uses a mobile viewport approximately:

```
`390 px wide`
```

The MAUI implementation must be responsive to normal Android phone widths.

Do not hardcode the UI to exactly 390 px.

Instead, use:

- responsive Grid layouts;

- flexible widths;

- `HorizontalOptions="Fill"`;

- adaptive spacing;

- proper scrolling.

The design should remain visually consistent on common phone widths.


# 4. Safe Areas

Respect Android safe areas and status/navigation regions.

Do not place important controls:

- under the system status bar;

- underneath Android navigation controls;

- too close to screen edges.


# 5. Page Structure

Most application pages use:

```
`Top App Bar`

`    ↓`

`Scrollable Content`

`    ↓`

`Optional persistent navigation / primary action`
```

Project-specific pages generally use standard back navigation.

Top-level pages may use bottom navigation.


# 6. App Bar

The app bar contains:

- optional Back button;

- page title;

- optional right-side action.

Typical layout:

```
`\[ ← \]  Page Title                       \[ ⋮ \]`
```

Use standard MAUI-native or custom-styled buttons/icons.

Back navigation must always behave predictably.


# 7. Bottom Navigation

The approved primary navigation contains:

```
`Projekti`

`Materijali`

`Podešavanja`
```

Each item uses:

- icon;

- text label;

- active state.

The active item uses stronger visual emphasis.

Bottom navigation is shown only where appropriate for top-level application areas.

Do not show it inside deep project-edit flows if it causes navigation ambiguity.


# 8. Icons

The HTML design uses simple Lucide-style line icons.

The MAUI implementation should use a visually similar consistent icon set.

Typical icons include:

- back arrow;

- plus;

- search;

- more / overflow;

- layers/materials;

- folder/projects;

- settings;

- clipboard/list;

- edge/board indicator.

Do not mix unrelated icon styles.


# 9. Cards

Cards are a major reusable component.

Typical card properties:

- subtle border;

- moderate corner radius;

- low visual elevation;

- compact internal spacing;

- clear hierarchy.

Cards are used for:

- projects;

- materials;

- elements;

- parts;

- summaries;

- selectable catalog items.

Cards must remain easy to tap.


# 10. Primary Action

Primary actions use one visually dominant button style.

Examples:

```
`+ Novi projekat`

`Kreiraj projekat`

`+ Dodaj materijal`

`Kreiraj element`

`+ Dodaj deo`

`Lista delova`

`Sačuvaj deo`

`Potvrdi izbor`
```

Primary actions should typically fill the available width on forms.


# 11. Secondary Actions

Secondary actions use lower-emphasis buttons.

Examples:

```
`Dupliraj`

`Izmeni`

`Sortiraj`

`Dodaj ručno`
```

Avoid visually competing with the primary action.


# 12. Destructive Actions

Destructive actions must use the destructive/error visual state.

Examples:

```
`Obriši`

`Obriši projekat`
```

Do not use destructive styling for normal navigation.


# 13. Typography

Dimensions are one of the most important pieces of information.

Examples:

```
`600 × 700 × 300 mm`

`720 × 560 mm`

`564 × 280 mm`
```

Dimension text should use:

- slightly increased font size;

- medium emphasis;

- tabular/consistent numeric appearance where available.

Users should be able to identify dimensions faster than descriptive metadata.


# 14. Secondary Text

Metadata uses a softer visual hierarchy.

Examples:

```
`8 elemenata`

`Izmenjeno danas`

`Iverica · 18 mm`

`HDF / Lesonit · 3 mm`
```

Secondary text must remain readable and must not become excessively low-contrast.


# 15. Measurement Inputs

Measurement fields should display the unit inline.

Example:

```
`Širina`

`\[ 600        mm \]`
```

Use numeric keyboard.

Do not require users to type:

```
`600mm`
```

The numeric value and unit are separate concepts.


# 16. Triple Dimension Input

Where width, height, and depth are entered together, use a three-column layout when phone width allows:

```
`Širina    Visina    Dubina`

`600       700       300`

`mm        mm        mm`
```

If the available width becomes too narrow, gracefully stack the fields.

Do not allow unreadably narrow numeric inputs.


# 17. Validation State

Invalid fields use:

- destructive border color;

- short inline error message.

Examples:

```
`Unesi naziv dela.`


`Najmanje 1.`


`Mora biti veće od 0.`


`Unesi širinu.`


`Materijal je obavezan.`
```

Errors must use simple Serbian language.

Do not expose technical validation codes.


# 18. Autosave vs Explicit Save

The overall application follows autosave where practical.

However, focused edit forms may still use explicit actions such as:

```
`Sačuvaj deo`

`Sačuvaj materijal`
```

where this makes the workflow clearer.

Avoid requiring repetitive confirmation for every minor interaction.


# Screen Specifications

# 19. Screen 1 — Projekti

## Purpose

Primary home screen.

## Header

```
`Projekti`
```

Optional overflow action.

## Content

Project cards.

Example:

```
`Kuhinja Petrović`

`8 elemenata`

`Izmenjeno danas`
```

Another:

```
`Garderober`

`3 elementa`

`Izmenjeno juče`
```

Each card includes:

- project name;

- element count;

- last modified text;

- overflow menu.

## Primary action

```
`+ Novi projekat`
```

## Navigation

Selecting a project opens:

```
`Pregled projekta`
```


# 20. Screen 2 — Novi projekat

## Fields

```
`Naziv projekta`

`Napomena (opciono)`
```

Example note placeholder:

```
`Mere, dogovor sa kupcem…`
```

## Primary action

```
`Kreiraj projekat`
```

## Behavior

After successful creation:

```
`Navigate → Pregled projekta`
```


# 21. Screen 3 — Pregled projekta

Example title:

```
`Kuhinja Petrović`
```

The page contains two primary sections:

```
`Materijali`

`Elementi`
```


## Materials Section

Example:

```
`K110SM Bela`

`Iverica · 18 mm`

`Beli HDF`

`HDF / Lesonit · 3 mm`
```

Action:

```
`+ Dodaj`
```


## Elements Section

Example:

```
`V1 — Viseći element`

`600 × 700 × 300 mm`

`7 delova`

`D1 — Donji element`

`800 × 720 × 560 mm`

`9 delova`
```

Action:

```
`+ Dodaj`
```

## Main CTA

```
`Lista delova`
```


# 22. Screen 4 — Materijali projekta

## Purpose

Show materials currently available inside the project.

## Summary

Example:

```
`3 materijala`

`u projektu`
```

## List

Material cards.

## Main CTA

```
`+ Dodaj materijal`
```


# 23. Screen 5 — Katalog materijala

## Search

Placeholder:

```
`Pretraži naziv, šifru ili dekor`
```

Search works locally.


## Filters

Approved design shows compact filters such as:

```
`Sve`

`Iverica`

`HDF`

`MDF`
```

Additional material types may be added if needed.

Do not create a dense multi-row filter interface.


## Material Card

Example:

```
`K110SM Bela`

`K110SM · Iverica · 18 mm`
```

Example:

```
`H1180 ST37 Hrast Halifax`

`H1180 · Iverica · 18 mm`
```

Selected material uses a visually highlighted card state.


## Secondary CTA

```
`+ Dodaj materijal ručno`
```


# 24. Screen 6 — Novi materijal

## Fields

```
`Naziv`

`Šifra / dekor`

`Tip materijala`

`Debljina`
```

Type uses selection control.

Example values:

```
`Iverica`

`MDF`

`HDF / Lesonit`

`Radna ploča`

`Ostalo`
```

Thickness uses numeric mm input.

## Primary CTA

```
`Sačuvaj materijal`
```


# 25. Screen 7 — Novi element

## Core Principle

The screen must remain completely generic.

There is no furniture-category selector.


## Fields

```
`Naziv elementa`

`Širina`

`Visina`

`Dubina`
```

Example:

```
`V1 — Viseći element`

`600`

`700`

`300`
```


## Dimension Preview

Show a summary card:

```
`Pregled dimenzija`


`600 × 700 × 300 mm`


`Svaku meru možeš kasnije promeniti.`
```

## Primary CTA

```
`Kreiraj element`
```


# 26. Screen 8 — Pregled elementa

Example title:

```
`V1 — Viseći element`
```


## Dimension Summary

Prominent card:

```
`Ukupne dimenzije`


`600 × 700 × 300 mm`


`Izmeni`
```


## Parts Section

Header:

```
`Delovi · 7`
```

Optional:

```
`Sortiraj`
```


## Part Cards

Example:

```
`Stranica ×2`


`700 × 300 mm`


`K110SM Bela · 18 mm`


`Kant: Desno`
```

Example:

```
`Dno ×1`


`564 × 300 mm`


`K110SM Bela · 18 mm`


`Bez kanta`
```


## Primary CTA

```
`+ Dodaj deo`
```


# 27. Screen 9 — Uređivanje dela

Example title:

```
`Novi deo`
```


## Fields

```
`Naziv dela`

`Količina`

`Dužina`

`Širina`

`Materijal`
```

Example:

```
`Polica`

`2`

`564 mm`

`280 mm`

`K110SM Bela · Iverica 18 mm`
```


## Material Selection

Material is displayed as a tappable selector card.

The user opens the material picker instead of typing the material name.


## Kantovanje Action

Dedicated secondary action:

```
`Podesi kantovanje`
```

with an edge/board icon.


## Bottom Actions

```
`Dupliraj`

`Sačuvaj deo`
```

The current HTML design shows duplication as a secondary action and saving as the primary action.


# 28. Screen 10 — Vizuelno kantovanje

This is one of the most important screens.

Example title:

```
`Kantovanje — Polica`
```


## Part Summary

Example:

```
`Polica ×2`

`K110SM · 18 mm`


`564 × 280 mm`
```


## Board Visual

Canonical layout:

```
`               GORE`


`          ┌─────────────┐`

`          │             │`

`LEVO      │  564 × 280  │      DESNO`

`          │             │`

`          └─────────────┘`


`               DOLE`
```

All four side labels are tappable.


## Selected Edge State

Selected edge receives a strong accent state.

The board itself remains visually simple.

Example:

```
`Obeležene ivice:`

`Gore, Desno`
```


## Instruction

Display:

```
`Dodirni ivicu da izabereš kant.`
```

Do not require instructions longer than this.


## CTA

```
`Izaberi kant za ivicu`
```

The active edge must be clear before opening selection.


# 29. Screen 11 — Izbor kanta

This interaction should feel like a mobile bottom sheet.

Example context:

```
`Izabrana ivica na ploči:`

`Desno`
```

Bottom sheet title:

```
`Desna ivica`
```

Subtitle:

```
`Izaberi kant za ovu ivicu`
```


## Options

First option:

```
`Bez kanta`
```

Then available EdgeBands.

Example:

```
`ABS K110SM Bela`

`ABS · 0.8 mm`

`ABS K110SM Bela`

`ABS · 2.0 mm`
```

Selected option uses clear selected state.


## Secondary action

```
`+ Dodaj kant ručno`
```

## Primary action

```
`Potvrdi izbor`
```


# 30. Screen 12 — Lista delova elementa

Example title:

```
`Delovi — V1`
```


## Summary

Example:

```
`7 različitih delova`

`10 komada ukupno`

`V1`
```


## Part Cards

Display:

- name;

- quantity;

- dimensions;

- material;

- edge-banding summary.

Example:

```
`Polica ×2`

`564 × 280 mm`

`K110SM Bela · 18 mm`

`Kant: Gore, Desno`
```


## Main CTA

```
`+ Dodaj deo`
```


# 31. Screen 13 — Finalna lista delova

Title:

```
`Lista delova`
```

This is the primary final verification screen.


## Grouping Tabs

The approved design uses:

```
`Po elementu`

`Po materijalu`
```

The active tab is visually emphasized.


## Summary

Example:

```
`2 elementa`

`16 različitih delova`


`23 komada`

`ukupno`
```


## Group by Element

Example section:

```
`V1 — Viseći element`
```

Then Part cards.

Another section:

```
`D1 — Donji element`
```


## Group by Material

When selected, equivalent structure is grouped by material.

Example:

```
`K110SM Bela · 18 mm`
```

followed by Parts.

Grouping must not alter underlying data.


# 32. Screen 14 — Empty State

Project empty state:

```
`Još nema projekata`


`Napravi prvi projekat i počni da dodaješ elemente i delove.`


`+ Novi projekat`
```

The empty state contains:

- simple icon;

- title;

- short explanation;

- primary CTA.

Do not use large tutorial content.


# 33. Screen 15 — Delete Confirmation

Example:

```
`Obriši projekat?`


`Projekat „Kuhinja Petrović“, svi elementi i delovi biće trajno obrisani.`
```

Actions:

```
`Odustani`

`Obriši projekat`
```

Destructive action uses destructive styling.

Modal must prevent accidental background interaction.


# 34. Screen 16 — Validation State

The design explicitly demonstrates validation.

Examples:

```
`Naziv dela`

`\[                \]`

`Unesi naziv dela.`

`Količina`

`\[ 0 \]`

`Najmanje 1.`

`Dužina`

`\[ -12 mm \]`

`Mora biti veće od 0.`

`Širina`

`\[     mm \]`

`Unesi širinu.`
```

Material selector:

```
`Izaberi materijal`


`Materijal je obavezan.`
```

Errors remain directly associated with the affected field.


# Shared Components

# 35. ProjectCard

Properties:

```
`Name`

`ElementCount`

`LastModified`

`OverflowCommand`
```


# 36. MaterialCard

Properties:

```
`Thumbnail / placeholder`

`Name`

`Code`

`Type`

`Thickness`

`Selected state`
```

Thumbnail is optional.

The card must work perfectly without an image.


# 37. PartCard

Properties:

```
`Name`

`Quantity`

`Length`

`Width`

`Material`

`Edge summary`

`Overflow actions`
```

Dimensions have prominent typography.


# 38. SummaryCard

Used for compact numerical summaries.

Examples:

```
`3 materijala`

`u projektu`
```

or:

```
`7 različitih delova`

`10 komada ukupno`
```


# 39. DimensionInput

Reusable control containing:

```
`Label`

`Numeric input`

`Unit suffix: mm`

`Validation state`

`Validation message`
```

Use numeric keyboard.


# 40. MaterialSelector

A card-like selector used inside forms.

Example:

```
`\[K110SM thumbnail\]`


`K110SM Bela`

`Iverica · 18 mm`


`\>`
```


# 41. EdgeBandBoardView

Dedicated reusable custom MAUI control.

Must support:

```
`Length`

`Width`

`Top selected state`

`Right selected state`

`Bottom selected state`

`Left selected state`

`Active edge`

`Edge tapped command`
```

The control does not perform persistence or business logic.


# 42. EdgeBandOption

Selectable row inside the bottom sheet.

Contains:

```
`radio-like state`

`name`

`type`

`thickness`
```


# 43. Bottom Sheet

The edge-band picker uses a bottom-sheet pattern with:

- rounded top corners;

- drag/handle visual;

- title;

- options;

- bottom action.

If native or toolkit MAUI bottom sheet support proves unreliable, a modal sheet-style page is acceptable as long as the experience visually matches the design.

Implementation reliability is more important than literal framework purity.


# 44. Tabs

The final list uses a two-state segmented control:

```
`Po elementu | Po materijalu`
```

Selected tab has:

- distinct surface;

- stronger text;

- subtle elevation/border.


# Colors and Visual Tokens

# 45. Color System

The approved design uses semantic colors rather than a large decorative palette.

Required semantic tokens:

```
`Background`

`Foreground`

`Card / Surface`

`Muted`

`Muted Foreground`

`Primary`

`Primary Foreground`

`Border`

`Input Border`

`Error / Destructive`

`Success`
```

The approved reference also supports light and dark semantics.


# 46. Accent

Primary selected/accent state uses a restrained blue.

Use the same accent for:

- selected edge;

- primary selection;

- focus ring;

- active selected card where appropriate.

Do not introduce multiple unrelated accent colors.


# 47. Border Radius

The design uses moderately rounded surfaces.

Suggested MAUI token families:

```
`Small radius`

`Input radius`

`Card radius`

`Modal radius`

`Full / pill radius`
```

Cards should be more rounded than text inputs but should not look overly soft or playful.


# 48. Spacing

Use a consistent spacing system.

Suggested design-token structure:

```
`4`

`8`

`12`

`16`

`20`

`24`

`32`
```

Exact implementation may vary slightly to match MAUI rendering.

The final app must retain the open, uncluttered feel of the design.


# 49. Touch Targets

All primary tappable controls should target approximately:

```
`44–48 dp minimum touch height`
```

even when the visible icon is smaller.

This is especially important for:

- edge selection;

- overflow buttons;

- back button;

- material rows;

- bottom navigation.


# 50. Edge Touch Targets

The visible edge line may be thin, but its actual tap target must be larger.

The user must not have to precisely hit a 2–3 px line.


# 51. Scroll Behavior

Long screens use vertical scrolling.

Examples:

- Project Overview;

- Material Catalog;

- Element Overview;

- Final Parts List.

Bottom navigation and modal/bottom-sheet interactions must not cover the last content item.

Use safe bottom padding.


# 52. Keyboard Behavior

Numeric inputs open numeric keyboard.

Text input screens must handle keyboard overlap correctly.

Primary action should remain reachable.

If needed, use:

```
`ScrollView`

`KeyboardAutoManagerScroll`
```

or equivalent MAUI behavior.


# 53. Focus Behavior

For creation forms, first meaningful field should receive focus where this improves speed.

Examples:

```
`Novi projekat → Naziv projekta`

`Novi materijal → Naziv`

`Novi deo → Naziv dela`
```

Do not force autofocus if it causes disruptive keyboard opening during navigation.


# 54. Loading States

Because V1 is local-first, normal loading should be very fast.

Use lightweight loading indicators only when required.

Do not show unnecessary full-screen spinners for simple SQLite operations.


# 55. Error State

Unexpected local persistence errors may use:

```
`Došlo je do greške.`

`Pokušaj ponovo.`
```

Provide retry where practical.

Do not expose exception text.


# 56. Offline UX

Do not show permanent offline warnings.

Offline operation is normal.

The app is designed to work without internet access.


# 57. Animations

Keep animations subtle.

Permitted:

- bottom sheet enter/exit;

- selected edge highlight;

- simple pressed states;

- page transitions.

Avoid:

- complex custom animations;

- decorative transitions;

- physics effects;

- delays that slow input.


# 58. Dark Mode

The HTML design has light/dark-aware semantic tokens.

Dark mode may be supported through system theme if this can be implemented cleanly.

However, dark-mode perfection must not delay V1 functionality.

Light mode remains the primary acceptance target unless otherwise specified.


# 59. Accessibility

Text and controls must maintain readable contrast.

Do not rely on color alone for:

- errors;

- selected edge state;

- selected material;

- selected tab.

Use structure, borders, weight, labels, or icons in addition to color.


# 60. No Desktop Table Layouts

Even on the final parts screen, do not use a dense desktop table.

The approved design uses mobile cards.

Maintain:

```
`Part name`

`Quantity`

`Dimensions`

`Material`

`Edge information`
```

in vertically readable cards.


# 61. No Furniture Category Selector

No screen in V1 may force:

```
`Kuhinja`

`Garderober`

`Cipelarnik`
```

as furniture categories.

Names such as:

```
`V1 — Viseći element`
```

are user-entered labels only.

This rule must remain visible in implementation review.


# 62. Manual Control

Every Part remains editable.

Every material remains replaceable.

Every edge assignment remains editable.

No UI must imply that calculated values are locked.


# 63. Design-to-MAUI Mapping

Recommended implementation mapping:

```
`HTML card`

`→ Border / Grid based reusable MAUI ContentView`


`HTML button`

`→ Button or tappable Border`


`HTML input`

`→ Entry`


`HTML textarea`

`→ Editor`


`HTML select`

`→ Picker or custom selector`


`HTML bottom sheet`

`→ Toolkit/native modal sheet`


`HTML tabs`

`→ custom segmented Grid/Border control`


`HTML board`

`→ custom EdgeBandBoardView`
```

Do not use a WebView to display the application UI.

The HTML is a design reference only.


# 64. Styling Resources

Create centralized resources.

Recommended:

```
`Resources/Styles/Colors.xaml`

`Resources/Styles/Typography.xaml`

`Resources/Styles/Controls.xaml`

`Resources/Styles/Spacing.xaml`
```

Avoid duplicating values across pages.


# 65. Final Visual Source-of-Truth Rule

When implementation differs from this specification:

1. first compare against the approved HTML design;

2. preserve the intended UX;

3. make only implementation-required adjustments;

4. do not redesign screens ad hoc during development.

If a MAUI limitation requires a visual change, preserve:

- information hierarchy;

- interaction order;

- control priority;

- workflow.


# 66. UX Acceptance Checklist

The V1 UX is accepted when the user can:

1. open Projects;

2. create a Project;

3. open Project Overview;

4. manage Project Materials;

5. search/add a Material;

6. manually add a Material;

7. create a generic Element;

8. see Element dimensions clearly;

9. add/edit Parts;

10. select a Part Material;

11. open visual Kantovanje;

12. tap individual edges;

13. select different EdgeBands;

14. return to the Part;

15. review the Element's Parts;

16. open the final Parts List;

17. switch between grouping by Element and Material;

18. understand validation errors;

19. understand empty states;

20. safely confirm destructive actions.

The UI should remain understandable without a tutorial.


# 67. Final UX Principle

The implementation should feel like the approved design:

**simple enough for everyday workshop use, structured enough to prevent mistakes, and generic enough to support any custom furniture project.**

