# Lilly Equipment Def Preset Creator

## Overview

A RimWorld 1.7 equipment Def preset creator. This is a standalone new mod and does not modify the existing `Lilly-Apparel-Stat-Cloner` repository or its settings.

The first release supports apparel ThingDefs identified by `ThingDef.IsApparel` and weapon ThingDefs identified by `ThingDef.IsWeapon`. Hats, armor, and apparel-based shield belts use the apparel path. Melee and ranged weapons, plus throwable equipment recognized by `IsWeapon`, use the weapon path. Consumables, raw materials, buildings, plants, animals, and Pawn Defs are out of scope.

## Workflow

1. Open `Lilly Equipment Def Preset Creator` from Options → Mod Settings.
2. Press `Preset Manager` on the main page to create categories and presets.
3. In the preset editor, choose the `All Equipment / Apparel / Weapon` target radio option first, then set the preset name, description, DefName prefix, label suffix, and supported overrides.
4. Return to the mod settings main page and open `Clone Work`.
5. Select a preset, then choose compatible source equipment from collapsible groups organized by source mod.
6. Add the selected equipment to the pending queue.
7. Return to the mod settings main page to review or remove queued entries, then press `Save Clone Settings`.
8. Restart the game to register the generated Defs.

One source equipment Def can be linked to multiple presets. Use different DefName prefixes when making multiple variants from the same source.

## Presets

- Create custom categories and any number of presets.
- Presets are saved independently.
- Duplicate a preset to create a variant.
- Each preset targets Apparel, Weapon, or All Equipment.
- The mod settings main screen has separate `Preset Manager` and `Clone Work` entry buttons. Each opens its workspace directly; there is no tab switcher inside the full-screen workspace.
- Source equipment is grouped into collapsible source-mod sections and shown as 64×64 icon tiles. Search matches the label, DefName, source mod name, and PackageId.
- Each source-mod header has `Select All` and `Deselect` buttons for the equipment visible in that mod's current search results. The buttons remain available while the group is collapsed and do not affect other mods.
- The target-type radio buttons appear before the preset name field.
- Type-specific settings apply only to compatible source Defs.

## Common settings

- DefName prefix, label suffix, custom description
- Stack limit
- Stat Bases / Stat Factors / Stat Offsets appear together in one row per StatDef, with independent enable checkboxes and values.
- Tag and Def selection lists are organized into collapsible source-mod groups. Search matches the item name, mod name, and PackageId.
- Tag and Def lists provide `Select All` and `Deselect` for the current search results, including BodyPartGroupDef and ApparelLayerDef. Saved values that no current Def can identify remain in a separate group.
- Every checkbox and radio indicator appears to the left of its label.
- Trade Tags: browse tags grouped by the mods whose equipment Defs declare them. A tag with the same name across multiple mods shares one selection state; the replace option applies the selected set.

Stat Factors are applied by a Harmony patch to worn apparel and the pawn's primary weapon. Negative values follow the relevant StatDef's `applyFactorsIfNegative` setting.

## Apparel settings

- Apparel Tags: search and multi-select tags already present on apparel Defs, then replace the list.
- Covered Body Parts: search and multi-select registered BodyPartGroupDefs grouped by source mod, with Select All and Deselect for the current search. When a loaded race's body definition reveals parent groups or parent body parts for an entry, that hierarchy is shown beside the entry.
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
