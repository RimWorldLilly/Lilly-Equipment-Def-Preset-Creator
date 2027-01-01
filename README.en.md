# Lilly Equipment Def Preset Creator

## Overview

A RimWorld 1.7 equipment Def preset creator. This is a standalone new mod and does not modify the existing `Lilly-Apparel-Stat-Cloner` repository or its settings.

The first release supports apparel ThingDefs identified by `ThingDef.IsApparel` and weapon ThingDefs identified by `ThingDef.IsWeapon`. Hats, armor, and apparel-based shield belts use the apparel path. Melee and ranged weapons, plus throwable equipment recognized by `IsWeapon`, use the weapon path. Consumables, raw materials, buildings, plants, animals, and Pawn Defs are out of scope.

## Workflow

1. Open `Lilly Equipment Def Preset Creator` from Options → Mod Settings.
2. Press `Open Preset Editor` to create categories and presets.
3. In the preset editor, choose the `All Equipment / Apparel / Weapon` target radio option first, then set the preset name, description, DefName prefix, label suffix, and supported overrides.
4. Open the active preset's `복제 대상` tab and choose compatible source equipment from collapsible source-mod groups.
5. The selected source equipment is stored directly in the active preset's target list; there is no separate queue.
6. Press `Save` in the editor footer or `Save Selection` in the Clone Targets tab.
7. After saving, press `실시간 Def 적용` in Mod Options to add newly selected clones and update existing generated Defs and recipes in the current game. Fully removing an already registered cloned ThingDef still requires a game restart.

One source equipment Def can be linked to multiple presets. Use different DefName prefixes when making multiple variants from the same source.

## Temporarily removing and restoring source mods

- If a source equipment mod is disabled and its saved `ThingDef` name cannot be resolved, only that clone target is skipped for the current apply. The saved `SelectedSourceDefNames` entry and all preset values (stats, tags, crafting, apparel, and weapon settings) are not deleted or reset. Opening the preset editor or applying a Clone Targets template also keeps unresolved source names instead of filtering them out.
- The Clone Targets tab reports how many saved selections are currently unavailable because their source Def is not installed or does not match the preset's target type. They reappear when the source mod is restored or the preset target changes. They are removed from the saved list only after the user explicitly presses `보존 대상 제거` and confirms.
- Other available clone targets continue to apply. If a clone Def and its recipes from an earlier runtime apply are still registered in the current game, a temporarily missing source does not cause those recipes to be disabled.
- Re-enable the source mod and run `실시간 Def 적용` again. The stored target list and preset values are reused to create the missing clone or update its existing Def.
- If referenced StatDefs, BodyPartGroupDefs, ApparelLayerDefs, ThingCategoryDefs, StuffCategoryDefs, crafting materials, or worktables are missing, only those references are skipped; their saved names remain in the preset. When no valid replacement remains, the generator keeps the source equipment's original list where practical instead of applying an invalid empty list.
- **Important:** while the source equipment mod is absent, the generator cannot build a new clone Def from that missing source. If a save already contains instances of that generated equipment, loading and re-saving the affected save before restoring the source mod may produce missing-Def problems. Restore the source mod before loading that save. This handling preserves preset configuration and safely skips unavailable references; it does not replace the missing source Def itself. During save loading, unresolved ApparelLayerDef entries on worn apparel are removed before sorting; malformed apparel properties use a null-safe fallback sorter. Clone generation also removes unresolved body-part-group and apparel-layer entries from copied apparel properties. The missing layer Def is not recreated.

## Presets

