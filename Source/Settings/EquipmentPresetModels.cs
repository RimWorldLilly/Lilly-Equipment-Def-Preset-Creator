using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.EquipmentDefPresetCreator.Settings
{
    public enum EquipmentPresetTarget
    {
        AnyEquipment,
        Apparel,
        Weapon
    }

    public enum EquipmentRecipeUserMode
    {
        KeepOriginal,
        Add,
        Replace,
        None
    }

    public enum EquipmentStatMode
    {
        KeepOriginal,
        SetValue,
        RemoveOriginal
    }

    public sealed class EquipmentCraftingCost : IExposable
    {
        public string ThingDefName;
        public int Count = 1;

        public EquipmentCraftingCost() { }

        public EquipmentCraftingCost(string thingDefName, int count)
        {
            ThingDefName = thingDefName;
            Count = Math.Max(1, count);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref ThingDefName, "thingDefName");
            Scribe_Values.Look(ref Count, "count", 1);
        }
    }

    public sealed class EquipmentCommonStatPreset : IExposable
    {
        public string Id;
        public string Name = "새 공통 스탯";
        public List<EquipmentStatOverride> StatBases = new List<EquipmentStatOverride>();
        public List<EquipmentStatOverride> StatFactors = new List<EquipmentStatOverride>();
        public List<EquipmentStatOverride> StatOffsets = new List<EquipmentStatOverride>();
        public bool ClearOriginalStats;

        public EquipmentCommonStatPreset() { Id = Guid.NewGuid().ToString("N"); }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(Name)) Name = "새 공통 스탯";
            StatBases ??= new List<EquipmentStatOverride>();
            StatFactors ??= new List<EquipmentStatOverride>();
            StatOffsets ??= new List<EquipmentStatOverride>();
            foreach (EquipmentStatOverride entry in StatBases.Concat(StatFactors).Concat(StatOffsets))
                entry?.EnsureDefaults();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", "새 공통 스탯");
            Scribe_Collections.Look(ref StatBases, "statBases", LookMode.Deep);
            Scribe_Collections.Look(ref StatFactors, "statFactors", LookMode.Deep);
            Scribe_Collections.Look(ref StatOffsets, "statOffsets", LookMode.Deep);
            Scribe_Values.Look(ref ClearOriginalStats, "clearOriginalStats", false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) EnsureDefaults();
        }
    }

    public sealed class EquipmentPresetCategory : IExposable
    {
        public string Id;
        public string Name;

        public EquipmentPresetCategory() { }

        public EquipmentPresetCategory(string name)
        {
            Id = Guid.NewGuid().ToString("N");
            Name = name;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", "New Category");
        }
    }

    public sealed class EquipmentStatOverride : IExposable
    {
        public string StatDefName;
        public EquipmentStatMode Mode = EquipmentStatMode.KeepOriginal;
        // Retained for backward compatibility with saved presets created before operation modes.
        public bool Enabled;
        public float Value;

        public EquipmentStatOverride() { }

        public EquipmentStatOverride(string statDefName, float value)
        {
            StatDefName = statDefName;
            Value = value;
        }

        public void EnsureDefaults()
        {
            // Older versions used Enabled=true to mean "apply the entered value".
            if (Mode == EquipmentStatMode.KeepOriginal && Enabled)
                Mode = EquipmentStatMode.SetValue;
            Enabled = Mode == EquipmentStatMode.SetValue;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref StatDefName, "statDefName");
            Scribe_Values.Look(ref Mode, "mode", EquipmentStatMode.KeepOriginal);
            Scribe_Values.Look(ref Enabled, "enabled", false);
            Scribe_Values.Look(ref Value, "value", 0f);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }

    public sealed class EquipmentCustomApparelLayerDefinition : IExposable
    {
        public string DefName;
        public string Label;
        public int DrawOrder;

        public void EnsureDefaults()
        {
            DefName ??= string.Empty;
            Label ??= DefName;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref DefName, "defName", string.Empty);
            Scribe_Values.Look(ref Label, "label", string.Empty);
            Scribe_Values.Look(ref DrawOrder, "drawOrder", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }

    public sealed class EquipmentApparelLayerDrawOrderOverride : IExposable
    {
        public string ApparelLayerDefName;
        public int DrawOrder;

        public EquipmentApparelLayerDrawOrderOverride() { }

        public EquipmentApparelLayerDrawOrderOverride(string apparelLayerDefName, int drawOrder)
        {
            ApparelLayerDefName = apparelLayerDefName;
            DrawOrder = drawOrder;
        }

        public void EnsureDefaults()
        {
            ApparelLayerDefName ??= string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref ApparelLayerDefName, "apparelLayerDefName");
            Scribe_Values.Look(ref DrawOrder, "drawOrder", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }

    public sealed class EquipmentDefPreset : IExposable
    {
        public string Id;
        public string Name = "새 프리셋";
        public string Description = "";
        public string CategoryId;
        public EquipmentPresetTarget Target = EquipmentPresetTarget.AnyEquipment;

        public string DefNamePrefix = "LillyEquipment_";
        public string LabelSuffix = " - Lilly";
        public bool OverrideDescription;
        public string CustomDescription = "";

        public bool OverrideStackLimit;
        public int StackLimit = 1;

        // Crafting and category overrides are stored independently per preset.
        public bool OverrideThingCategories;
        public bool UseLillyEquipmentPresetCategory;
        public List<string> ThingCategoryDefNames = new List<string>();
        public bool OverrideCraftingCosts;
        public List<EquipmentCraftingCost> CraftingCosts = new List<EquipmentCraftingCost>();
        public bool OverrideRecipeWorkAmount;
        public int RecipeWorkAmount = 1000;
        public bool OverrideCostStuffCount;
        public int CostStuffCount = 75;
        public bool OverrideStuffCategories;
        public List<string> StuffCategoryDefNames = new List<string>();
        public EquipmentRecipeUserMode RecipeUserMode = EquipmentRecipeUserMode.KeepOriginal;
        public List<string> RecipeUserDefNames = new List<string>();
        public bool DedicatedEquipmentWorkTableDefaultInitialized;

        public List<EquipmentStatOverride> StatBases = new List<EquipmentStatOverride>();
        public List<EquipmentStatOverride> StatFactors = new List<EquipmentStatOverride>();
        public List<EquipmentStatOverride> StatOffsets = new List<EquipmentStatOverride>();
        public bool ClearOriginalStats;
        public List<string> SelectedSourceDefNames = new List<string>();

        public bool ReplaceTradeTags;
        public List<string> TradeTags = new List<string>();

        public bool ReplaceApparelTags;
        public List<string> ApparelTags = new List<string>();
        public bool ReplaceBodyPartGroups;
        public List<string> BodyPartGroupDefNames = new List<string>();
        public bool ReplaceApparelLayers;
        public List<string> ApparelLayerDefNames = new List<string>();
        public List<EquipmentApparelLayerDrawOrderOverride> ManualApparelLayerDrawOrderOverrides =
            new List<EquipmentApparelLayerDrawOrderOverride>();

        public bool OverrideMeleePower;
        public float MeleePower = 1f;
        public bool OverrideMeleeArmorPenetration;
        public float MeleeArmorPenetration = -1f;
        public bool OverrideMeleeCooldown;
        public float MeleeCooldown = 1f;

        public bool OverrideRangedRange;
        public float RangedRange = 30f;
        public bool OverrideBurstShotCount;
        public int BurstShotCount = 1;
        public bool OverrideRangedWarmup;
        public float RangedWarmup = 1f;
        public bool OverrideRangedCooldown;
        public float RangedCooldown = 1f;

        public EquipmentDefPreset() { }

        public EquipmentDefPreset(string categoryId, string name, EquipmentPresetTarget target)
        {
            Id = Guid.NewGuid().ToString("N");
            CategoryId = categoryId;
            Name = name;
            Target = target;
            EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(Name)) Name = "새 프리셋";
            DefNamePrefix ??= "LillyEquipment_";
            LabelSuffix ??= " - Lilly";
            CustomDescription ??= "";
            StatBases ??= new List<EquipmentStatOverride>();
            StatFactors ??= new List<EquipmentStatOverride>();
            StatOffsets ??= new List<EquipmentStatOverride>();
            foreach (EquipmentStatOverride entry in StatBases.Concat(StatFactors).Concat(StatOffsets))
                entry?.EnsureDefaults();
            SelectedSourceDefNames ??= new List<string>();
            SelectedSourceDefNames = SelectedSourceDefNames
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal).ToList();
            TradeTags ??= new List<string>();
            ApparelTags ??= new List<string>();
            BodyPartGroupDefNames ??= new List<string>();
            ApparelLayerDefNames ??= new List<string>();
            ManualApparelLayerDrawOrderOverrides ??= new List<EquipmentApparelLayerDrawOrderOverride>();
            foreach (EquipmentApparelLayerDrawOrderOverride entry in ManualApparelLayerDrawOrderOverrides)
                entry?.EnsureDefaults();
            ThingCategoryDefNames ??= new List<string>();
            if (UseLillyEquipmentPresetCategory)
                OverrideThingCategories = false;
            CraftingCosts ??= new List<EquipmentCraftingCost>();
            CraftingCosts.RemoveAll(entry => entry == null || string.IsNullOrWhiteSpace(entry.ThingDefName));
            foreach (EquipmentCraftingCost entry in CraftingCosts)
                if (entry.Count < 1) entry.Count = 1;
            StuffCategoryDefNames ??= new List<string>();
            StuffCategoryDefNames = StuffCategoryDefNames
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal).ToList();
            RecipeUserDefNames ??= new List<string>();
            RecipeUserDefNames = RecipeUserDefNames
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal).ToList();

            if (!DedicatedEquipmentWorkTableDefaultInitialized)
            {
                ThingDef dedicatedTable = DefDatabase<ThingDef>.GetNamedSilentFail("Lilly_EquipmentTable");
                if (dedicatedTable != null)
                {
                    if (RecipeUserMode == EquipmentRecipeUserMode.KeepOriginal
                        && RecipeUserDefNames.Count == 0)
                    {
                        RecipeUserMode = EquipmentRecipeUserMode.Add;
                        RecipeUserDefNames.Add(dedicatedTable.defName);
                    }
                    DedicatedEquipmentWorkTableDefaultInitialized = true;
                }
            }
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", "새 프리셋");
            Scribe_Values.Look(ref Description, "description", "");
            Scribe_Values.Look(ref CategoryId, "categoryId");
            Scribe_Values.Look(ref Target, "target", EquipmentPresetTarget.AnyEquipment);
            Scribe_Values.Look(ref DefNamePrefix, "defNamePrefix", "LillyEquipment_");
            Scribe_Values.Look(ref LabelSuffix, "labelSuffix", " - Lilly");
            Scribe_Values.Look(ref OverrideDescription, "overrideDescription", false);
            Scribe_Values.Look(ref CustomDescription, "customDescription", "");
            Scribe_Values.Look(ref OverrideStackLimit, "overrideStackLimit", false);
            Scribe_Values.Look(ref StackLimit, "stackLimit", 1);
            Scribe_Values.Look(ref OverrideThingCategories, "overrideThingCategories", false);
            Scribe_Values.Look(ref UseLillyEquipmentPresetCategory, "useLillyEquipmentPresetCategory", false);
            Scribe_Collections.Look(ref ThingCategoryDefNames, "thingCategoryDefNames", LookMode.Value);
            Scribe_Values.Look(ref OverrideCraftingCosts, "overrideCraftingCosts", false);
            Scribe_Collections.Look(ref CraftingCosts, "craftingCosts", LookMode.Deep);
            Scribe_Values.Look(ref OverrideRecipeWorkAmount, "overrideRecipeWorkAmount", false);
            Scribe_Values.Look(ref RecipeWorkAmount, "recipeWorkAmount", 1000);
            Scribe_Values.Look(ref OverrideCostStuffCount, "overrideCostStuffCount", false);
            Scribe_Values.Look(ref CostStuffCount, "costStuffCount", 75);
            Scribe_Values.Look(ref OverrideStuffCategories, "overrideStuffCategories", false);
            Scribe_Collections.Look(ref StuffCategoryDefNames, "stuffCategoryDefNames", LookMode.Value);
            Scribe_Values.Look(ref RecipeUserMode, "recipeUserMode", EquipmentRecipeUserMode.KeepOriginal);
            Scribe_Collections.Look(ref RecipeUserDefNames, "recipeUserDefNames", LookMode.Value);
            Scribe_Values.Look(ref DedicatedEquipmentWorkTableDefaultInitialized,
                "dedicatedEquipmentWorkTableDefaultInitialized", false);
            Scribe_Collections.Look(ref StatBases, "statBases", LookMode.Deep);
            Scribe_Collections.Look(ref StatFactors, "statFactors", LookMode.Deep);
            Scribe_Collections.Look(ref StatOffsets, "statOffsets", LookMode.Deep);
            Scribe_Values.Look(ref ClearOriginalStats, "clearOriginalStats", false);
            Scribe_Collections.Look(ref SelectedSourceDefNames, "selectedSourceDefNames", LookMode.Value);
            Scribe_Values.Look(ref ReplaceTradeTags, "replaceTradeTags", false);
            Scribe_Collections.Look(ref TradeTags, "tradeTags", LookMode.Value);
            Scribe_Values.Look(ref ReplaceApparelTags, "replaceApparelTags", false);
            Scribe_Collections.Look(ref ApparelTags, "apparelTags", LookMode.Value);
            Scribe_Values.Look(ref ReplaceBodyPartGroups, "replaceBodyPartGroups", false);
            Scribe_Collections.Look(ref BodyPartGroupDefNames, "bodyPartGroupDefNames", LookMode.Value);
            Scribe_Values.Look(ref ReplaceApparelLayers, "replaceApparelLayers", false);
            Scribe_Collections.Look(ref ApparelLayerDefNames, "apparelLayerDefNames", LookMode.Value);
            Scribe_Collections.Look(ref ManualApparelLayerDrawOrderOverrides,
                "manualApparelLayerDrawOrderOverrides", LookMode.Deep);
            Scribe_Values.Look(ref OverrideMeleePower, "overrideMeleePower", false);
            Scribe_Values.Look(ref MeleePower, "meleePower", 1f);
            Scribe_Values.Look(ref OverrideMeleeArmorPenetration, "overrideMeleeArmorPenetration", false);
            Scribe_Values.Look(ref MeleeArmorPenetration, "meleeArmorPenetration", -1f);
            Scribe_Values.Look(ref OverrideMeleeCooldown, "overrideMeleeCooldown", false);
            Scribe_Values.Look(ref MeleeCooldown, "meleeCooldown", 1f);
            Scribe_Values.Look(ref OverrideRangedRange, "overrideRangedRange", false);
            Scribe_Values.Look(ref RangedRange, "rangedRange", 30f);
            Scribe_Values.Look(ref OverrideBurstShotCount, "overrideBurstShotCount", false);
            Scribe_Values.Look(ref BurstShotCount, "burstShotCount", 1);
            Scribe_Values.Look(ref OverrideRangedWarmup, "overrideRangedWarmup", false);
            Scribe_Values.Look(ref RangedWarmup, "rangedWarmup", 1f);
            Scribe_Values.Look(ref OverrideRangedCooldown, "overrideRangedCooldown", false);
            Scribe_Values.Look(ref RangedCooldown, "rangedCooldown", 1f);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }

    public sealed class EquipmentSelectionListPreset : IExposable
    {
        public string Id;
        public string Name = "새 장비 목록";
        public List<string> SourceDefNames = new List<string>();

        public EquipmentSelectionListPreset() { Id = Guid.NewGuid().ToString("N"); }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(Name)) Name = "새 장비 목록";
            SourceDefNames ??= new List<string>();
            SourceDefNames = SourceDefNames.Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal).OrderBy(value => value, StringComparer.Ordinal).ToList();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", "새 장비 목록");
            Scribe_Collections.Look(ref SourceDefNames, "sourceDefNames", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) EnsureDefaults();
        }
    }

    public sealed class EquipmentOptionListPreset : IExposable
    {
        public string Id;
        public string ListType;
        public string Name = "새 목록";
        public List<string> Values = new List<string>();

        public EquipmentOptionListPreset() { Id = Guid.NewGuid().ToString("N"); }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(Name)) Name = "새 목록";
            ListType ??= string.Empty;
            Values ??= new List<string>();
            Values = Values.Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref ListType, "listType");
            Scribe_Values.Look(ref Name, "name", "새 목록");
            Scribe_Collections.Look(ref Values, "values", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) EnsureDefaults();
        }
    }

    public sealed class EquipmentPresetTabPreset : IExposable
    {
        public string Id;
        public string TabType;
        public string Name = "새 탭 설정";
        public EquipmentDefPreset Snapshot;

        public EquipmentPresetTabPreset() { Id = Guid.NewGuid().ToString("N"); }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(TabType)) TabType = string.Empty;
            if (string.IsNullOrWhiteSpace(Name)) Name = "새 탭 설정";
            Snapshot?.EnsureDefaults();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref TabType, "tabType");
            Scribe_Values.Look(ref Name, "name", "새 탭 설정");
            Scribe_Deep.Look(ref Snapshot, "snapshot");
            if (Scribe.mode == LoadSaveMode.PostLoadInit) EnsureDefaults();
        }
    }
    public sealed class EquipmentCloneBinding : IExposable
    {
        public string PresetId;
        public string SourceDefName;
        public bool Enabled = true;

        public EquipmentCloneBinding() { }

        public EquipmentCloneBinding(string presetId, string sourceDefName)
        {
            PresetId = presetId;
            SourceDefName = sourceDefName;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref PresetId, "presetId");
            Scribe_Values.Look(ref SourceDefName, "sourceDefName");
            Scribe_Values.Look(ref Enabled, "enabled", true);
        }
    }
}
