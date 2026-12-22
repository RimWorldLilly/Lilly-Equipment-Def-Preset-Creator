# Lilly Equipment Def Preset Creator

## Overview

A RimWorld 1.7 equipment Def preset creator. This is a standalone new mod and does not modify the existing `Lilly-Apparel-Stat-Cloner` repository or its settings.

The first release supports apparel ThingDefs identified by `ThingDef.IsApparel` and weapon ThingDefs identified by `ThingDef.IsWeapon`. Hats, armor, and apparel-based shield belts use the apparel path. Melee and ranged weapons, plus throwable equipment recognized by `IsWeapon`, use the weapon path. Consumables, raw materials, buildings, plants, animals, and Pawn Defs are out of scope.

## Workflow

1. Open `Lilly Equipment Def Preset Creator` from Options → Mod Settings. Its main page has separate `Preset Manager` and `Clone Work` entry buttons.
2. Use the separate `Preset Manager` and `Clone Work` buttons on the mod's settings main screen to open the desired workspace directly.
3. In `Preset Manager`, create categories and presets.
4. In the preset editor, choose the `All Equipment / Apparel / Weapon` target radio option first; the preset name and description fields appear below it, followed by the generated DefName prefix, label suffix, and supported field overrides.
5. Return to the mod settings main screen and press `Clone Work` to open that workspace.
6. Select a preset, then search for and select compatible source equipment.
7. Add selected equipment to the pending queue.
8. Return to the mod settings main page to review or remove queued entries and press `Save Clone Settings`.
9. Restart the game to register the generated Defs.

One source equipment Def can be linked to multiple presets. Use different DefName prefixes when making multiple variants from the same source.

## Presets

- Create custom categories and any number of presets.
- Presets are saved independently.
- Duplicate a preset to create a variant.
- Each preset targets Apparel, Weapon, or All Equipment.
- The mod settings main screen has separate `Preset Manager` and `Clone Work` entry buttons. Each opens its workspace directly; there is no tab switcher inside the full-screen workspace.
- The source equipment list shows each ThingDef icon. Add selections to the pending queue, then review/remove entries and save the clone settings from the mod settings main page.
- The target-type radio buttons appear before the preset name field.
- Type-specific settings apply only to compatible source Defs.

## Common settings

- DefName prefix, label suffix, custom description
- Stack limit
- Stat Bases / Stat Factors / Stat Offsets
- Clicking `+ StatDef` opens a catalog grouped by StatCategoryDef. Choose a category to browse its StatDefs; entries already added to that list are hidden.
- Trade Tags: search and multi-select tags already present on equipment Defs; apply the selected set with the replace option.

Stat Factors are applied by a Harmony patch to worn apparel and the pawn's primary weapon. Negative values follow the relevant StatDef's `applyFactorsIfNegative` setting.

## Apparel settings

- Apparel Tags: search and multi-select tags already present on apparel Defs, then replace the list.
- Covered Body Parts: search and multi-select registered BodyPartGroupDefs.
- Apparel Layers: search and multi-select registered ApparelLayerDefs, or manually add an `ApparelLayerDefName` that is not currently listed.

When replacement is disabled, the source list is inherited. When enabled, only checked entries replace the source list. Search narrows the visible choices without clearing selections outside the filter. Previously saved values remain visible even if no current Def advertises them. Manually entered ApparelLayerDefNames are stored as entered; names that do not resolve to a registered Def are ignored when the clone is generated.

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