- Create custom categories and any number of presets.
- Presets are saved independently.
- Duplicate a preset to create a variant.
- Each preset targets Apparel, Weapon, or All Equipment.
- Mod Settings has one `Open Preset Editor` entry button. Source equipment selection is the `복제 대상` tab of the active preset, without a separate clone-work window or second preset picker.
- Source equipment is grouped into collapsible source-mod sections and shown as 64×64 icon tiles. Search matches the label, DefName, source mod name, and PackageId.
- Each source-mod header has `Select All` and `Deselect` buttons for the equipment visible in that mod's current search results. The buttons remain available while the group is collapsed and do not affect other mods.
- A dedicated filter pane sits at the far right of the source equipment list. Checkboxes filter by covered body parts (BodyPartGroupDefs), Apparel Tags (including tags such as Royalty), Trade Tags, and Apparel Layers. These apparel filters affect apparel entries only and never hide weapons in Weapon or All Equipment presets. The filter pane's Select All / Deselect All buttons act on the current filter search results. Values within one filter group use OR logic; different groups are combined with AND logic.
- The source equipment list remembers its scroll position per preset category. Switching presets in the same category keeps the position, and switching to another category and back restores that category's last position.
- The target-type radio buttons appear before the preset name field.
- The main preset window's top header shows a `Compare Def` selector and the selected Def label first, followed on the same row by the existing `Category`, `Delete Preset`, and `Save` controls. The bottom editor footer is removed to give the settings content more room.
- Type-specific settings apply only to compatible source Defs.
- The preset editor is split into top tabs: `General / Stats / ThingCategory / Trade Tags / Crafting Materials / Crafting Options / Recipe Worktables / Apparel Tags / Body Parts / Apparel Layers / Weapon / Clone Targets`. ThingCategory and Trade Tags have separate tabs; Crafting is split into Crafting Materials and Crafting Options, and source equipment selection is a tab on the active preset. The selected tab uses a brighter blue background, a stronger outline, and lighter text without changing font size; inactive tabs have separate dark button surfaces, while hover has its own highlight. The Weapon tab is hidden for Apparel-only presets, and the Apparel tab is hidden for Weapon-only presets. Each tab keeps its own scroll position and has `Tab Save / Tab Load / Tab Copy / Tab Paste` controls for the entire tab. The controls inside grouped list pickers operate only on that individual list. The Stats tab uses the same top toolbar for common-stat copy/paste and named templates, removing the second duplicate action row while preserving existing common-stat templates and legacy Stats-tab templates. Previously saved source-equipment lists are migrated into the Clone Targets tab templates. Old Apparel tab templates also migrate BodyPartGroupDef and ApparelLayerDef settings into their new tab types, and old Crafting Options templates migrate recipe-worktable settings. Category change, preset deletion, and save actions are available together in the main window's top header.
- The separate `Categories` panel is removed. Categories are collapsible headers inside one combined `Categories and Presets` list, with each preset directly below its category. Search spans all categories; the search field has a visible `검색 :` label.
- The `New Category` name field is an add-only row above the list. Each category header has its own `Rename` and `Delete` actions on the right; rename is edited and saved inline. The last remaining category cannot be deleted. Deleting a category asks for confirmation and moves its presets into the replacement category named in the prompt.
- Use the `소속 분류` drop-down in the main window header to move the active preset. This moves only the preset; its equipment target type, clone targets, and other settings remain unchanged.

## Full settings backup

The main Mod Options page can save all mod settings to a named XML backup and restore a selected backup. A backup includes categories, presets, source-equipment targets, tab templates, and named list templates. Files are stored under `Config/LillyEquipmentDefPresetCreator/`. Loading a backup replaces the current settings and writes them to the normal Mod Settings file. A restored backup can be applied to the current game with `실시간 Def 적용` in Mod Options. Fully removing an already registered cloned ThingDef still requires a game restart.

## Graphic cloning

Generated equipment receives its own cloned GraphicData configuration, but shares the source Def's already-resolved Graphic and mask caches. Re-querying the same relative texture path can select a same-named asset from another active mod, so generation does not reload an identical graphic. Attachment graphics and UI/Stuff icon textures also reuse the source's loaded assets, while shader, color, size, offset, attachment, shadow, and damage-graphic configuration remains independent. Initial generation at game startup is queued as a separate `LongEventHandler.QueueLongEvent`, which runs after the current loading event has completed all `ExecuteWhenFinished` callbacks. This ensures RimWorld 1.7's deferred `ThingDef.PostLoad` graphic setup and `BuildableDef.PostLoad` UI-icon setup have populated the source caches before clones reuse them.

## Common settings

