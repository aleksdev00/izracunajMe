# Furniture Cutting Assistant — Parts and Calculation Rules

**Document:** `05\_PARTS\_AND\_CALCULATION\_RULES.md`  
**Version:** 1.0  
**Status:** V1 Calculation Boundary  
**Primary Principle:** Generic parts, explicit rules, no invented woodworking logic


## 1. Purpose

This document defines:

- how furniture Parts are represented;

- how manual and calculated dimensions coexist;

- which calculation concepts are currently considered safe;

- how future calculation rules must be implemented;

- how manual overrides are protected;

- which woodworking assumptions are explicitly prohibited.

The calculation system must remain generic.

It must not be based on predefined furniture categories.


## 2. Core Principle

The application is NOT:

```
`Kitchen calculator`

`Wardrobe calculator`

`Shoe cabinet calculator`
```

The application operates on:

```
`Project`

`    ↓`

`Furniture Element`

`        ↓`

`Part`
```

Calculation rules may assist in creating or sizing Parts.

They must never define what types of furniture the application supports.


## 3. Part Definition

A `Part` represents one physical rectangular piece.

Minimum required information:

```
`Name`

`Quantity`

`Length`

`Width`

`Material`

`Edge Banding`
```

Example:

```
`Name: Stranica`

`Quantity: 2`

`Length: 720 mm`

`Width: 560 mm`

`Material: K110SM Bela · 18 mm`
```


## 4. Generic Part Names

The UI may provide common shortcuts:

```
`Stranica`

`Dno`

`Gornji deo`

`Polica`

`Ojačanje`

`Front`

`Krilo`

`Poleđina`

`Prečka`
```

These are conveniences only.

The user must always be able to select:

```
`Drugo / Custom`
```

and enter any name.

Part names MUST NOT control calculation logic.


## 5. Part Dimensions

V1 Parts are rectangular.

Each Part contains:

```
`Length`

`Width`
```

Both values are stored in millimeters.

Recommended domain representation:

```
`decimal Length;`

`decimal Width;`
```

Both values must be greater than zero before a Part can be considered valid for the final parts list.


## 6. Quantity

A Part contains:

```
`int Quantity;`
```

Quantity must be:

```
`\>= 1`
```

The application should default newly created Parts to:

```
`1`
```

The user may change it.


## 7. Element Dimensions

A Furniture Element may contain:

```
`Width`

`Height`

`Depth`
```

Example:

```
`Width: 600 mm`

`Height: 700 mm`

`Depth: 300 mm`
```

These dimensions provide context for calculation rules.

They do NOT automatically determine all Part dimensions.


## 8. Material Thickness

Calculation rules that depend on board thickness must obtain it from explicit Material information or explicit calculation configuration.

Example:

```
`Material:`

`K110SM Bela`


`Thickness:`

`18 mm`
```

Never use a globally hardcoded board thickness.


# Calculation System

## 9. Calculation Philosophy

Every calculation must be:

1. explicit;

2. deterministic;

3. testable;

4. documented;

5. based on known input values;

6. manually overridable.

The application must never silently guess furniture construction.


## 10. Calculation Rule Structure

Future calculation rules should conceptually behave like:

```
`Inputs`

`    ↓`

`Calculation Rule`

`    ↓`

`Calculated Value`

`    ↓`

`Editable Part`
```

Example:

```
`Element width: 600`

`Left board thickness: 18`

`Right board thickness: 18`


`        ↓`


`Internal width rule`


`        ↓`


`564 mm`


`        ↓`


`Part length: 564 mm`
```


## 11. Calculation Services

Calculation logic must remain outside domain entities and UI ViewModels.

Preferred architecture:

```
`Calculation Services`

`    ├── InternalDimensionCalculator`

`    ├── PartDimensionCalculator`

`    └── future rule implementations`
```

Avoid:

```
`FurnitureElement.CalculateEverything();`
```

and avoid calculations directly inside XAML code-behind.


## 12. Calculation Result

A calculated value should conceptually preserve:

```
`CalculatedValue`

`WasManuallyModified`
```

Example:

```
`Calculated:`

`564 mm`


`Current:`

`562 mm`


`Manual override:`

`Yes`
```

This allows future recalculation without losing user intent.


# Confirmed Generic Calculation Concepts

