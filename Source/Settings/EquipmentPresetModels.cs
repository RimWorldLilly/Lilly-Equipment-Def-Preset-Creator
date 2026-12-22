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
        public bool Enabled;
        public float Value;

        public EquipmentStatOverride() { }

        public EquipmentStatOverride(string statDefName, float value)
        {
            StatDefName = statDefName;
            Value = value;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref StatDefName, "statDefName");
            Scribe_Values.Look(ref Enabled, "enabled", false);
            Scribe_Values.Look(ref Value, "value", 0f);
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

        public List<EquipmentStatOverride> StatBases = new List<EquipmentStatOverride>();
        public List<EquipmentStatOverride> StatFactors = new List<EquipmentStatOverride>();
        public List<EquipmentStatOverride> StatOffsets = new List<EquipmentStatOverride>();
        public List<string> SelectedSourceDefNames = new List<string>();

        public bool ReplaceTradeTags;
        public List<string> TradeTags = new List<string>();

        public bool ReplaceApparelTags;
        public List<string> ApparelTags = new List<string>();
        public bool ReplaceBodyPartGroups;
        public List<string> BodyPartGroupDefNames = new List<string>();
        public bool ReplaceApparelLayers;
        public List<string> ApparelLayerDefNames = new List<string>();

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
            SelectedSourceDefNames ??= new List<string>();
            SelectedSourceDefNames = SelectedSourceDefNames
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal).ToList();
            TradeTags ??= new List<string>();
            ApparelTags ??= new List<string>();
            BodyPartGroupDefNames ??= new List<string>();
            ApparelLayerDefNames ??= new List<string>();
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
            Scribe_Collections.Look(ref StatBases, "statBases", LookMode.Deep);
            Scribe_Collections.Look(ref StatFactors, "statFactors", LookMode.Deep);
            Scribe_Collections.Look(ref StatOffsets, "statOffsets", LookMode.Deep);
            Scribe_Collections.Look(ref SelectedSourceDefNames, "selectedSourceDefNames", LookMode.Value);
            Scribe_Values.Look(ref ReplaceTradeTags, "replaceTradeTags", false);
            Scribe_Collections.Look(ref TradeTags, "tradeTags", LookMode.Value);
            Scribe_Values.Look(ref ReplaceApparelTags, "replaceApparelTags", false);
            Scribe_Collections.Look(ref ApparelTags, "apparelTags", LookMode.Value);
            Scribe_Values.Look(ref ReplaceBodyPartGroups, "replaceBodyPartGroups", false);
            Scribe_Collections.Look(ref BodyPartGroupDefNames, "bodyPartGroupDefNames", LookMode.Value);
            Scribe_Values.Look(ref ReplaceApparelLayers, "replaceApparelLayers", false);
            Scribe_Collections.Look(ref ApparelLayerDefNames, "apparelLayerDefNames", LookMode.Value);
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
