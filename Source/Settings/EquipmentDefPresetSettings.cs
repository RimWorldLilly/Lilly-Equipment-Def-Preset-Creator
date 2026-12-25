using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.EquipmentDefPresetCreator.Settings
{
    public sealed class EquipmentDefPresetSettings : ModSettings
    {
        public List<EquipmentPresetCategory> Categories = new List<EquipmentPresetCategory>();
        public List<EquipmentDefPreset> Presets = new List<EquipmentDefPreset>();
        // Legacy save data only. Retained so old clone queues can be migrated without losing active entries.
        public List<EquipmentCloneBinding> CloneBindings = new List<EquipmentCloneBinding>();
        public bool LegacyCloneQueueMigrated;
        public bool EnableGeneralLogs;
        public List<EquipmentSelectionListPreset> SelectionListPresets = new List<EquipmentSelectionListPreset>();
        public List<EquipmentCommonStatPreset> CommonStatPresets = new List<EquipmentCommonStatPreset>();
        public List<EquipmentOptionListPreset> OptionListPresets = new List<EquipmentOptionListPreset>();
        public List<EquipmentPresetTabPreset> PresetTabPresets = new List<EquipmentPresetTabPreset>();
        public List<EquipmentCustomApparelLayerDefinition> CustomApparelLayers =
            new List<EquipmentCustomApparelLayerDefinition>();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Categories, "categories", LookMode.Deep);
            Scribe_Collections.Look(ref Presets, "presets", LookMode.Deep);
            // Keep reading the previous queue key for one-way migration into preset-owned targets.
            Scribe_Collections.Look(ref CloneBindings, "cloneBindings", LookMode.Deep);
            Scribe_Values.Look(ref LegacyCloneQueueMigrated, "legacyCloneQueueMigrated", false);
            Scribe_Values.Look(ref EnableGeneralLogs, "enableGeneralLogs", false);
            Scribe_Collections.Look(ref SelectionListPresets, "selectionListPresets", LookMode.Deep);
            Scribe_Collections.Look(ref CommonStatPresets, "commonStatPresets", LookMode.Deep);
            Scribe_Collections.Look(ref OptionListPresets, "optionListPresets", LookMode.Deep);
            Scribe_Collections.Look(ref PresetTabPresets, "presetTabPresets", LookMode.Deep);
            Scribe_Collections.Look(ref CustomApparelLayers, "customApparelLayers", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            Categories ??= new List<EquipmentPresetCategory>();
            Presets ??= new List<EquipmentDefPreset>();
            CloneBindings ??= new List<EquipmentCloneBinding>();
            SelectionListPresets ??= new List<EquipmentSelectionListPreset>();
            SelectionListPresets.RemoveAll(item => item == null);
            foreach (EquipmentSelectionListPreset item in SelectionListPresets) item.EnsureDefaults();
            CommonStatPresets ??= new List<EquipmentCommonStatPreset>();
            CommonStatPresets.RemoveAll(item => item == null);
            foreach (EquipmentCommonStatPreset item in CommonStatPresets) item.EnsureDefaults();
            OptionListPresets ??= new List<EquipmentOptionListPreset>();
            OptionListPresets.RemoveAll(item => item == null);
            foreach (EquipmentOptionListPreset item in OptionListPresets) item.EnsureDefaults();
            OptionListPresets.RemoveAll(item => string.IsNullOrWhiteSpace(item.ListType));
            PresetTabPresets ??= new List<EquipmentPresetTabPreset>();
            PresetTabPresets.RemoveAll(item => item == null || item.Snapshot == null
                || string.IsNullOrWhiteSpace(item.TabType));
            foreach (EquipmentPresetTabPreset item in PresetTabPresets) item.EnsureDefaults();
            CustomApparelLayers ??= new List<EquipmentCustomApparelLayerDefinition>();
            CustomApparelLayers.RemoveAll(item => item == null);
            foreach (EquipmentCustomApparelLayerDefinition item in CustomApparelLayers) item.EnsureDefaults();
            CustomApparelLayers = CustomApparelLayers
                .Where(item => !string.IsNullOrWhiteSpace(item.DefName))
                .GroupBy(item => item.DefName, StringComparer.Ordinal)
                .Select(group => group.First()).ToList();

            // Split legacy Apparel and CraftingOptions templates without discarding existing settings.
            foreach (EquipmentPresetTabPreset legacy in PresetTabPresets.Where(item => item.TabType == "Apparel").ToList())
            {
                if (!PresetTabPresets.Any(item => item.TabType == "BodyParts"
                    && string.Equals(item.Name, legacy.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    var snapshot = new EquipmentDefPreset(legacy.Snapshot.CategoryId, legacy.Snapshot.Name, legacy.Snapshot.Target)
                    {
                        ReplaceBodyPartGroups = legacy.Snapshot.ReplaceBodyPartGroups,
                        BodyPartGroupDefNames = new List<string>(legacy.Snapshot.BodyPartGroupDefNames ?? new List<string>())
                    };
                    PresetTabPresets.Add(new EquipmentPresetTabPreset { TabType = "BodyParts", Name = legacy.Name, Snapshot = snapshot });
                }
                if (!PresetTabPresets.Any(item => item.TabType == "ApparelLayers"
                    && string.Equals(item.Name, legacy.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    var snapshot = new EquipmentDefPreset(legacy.Snapshot.CategoryId, legacy.Snapshot.Name, legacy.Snapshot.Target)
                    {
                        ReplaceApparelLayers = legacy.Snapshot.ReplaceApparelLayers,
                        ApparelLayerDefNames = new List<string>(legacy.Snapshot.ApparelLayerDefNames ?? new List<string>())
                    };
                    PresetTabPresets.Add(new EquipmentPresetTabPreset { TabType = "ApparelLayers", Name = legacy.Name, Snapshot = snapshot });
                }
            }
            foreach (EquipmentPresetTabPreset legacy in PresetTabPresets.Where(item => item.TabType == "CraftingOptions").ToList())
            {
                if (PresetTabPresets.Any(item => item.TabType == "RecipeWorktables"
                    && string.Equals(item.Name, legacy.Name, StringComparison.OrdinalIgnoreCase))) continue;
                var snapshot = new EquipmentDefPreset(legacy.Snapshot.CategoryId, legacy.Snapshot.Name, legacy.Snapshot.Target)
                {
                    RecipeUserMode = legacy.Snapshot.RecipeUserMode,
                    RecipeUserDefNames = new List<string>(legacy.Snapshot.RecipeUserDefNames ?? new List<string>()),
                    DedicatedEquipmentWorkTableDefaultInitialized = legacy.Snapshot.DedicatedEquipmentWorkTableDefaultInitialized
                };
                PresetTabPresets.Add(new EquipmentPresetTabPreset { TabType = "RecipeWorktables", Name = legacy.Name, Snapshot = snapshot });
            }

            Categories.RemoveAll(x => x == null);
            Presets.RemoveAll(x => x == null);
            CloneBindings.RemoveAll(x => x == null || string.IsNullOrWhiteSpace(x.PresetId)
                || string.IsNullOrWhiteSpace(x.SourceDefName));

            foreach (EquipmentPresetCategory category in Categories)
            {
                if (string.IsNullOrWhiteSpace(category.Id))
                    category.Id = Guid.NewGuid().ToString("N");
                if (string.IsNullOrWhiteSpace(category.Name))
                    category.Name = "새 분류";
            }

            if (Categories.Count == 0)
            {
                Categories.Add(new EquipmentPresetCategory("의류"));
                Categories.Add(new EquipmentPresetCategory("무기"));
                Categories.Add(new EquipmentPresetCategory("공통 장비"));
            }

            foreach (EquipmentDefPreset preset in Presets)
            {
                preset.EnsureDefaults();
                if (!Categories.Any(x => x.Id == preset.CategoryId))
                    preset.CategoryId = Categories[0].Id;
            }

            // The old UI required an explicit queue action after selecting sources. Preserve only
            // queued entries as active targets; checked-but-not-queued sources must not suddenly
            // generate equipment after upgrading.
            if (!LegacyCloneQueueMigrated)
            {
                foreach (EquipmentDefPreset preset in Presets)
                {
                    preset.SelectedSourceDefNames = CloneBindings
                        .Where(binding => binding.Enabled
                            && string.Equals(binding.PresetId, preset.Id, StringComparison.Ordinal)
                            && !string.IsNullOrWhiteSpace(binding.SourceDefName))
                        .Select(binding => binding.SourceDefName)
                        .Distinct(StringComparer.Ordinal)
                        .OrderBy(name => name, StringComparer.Ordinal)
                        .ToList();
                }

                LegacyCloneQueueMigrated = true;
            }

            // The old global queue is no longer used after migration.
            CloneBindings.Clear();

            // Migrate legacy named source-equipment lists into the new CloneTargets tab templates.
            foreach (EquipmentSelectionListPreset legacy in SelectionListPresets)
            {
                if (PresetTabPresets.Any(item =>
                    string.Equals(item.TabType, "CloneTargets", StringComparison.Ordinal)
                    && string.Equals(item.Name, legacy.Name, StringComparison.OrdinalIgnoreCase)))
                    continue;

                var snapshot = new EquipmentDefPreset(Categories[0].Id, legacy.Name, EquipmentPresetTarget.AnyEquipment)
                {
                    SelectedSourceDefNames = new List<string>(legacy.SourceDefNames ?? new List<string>())
                };
                PresetTabPresets.Add(new EquipmentPresetTabPreset
                {
                    TabType = "CloneTargets",
                    Name = legacy.Name,
                    Snapshot = snapshot
                });
            }

            // CloneBindings remains empty after its one-time migration.
        }

        public void ReplaceWith(EquipmentDefPresetSettings source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            Categories = source.Categories ?? new List<EquipmentPresetCategory>();
            Presets = source.Presets ?? new List<EquipmentDefPreset>();
            CloneBindings = source.CloneBindings ?? new List<EquipmentCloneBinding>();
            LegacyCloneQueueMigrated = source.LegacyCloneQueueMigrated;
            EnableGeneralLogs = source.EnableGeneralLogs;
            SelectionListPresets = source.SelectionListPresets ?? new List<EquipmentSelectionListPreset>();
            CommonStatPresets = source.CommonStatPresets ?? new List<EquipmentCommonStatPreset>();
            OptionListPresets = source.OptionListPresets ?? new List<EquipmentOptionListPreset>();
            PresetTabPresets = source.PresetTabPresets ?? new List<EquipmentPresetTabPreset>();
            CustomApparelLayers = source.CustomApparelLayers ?? new List<EquipmentCustomApparelLayerDefinition>();
        }

        public EquipmentDefPreset GetPreset(string id)
        {
            return Presets.FirstOrDefault(x => x != null && x.Id == id);
        }

        public EquipmentPresetCategory GetCategory(string id)
        {
            return Categories.FirstOrDefault(x => x != null && x.Id == id);
        }
    }
}