## 13. Internal Width

One confirmed generic calculation concept is subtracting the thickness of two side boards from an external width when calculating a part that fits between them.

Formula:

```
`Internal Width =`

`Element Width`

`- Left Side Thickness`

`- Right Side Thickness`
```

If both sides use the same material:

```
`Internal Width =`

`Element Width`

`- (2 × Material Thickness)`
```

Example:

```
`Element width: 600 mm`

`Material thickness: 18 mm`


`600 - 18 - 18 = 564 mm`
```

Result:

```
`Internal width: 564 mm`
```


## 14. Internal Width Must Not Assume Symmetry

The calculation architecture must not permanently assume both side boards always have the same thickness.

Preferred generic input:

```
`ExternalWidth`

`LeftThickness`

`RightThickness`
```

rather than only:

```
`ExternalWidth`

`BoardThickness`
```

This allows future constructions such as:

```
`Left: 18 mm`

`Right: 25 mm`
```

without rewriting the calculation engine.


## 15. Reinforcement Example

A known real-world example is a reinforcement board used in some hanging kitchen elements.

Example:

```
`Element width: 600 mm`

`Side thickness: 18 mm`


`Reinforcement length:`

`564 mm`


`Reinforcement width/height:`

`approximately 100 mm`
```

The 100 mm value is NOT a universal woodworking rule.

It may be used as:

```
`Suggested/default value: 100 mm`
```

but must remain editable.

The reinforcement itself remains a normal Part.


## 16. Reinforcement Is Optional

The application must never assume that every Furniture Element requires reinforcement.

The user may:

- add one;

- add multiple;

- omit it;

- change its dimensions;

- rename it.

Future templates may include reinforcement as a convenience.


# Fronts / Doors

## 17. Fronts Are Normal Parts

A Front or Door is represented as a standard Part.

Example:

```
`Name: Front`

`Quantity: 2`

`Length: ...`

`Width: ...`

`Material: ...`
```

This keeps the manufacturing model generic.


## 18. Luft

Some front calculations require spacing.

The user-facing term is:

```
`Luft`
```

Do NOT display:

```
`Zazor`

`Clearance`

`Gap`
```

in the Serbian V1 interface.


## 19. Luft Is Not Universal

Do not add one mandatory `Luft` value to every Part.

Luft belongs to calculation configuration when a calculation requires it.

Possible future configuration:

```
`Front Settings`


`Gornji luft`

`Donji luft`

`Levi luft`

`Desni luft`

`Luft između krila`
```

However, these individual formulas must not be automated until the actual woodworking rules are validated.


## 20. Multiple Fronts

The architecture must support multiple fronts.

Example:

```
`Element width:`

`600 mm`


`Number of fronts:`

`2`
```

The system must be capable of eventually considering:

- external left/right luft;

- luft between fronts;

- material thickness if relevant;

- user-defined dimensions.

Exact automatic formulas are NOT approved in this document.


## 21. Front Calculation Boundary

Until exact front rules are validated with the primary user:

V1 may allow:

```
`Number of fronts`

`Manual length`

`Manual width`

`Material`

`Luft reference`
```

but must not claim that an automatically generated front dimension is universally correct.

Manual control has priority.


# Shelves and Internal Parts

## 22. Shelves

A shelf is a normal Part.

A common shelf may use internal width.

However, shelf depth may differ from element depth.

Therefore this is NOT automatically valid:

```
`ShelfDepth = ElementDepth`
```

unless explicitly configured.

Example:

```
`Element depth:`

`300 mm`


`Shelf depth:`

`280 mm`
```

The difference may depend on construction.

Do not invent it.


## 23. Shelf Quantity

The user must be able to specify:

```
`Number of shelves`
```

or simply create a Part:

```
`Polica`

`Quantity: 3`
```

V1 should prefer the simplest workflow until validated automation exists.


## 24. Bottom and Top Parts

Bottom and top pieces are normal Parts.

They may sometimes use internal width.

However, the application must not assume they always sit between side panels.

Possible constructions may place them differently.

Therefore:

```
`BottomLength = InternalWidth`
```

must only be applied through an explicitly selected/validated rule.


# Back Panels

## 25. Back Panel

A back panel is a normal Part.

Example:

```
`Name: Poleđina`

`Quantity: 1`

`Length: 700 mm`

`Width: 600 mm`

`Material: Beli HDF 3 mm`
```


## 26. Back Panel Calculation

Different construction methods may affect back-panel dimensions.

Examples may include:

- panel covering the full rear dimensions;

- panel fitting inside;

- panel fitting into a groove;

- intentionally reduced dimensions.

Therefore V1 must NOT assume one universal back-panel formula.

Manual entry remains valid.


# Worktops

## 27. Worktops Are Normal Parts

A worktop is represented as a Part assigned to a Worktop Material.

Example:

```
`Name: Radna ploča`

`Quantity: 1`

`Length: 2400 mm`

`Width: 600 mm`

`Material: Concrete Grey · 38 mm`
```

No special furniture category is required.


## 28. Worktop Calculations

V1 does not require automatic worktop calculation.

Worktop dimensions may be entered manually.

Future rules may calculate worktops based on multiple elements, overhangs, wall dimensions, joins, etc.

These concepts are outside current validated calculation scope.


# Manual Parts

## 29. Manual Part Creation

The user must always be able to bypass calculation logic completely.

Workflow:

```
`+ Dodaj deo`


`Naziv`

`Količina`

`Dužina`

`Širina`

`Materijal`

`Kantovanje`
```

This is the universal fallback.

No calculation engine failure may prevent the user from completing a project manually.


## 30. Custom Dimensions

The user must be able to manually enter any valid Part dimensions.

Example:

```
`Naziv:`

`Specijalna prečka`


`Količina:`

`2`


`Dužina:`

`438 mm`


`Širina:`

`76 mm`
```

No predefined rule is required.


# Calculation Presets

## 31. Rule Presets vs Furniture Templates

These concepts must remain separate.

### Calculation Rule

Defines how a value is calculated.

Example:

```
`Fit between two side boards`
```

### Furniture Template

Defines a reusable collection of Parts and possibly calculation rules.

Example:

```
`My standard upper cabinet`
```

The application must not confuse these concepts.


## 32. Generic Calculation Rules

Future generic rules may include concepts such as:

```
`Manual dimension`


`Use element width`


`Use element height`


`Use element depth`


`Fit between two boards`


`Subtract custom value`


`Fixed value`
```

These are preferable to furniture-specific calculators because they can be reused across arbitrary furniture.


## 33. Example Future Rule

Instead of:

```
`KitchenShelfCalculator`
```

prefer a generic rule such as:

```
`DimensionRule:`

`ElementWidth`

`- LeftThickness`

`- RightThickness`
```

A shelf, bottom, reinforcement, or completely custom part may use the same rule.


## 34. Formula Composition

Future versions may support formula composition.

Conceptually:

```
`Part Length =`

`Element Width`

`- Left Material Thickness`

`- Right Material Thickness`

`- Custom Offset`
```

This capability is not required for V1.

The architecture should simply avoid preventing it.


# Recalculation and Manual Overrides

## 35. Manual Override Rule

Once the user manually changes a calculated dimension:

```
`IsManuallyModified = true`
```

The application must treat the current value as intentional.


## 36. Recalculation

If source values later change, such as:

```
`Element width:`

`600 → 650 mm`
```

the application must not silently replace manually modified Part dimensions.

Possible future UX:

```
`Element dimensions changed.`


`Some parts contain manual changes.`


`\[ Keep manual values \]`

`\[ Recalculate \]`
```

Exact UX is defined later.


## 37. Non-Modified Calculated Values

If a calculated Part has NOT been manually modified, automatic recalculation may be allowed after its source inputs change.

Example:

```
`Element width:`

`600 → 650`


`Side thickness:`

`18 + 18`


`Old internal width:`

`564`


`New internal width:`

`614`
```

This behavior must be deterministic and tested.


## 38. Calculation Provenance

Future calculated values should ideally preserve enough metadata to understand their source.

Example:

```
`Part:`

`Ojačanje`


`Length source:`

`InternalWidthRule`


`Inputs:`

`Element.Width`

`LeftSide.Material.Thickness`

`RightSide.Material.Thickness`
```

V1 does not need to expose this technical metadata to the user.


# Precision

## 39. Internal Precision

Calculations should use decimal millimeters.

Avoid floating-point arithmetic for dimensions where unnecessary.