- DefName prefix, label suffix, custom description
- Stack limit
- Stat Bases / Stat Factors / Stat Offsets appear together in one row per StatDef. Each column has a horizontal `Keep Original / Set Value / Remove Original` radio group, and its numeric input remains visible and editable in every mode. Outside `Set Value`, the input is dimmed and is not applied to the generated clone. The comparison Def picker opens from the main header and uses the Clone Targets-style layout: source-mod list on the left and 64×64 equipment icon tiles on the right, with search across apparel and weapons. The selection is temporary editor state. When a comparison Def is selected, the value area is split in half: the left side contains the preset's editable number, while the right side displays the comparison Def's original value only when that StatDef entry exists. Base reads `statBases`, Factor reads `EquipmentStatFactorsExtension`, and Offset reads `equippedStatOffsets`; missing values leave the comparison area blank. `Keep Original` preserves the source value, `Set Value` replaces it or adds it when absent, and `Remove Original` removes only that StatDef entry in that column. The row's `X` resets all three fields for that StatDef.
- The existing global clear option remains available. `Clear all original stats, then apply specified entries` clears source Base / Factor / Offset values and reapplies only fields set to `Set Value`. When disabled, the three per-field radio modes are processed independently. If a referenced StatDef is missing, the generator defers the global Base / Offset clear for safety and applies only valid individual operations.
- Tag and Def selection lists use a two-pane layout: source mods on the left and values from the selected mod on the right. Search matches the item name, DefName, mod name, and PackageId.
- Tag and Def pickers use a two-pane layout: source mods on the left and their values on the right. Search and selection are retained, and each list has temporary `Copy / Paste` controls and named `Save / Load` templates. Trade Tags, Apparel Tags, BodyPartGroupDef, ApparelLayerDef, ThingCategoryDef, StuffCategoryDef, crafting materials, worktables, and other lists are stored independently; only lists of the same type can be pasted or loaded into one another.
- The left pane shows source mods with item and selected counts. The right-pane `Select All` and `Deselect` actions affect the currently selected source mod; the global actions above the search field affect all current search results. BodyPartGroupDef, ApparelLayerDef, crafting-material, and worktable lists use the same split layout. Saved values that no current Def can identify remain available under a dedicated saved-only source group.
- Every checkbox and radio indicator appears to the left of its label.
- Trade Tags: browse tags grouped by the mods whose equipment Defs declare them. A tag with the same name across multiple mods shares one selection state; the replace option applies the selected set.
- Common stats, including each Base / Factor / Offset mode and its specified value, can be copied and pasted between presets. Named common-stat templates are saved in ModSettings and remain available after restarting the game. Both the global clear option and the individual Keep / Set / Remove modes are included in common-stat copy/paste, named templates, and Stats-tab templates.

Stat Factors are applied by a Harmony patch to worn apparel and the pawn's primary weapon. Negative values follow the relevant StatDef's `applyFactorsIfNegative` setting.

## Apparel settings

- Apparel Tags: search and multi-select tags already present on apparel Defs, then replace the list.
- Covered Body Parts: search and multi-select registered BodyPartGroupDefs grouped by source mod, with Select All and Deselect for the current search. When a loaded race's body definition reveals parent groups or parent body parts for an entry, that hierarchy is shown beside the entry.
- Apparel Layers: the tab starts with a custom-layer creator. Enter a `DefName`, display label, and base `drawOrder` to register a real `ApparelLayerDef` in the runtime DefDatabase. DefNames must start with an ASCII letter and use only ASCII letters, digits, and underscores. If another mod or Core already owns the name, creation is rejected without overwriting that Def.
- Custom layer definitions are stored once in shared mod settings and restored during game startup and full-settings backup loading. They appear in the registered ApparelLayerDef picker for every preset. A newly created layer is automatically selected in the current preset; other presets can select it independently.
- Each preset can override the display priority of its selected layers. A custom layer starts with the base `drawOrder` entered at creation; use `Original` to restore that value. A preset override affects worn-apparel sorting only when that layer is the generated apparel's last layer and `Replace Apparel Layers` is enabled.
- Existing ApparelLayerDefs remain available through the searchable multi-select picker. The old direct DefName-entry row has been removed. Legacy saved manual layer-priority overrides are preserved. Existing ApparelLayerDef DefNames/IDs and global `drawOrder` values are never changed, so other mods' apparel is unaffected.

