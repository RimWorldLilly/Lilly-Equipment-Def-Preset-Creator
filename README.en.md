# Lilly Equipment Def Preset Creator

## Overview

A RimWorld 1.7 equipment Def preset creator. This is a standalone new mod and does not modify the existing `Lilly-Apparel-Stat-Cloner` repository or its settings.

The first release supports apparel ThingDefs identified by `ThingDef.IsApparel` and weapon ThingDefs identified by `ThingDef.IsWeapon`. Hats, armor, and apparel-based shield belts use the apparel path. Melee and ranged weapons, plus throwable equipment recognized by `IsWeapon`, use the weapon path. Consumables, raw materials, buildings, plants, animals, and Pawn Defs are out of scope.

## Workflow

1. Open `Lilly Equipment Def Preset Creator` from Options → Mod Settings.
2. In `Preset Manager`, create categories and presets.
3. In the preset editor, choose the `All Equipment / Apparel / Weapon` target radio option first; the preset name and description fields appear below it, followed by the generated DefName prefix, label suffix, and supported field overrides.
4. Open `Clone Work` and select a preset.
5. Search for and select compatible source equipment.
6. Add source/preset combinations to the clone queue.
7. Review generated DefNames and save the queue.
8. Restart the game to register the generated Defs.

One source equipment Def can be linked to multiple presets. Use different DefName prefixes when making multiple variants from the same source.

## Presets

- Create custom categories and any number of presets.
- Presets are saved independently.
- Duplicate a preset to create a variant.
- Each preset targets Apparel, Weapon, or All Equipment.
- The target-type radio buttons appear before the preset name field.
- Type-specific settings apply only to compatible source Defs.

## Common settings

- DefName prefix, label suffix, custom description
- Stack limit
- Stat Bases / Stat Factors / Stat Offsets
- Clicking `+ StatDef` opens a catalog grouped by StatCategoryDef. Choose a category to browse its StatDefs; entries already added to that list are hidden.
- Trade Tags (append or replace)

Stat Factors are applied by a Harmony patch to worn apparel and the pawn's primary weapon. Negative values follow the relevant StatDef's `applyFactorsIfNegative` setting.

## Apparel settings

- Replace Apparel Tags
- Replace Covered Body Parts
- Replace Apparel Layers

When a replacement option is disabled, the source list is inherited. When enabled, the preset list replaces the source list. Empty replacement lists are supported.

## Weapon settings

- Melee Tool power
- Melee Tool armor penetration
- Melee Tool cooldown
- Ranged Verb range
- Ranged burst count
- Ranged warmup time
- Ranged cooldown

Melee Tool overrides apply to every copied Tool. Ranged Verb overrides apply to entries whose `VerbProperties.IsMeleeAttack` is false. Per-entry Tool/Verb editing is not included yet.

## Cloning and safety

- Original ThingDefs are never modified.
- The generator copies the source ThingDef, ApparelProperties, Tool, VerbProperties, recipe maker, and key mutable lists before applying overrides.
- Generated DefNames are restricted to ASCII letters, digits, and underscores.
- Existing DefNames are never overwritten; collisions are logged and skipped.
- Missing source Defs or StatDefs are skipped.
- Generated Defs are registered after loading completes. Saved source/preset bindings are generated on the next game start.
- Implied crafting recipes are registered for generated equipment when the source supports recipe generation.

## Initial-release limitations

This is the equipment-only first stage. Consumables, raw materials, buildings, furniture, plants, animals, and Pawn Defs are not supported.

A universal reflection editor for every ThingDef field, nested Comps/ModExtensions, or every individual Tool/Verb field is not included yet. Unedited source data is preserved where practical.

## Dependencies and build

- RimWorld 1.7
- Harmony 3.0
- .NET SDK 10

Run `Build.bat` from the mod root. The RimWorld root must contain `Assembly-CSharp.dll` and `UnityStubs.dll`, and the Harmony 1.7 assembly must be installed.