Recommended:

```
`decimal`
```

rather than:

```
`float`
```


## 40. Display Precision

V1 should normally display:

```
`564 mm`
```

If a value contains meaningful decimal precision:

```
`564.5 mm`
```

it should not be silently rounded and lost.

Exact formatting rules belong in the UI specification.


# Validation

## 41. Calculation Input Validation

Before executing a calculation:

- required source dimensions must exist;

- dimensions must be positive;

- required materials must exist;

- material thickness must be valid;

- resulting dimension must be positive.

Example invalid calculation:

```
`Element width:`

`30 mm`


`Left thickness:`

`18 mm`


`Right thickness:`

`18 mm`


`Result:`

`-6 mm`
```

The application must reject this result.


## 42. Calculation Error

The user should receive a human-readable error.

Example:

```
`Nije moguće izračunati unutrašnju meru.`


`Debljina stranica je veća od širine elementa.`
```

Do not display stack traces or internal exception messages.


# V1 Calculation Scope

## 43. Required in V1

V1 MUST provide the architecture required for calculation rules.

V1 MUST support:

- element dimensions;

- material thickness;

- manual Part creation;

- manual Part dimensions;

- editable calculated values;

- Part value origin;

- manual modification state;

- safe future recalculation;

- validation of calculation results.


## 44. Approved Calculation

The only generic formula explicitly approved at this stage is:

```
`Internal dimension =`

`External dimension`

`- First boundary thickness`

`- Second boundary thickness`
```

This may only be applied when the user or a validated rule explicitly defines that the Part fits between those boundaries.

It must not automatically apply to every shelf, bottom, top, or reinforcement.


## 45. Conditionally Approved Convenience

The reinforcement example:

```
`Length = validated internal width`

`Width/height default = 100 mm`
```

may be used as a convenience only when explicitly chosen.

100 mm remains editable.

This is not a universal rule.


## 46. Not Approved for Automatic Calculation Yet

The following calculations must NOT be invented or automatically implemented until validated:

- universal shelf depth;

- universal bottom dimensions;

- universal top dimensions;

- universal back-panel dimensions;

- front dimensions;

- number of fronts;

- front luft rules;

- drawer dimensions;

- drawer-front calculations;

- sliding-door calculations;

- worktop overhang;

- worktop joints;

- toe-kick/plinth dimensions;

- leg-related body height;

- hinge-related dimensions;

- hardware clearances;

- groove deductions;

- edge-band thickness deductions;

- cutting blade/kerf compensation.


## 47. No Furniture-Specific Calculators

V1 must not introduce architecture such as:

```
`KitchenCalculator`

`WardrobeCalculator`

`ShoeCabinetCalculator`
```

as the core calculation model.

If future templates need helper logic, they must still ultimately use generic Part and calculation concepts.


## 48. No Name-Based Logic

Prohibited:

```
`if (part.Name == "Polica")`

`\{`

`    part.Length = element.Width - 36;`

`\}`
```

Also prohibited:

```
`if (element.Name.Contains("kuhinja"))`

`\{`

`    ...`

`\}`
```

User-entered names are labels, not business rules.


# Future Compatibility

## 49. Template Compatibility

A future template may say:

```
`Create:`

`2 × Side`

`1 × Bottom`

`2 × Shelf`

`1 × Reinforcement`
```

and assign generic calculation rules.

After generation, all resulting objects are normal editable Parts.


## 50. AI Compatibility

Future AI may recognize a furniture structure and propose:

```
`Element dimensions`

`Parts`

`Materials`

`Calculation rules`
```

Those proposals must become the same standard domain objects.

AI output must never bypass manual editing.


## 51. AR Compatibility

Future AR measurement may populate:

```
`Element.Width`

`Element.Height`

`Element.Depth`
```

The calculation engine can then use those values exactly as if they were manually entered.


## 52. Calculation Engine Success Criterion

The calculation architecture is successful when:

> A new calculation rule can be added without introducing a new furniture type and without modifying unrelated Parts, Projects, UI screens, or persistence behavior.


## 53. V1 Safety Principle

When the application does not know how a furniture dimension should be calculated:

**ask for manual input.**

Never guess.

A missing automation feature is acceptable.

A confidently generated incorrect cutting dimension is not.