When replacement is disabled, the source list is inherited. When enabled, only checked entries replace the source list. Search narrows the visible choices without clearing selections outside the filter. Previously saved values remain visible even if no current Def advertises them. Previously saved names that no longer resolve are shown with a warning and ignored during generation. If no valid layer resolves, the clone keeps the source apparel layers instead of receiving an empty list, preventing RimWorld's missing-last-layer error.

## Crafting and category settings

All crafting-related values are stored **per equipment preset**, not in global mod options. Duplicating a preset copies these settings too.

- **ThingCategoryDef**: each preset has three radio-button modes: keep the source categories, replace them with the checked ThingCategoryDef list, or assign generated apparel and weapons to separate dedicated categories beneath `Apparel` and `Weapons`, respectively. The legacy apparel category DefName is retained for existing storage-filter references.
- **Crafting costs**: inherit the source costList or specify multiple materials with an independent quantity for each. The candidate picker shows the ThingCategoryDef hierarchy on the left and materials for the selected category on the right. An explicitly overridden empty list means zero material cost.
- **Work amount**: inherit the source recipeMaker.workAmount or set a positive integer. If the source has no recipe at all, choosing Add or Replace in Recipe Worktables creates a basic recipe using the generated equipment's crafting settings and the selected worktables.
- **Stuff count**: inherit costStuffCount or set a non-negative integer. Setting it to 0 removes the Stuff requirement entirely by clearing the generated Def's stuff categories. If difficulty-specific costs exist, the same count is applied there too.
- **Stuff categories**: inherit stuffCategories or replace them with selected StuffCategoryDefs. An explicitly overridden empty list disallows Stuff ingredients.
- **Recipe worktables**: a dedicated `Recipe Worktables` tab lets you keep the source list, add selected worktables, replace it with selected worktables, or disable automatic recipe generation. Worktable selection uses the same source-mod/value split pane.
- **Dedicated worktable**: a 1×1 `Lilly Equipment Table` is added to the Production menu and registered for both apparel and weapon bill work givers. It is selected by default for new presets and for existing presets whose worktable selection is empty; explicit existing selections are preserved.

These settings modify only the generated clone, not the source equipment. Each preset's saved source equipment list is used to generate clones on the next game start.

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
- Generated Defs are registered after loading completes. At the next game start, the generator reads each preset's saved source equipment list directly. On upgrade, only entries that were actually in the old pending queue are migrated as active targets; checked-but-not-queued sources are not unexpectedly generated.
- Both implied recipes generated from `ThingDef.recipeMaker` and explicitly-authored `RecipeDef` entries whose products include the source equipment are cloned. The generated recipe replaces only the source product with the cloned equipment and preserves ingredients, filters, skill/research requirements, and other outputs. The preset's keep/add/replace/disable worktable mode is applied to both recipe types. If neither kind exists, Add or Replace creates a basic RecipeDef from the generated equipment's crafting costs, Stuff settings, and work amount, then assigns the selected worktables.

## Initial-release limitations

This is the equipment-only first stage. Consumables, raw materials, buildings, furniture, plants, animals, and Pawn Defs are not supported.

A universal reflection editor for every ThingDef field, nested Comps/ModExtensions, or every individual Tool/Verb field is not included yet. Unedited source data is preserved where practical.

## Dependencies and build

- RimWorld 1.7
- Harmony 3.0
- .NET SDK 10

Run `Build.bat` from the mod root. The RimWorld root must contain `Assembly-CSharp.dll` and `UnityStubs.dll`, and the Harmony 1.7 assembly must be installed.

Pushing a commit to the main branch triggers a GitHub Actions build on Windows with .NET SDK 10. The RimWorld reference DLLs are downloaded from `RimWorldModBase/dll`. After a successful build, the workflow commits `Assemblies/Lilly.EquipmentDefPresetCreator.dll` to the repository and updates the About version and CHANGELOG commit count. Pull request builds only validate the code and do not commit to main. The generated DLL is also uploaded as an Actions artifact.
\n\n## Runtime Def updates\n\nUse `실시간 Def 적용` in Mod Options to update generated ThingDefs in place, add newly selected clones, refresh generated recipes, and reset related caches. Existing cloned ThingDefs that are no longer selected remain registered until the game is restarted; obsolete generated recipes are disabled for crafting immediately.\n