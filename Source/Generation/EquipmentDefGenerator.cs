using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lilly.EquipmentDefPresetCreator.Defs;
using Lilly.EquipmentDefPresetCreator.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.EquipmentDefPresetCreator.Generation
{
    public static class EquipmentDefGenerator
    {
        private static readonly HashSet<string> WarnedMissingApparelReferences =
            new HashSet<string>(StringComparer.Ordinal);

        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ApparelInterferenceCache =
            typeof(ApparelProperties).GetField("interferingBodyPartGroups",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ThingDefAllRecipesCache =
            typeof(ThingDef).GetField("allRecipesCached",
                BindingFlags.Instance | BindingFlags.NonPublic);

        // RimWorld 1.7 exposes ThingDef.Verbs as a getter, while the backing list is private.
        private static readonly FieldInfo ThingDefVerbsField =
            typeof(ThingDef).GetField("verbs", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo GraphicDataCachedGraphic =
            typeof(GraphicData).GetField("cachedGraphic", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly MethodInfo BuildableDefResolveIconMethod =
            typeof(BuildableDef).GetMethod("ResolveIcon", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo RecipePremultipliedSmallIngredients =
            typeof(RecipeDef).GetField("premultipliedSmallIngredients", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecipeDefWorkerCache =
            typeof(RecipeDef).GetField("workerInt", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecipeDefWorkerCounterCache =
            typeof(RecipeDef).GetField("workerCounterInt", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecipeDefIngredientValueGetterCache =
            typeof(RecipeDef).GetField("ingredientValueGetterInt", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecipeDefUiIconThing =
            typeof(RecipeDef).GetField("uiIconThing", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecipeDefCachedIcon =
            typeof(RecipeDef).GetField("cachedIcon", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecipeDefResolvedCachedIcon =
            typeof(RecipeDef).GetField("resolvedCachedIcon", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecipeDefSurgeryCache =
            typeof(RecipeDef).GetField("isSurgeryCached", BindingFlags.Instance | BindingFlags.NonPublic);

        private sealed class GeneratedEquipmentEntry
        {
            public ThingDef Source;
            public ThingDef Clone;
            public EquipmentDefPreset Preset;
        }

        public sealed class UnavailableSourceDetail
        {
            public string SourceDefName;
            public string ExpectedCloneDefName;
            public string PresetName;
            public string Reason;
        }

        public sealed class RuntimeApplyResult
        {
            public int ThingDefsCreated;
            public int ThingDefsUpdated;
            public int RecipeDefsCreated;
            public int RecipeDefsUpdated;
            public int RecipeDefsDisabled;
            public int UnavailableSourceDefs;
            public int MissingDefReferences;
            public readonly List<UnavailableSourceDetail> UnavailableSources =
                new List<UnavailableSourceDetail>();
        }

        private const BindingFlags PublicInstanceDeclaredOnly =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;

        private static readonly HashSet<string> PreservedDefIdentityFields =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "defName", "shortHash", "index", "modContentPack",
                "fileName", "defNameHash", "debugRandomId"
            };

        public static RuntimeApplyResult Generate(EquipmentDefPresetSettings settings, ModContentPack content)
        {
            return GenerateInternal(settings, content, false);
        }

        public static RuntimeApplyResult ApplyRuntime(
            EquipmentDefPresetSettings settings,
            ModContentPack content)
        {
            return GenerateInternal(settings, content, true);
        }

        private static RuntimeApplyResult GenerateInternal(
            EquipmentDefPresetSettings settings,
            ModContentPack content,
            bool updateExisting)
        {
            var result = new RuntimeApplyResult();
            if (settings == null || content == null)
                return result;

            settings.EnsureDefaults();
            CustomApparelLayerManager.RegisterAll(settings.CustomApparelLayers, content);
            var usedHashes = new HashSet<ushort>(
                DefDatabase<ThingDef>.AllDefsListForReading.Select(x => x.shortHash));
            var generatedDefs = new List<ThingDef>();
            var generatedEntries = new List<GeneratedEquipmentEntry>();
            var temporarilyUnavailableCloneNames = new HashSet<string>(StringComparer.Ordinal);
            int presetCount = settings.Presets.Count(item => item != null);
            int selectedSourceCount = settings.Presets
                .Where(item => item != null)
                .Sum(item => (item.SelectedSourceDefNames ?? new List<string>())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal).Count());

            EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 장비 생성기 시작. 프리셋: "
                + presetCount + " / 복제 대상: " + selectedSourceCount);

            foreach (EquipmentDefPreset preset in settings.Presets.Where(item => item != null))
            {
                List<string> selectedNames = (preset.SelectedSourceDefNames ?? new List<string>())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal).ToList();
                EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 프리셋 대상 확인: "
                    + preset.Name + " / " + selectedNames.Count + "개");

                foreach (string sourceDefName in selectedNames)
                {
                    ThingDef source = DefDatabase<ThingDef>.GetNamedSilentFail(sourceDefName);

                    if (source == null)
                    {
                        result.UnavailableSourceDefs++;
                        string expectedCloneName = BuildDefName(preset, sourceDefName);
                        temporarilyUnavailableCloneNames.Add(expectedCloneName);
                        ThingDef existingClone = DefDatabase<ThingDef>.GetNamedSilentFail(expectedCloneName);
                        bool existingClonePreserved = existingClone != null && existingClone.generated
                            && existingClone.modContentPack == content;
                        result.UnavailableSources.Add(new UnavailableSourceDetail
                        {
                            SourceDefName = sourceDefName,
                            ExpectedCloneDefName = expectedCloneName,
                            PresetName = preset.Name,
                            Reason = existingClonePreserved
                                ? "원본 Def가 현재 등록되어 있지 않습니다. 기존 복제 Def와 레시피를 유지하고 이번 갱신을 건너뜁니다."
                                : "원본 Def가 현재 등록되어 있지 않아 복제 생성을 보류했습니다."
                        });
                        continue;
                    }

                    if (!IsSupportedEquipment(source, preset.Target))
                    {
                        result.UnavailableSourceDefs++;
                        string expectedCloneName = BuildDefName(preset, sourceDefName);
                        temporarilyUnavailableCloneNames.Add(expectedCloneName);
                        result.UnavailableSources.Add(new UnavailableSourceDetail
                        {
                            SourceDefName = sourceDefName,
                            ExpectedCloneDefName = expectedCloneName,
                            PresetName = preset.Name,
                            Reason = "원본 Def가 프리셋의 적용 유형과 일치하지 않아 기존 복제 결과를 유지하고 이번 생성을 건너뜁니다."
                        });
                        Log.Warning("[Lilly Equipment Def Preset Creator] 원본 Def가 현재 프리셋 유형과 맞지 않습니다. "
                            + "기존 복제 결과를 보존하고 이번 갱신을 건너뜁니다: "
                            + sourceDefName + " / 프리셋: " + preset.Name);
                        continue;
                    }

                    string cloneName = BuildDefName(preset, source);
                    ThingDef existing = DefDatabase<ThingDef>.GetNamedSilentFail(cloneName);
                    bool updateOwned = existing != null
                        && existing.generated
                        && existing.modContentPack == content;

                    if (existing != null && (!updateExisting || !updateOwned))
                    {
                        Log.Warning("[Lilly Equipment Def Preset Creator] DefName 충돌로 건너뜁니다: "
                            + cloneName + (updateExisting
                                ? " (이 모드가 생성한 Def가 아니므로 갱신하지 않습니다.)"
                                : ""));
                        continue;
                    }

                    try
                    {
                        ThingDef candidate = CloneThingDef(source);
                        candidate.defName = cloneName;
                        candidate.label = (source.label.NullOrEmpty() ? source.defName : source.label)
                            + (preset.LabelSuffix ?? "");
                        candidate.description = preset.OverrideDescription
                            ? (preset.CustomDescription ?? "")
                            : source.description;
                        candidate.modContentPack = content;
                        candidate.generated = true;
                        candidate.shortHash = existing?.shortHash ?? 0;
                        candidate.index = existing?.index ?? ushort.MaxValue;
                        candidate.ClearCachedData();
                        candidate.ResolveDefNameHash();

                        ApplyCommonSettings(candidate, preset, result);
                        if (candidate.IsApparel)
                            ApplyApparelSettings(candidate, preset, result);
                        if (candidate.IsWeapon)
                            ApplyWeaponSettings(candidate, preset);
                        ApplyPresetCategoryAndCraftingSettings(candidate, preset, result);

                        ThingDef clone;
                        if (existing == null)
                        {
                            candidate.shortHash = CreateUniqueShortHash(candidate.defName, usedHashes);
                            DefDatabase<ThingDef>.Add(candidate);
                            candidate.ResolveReferences();
                            candidate.PostSetIndices();
                            clone = candidate;
                            result.ThingDefsCreated++;
                            EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 실시간/초기 Def 등록: "
                                + source.defName + " -> " + clone.defName + " / " + preset.Name);
                        }
                        else
                        {
                            CopyPublicDefFields(candidate, existing);
                            existing.ClearCachedData();
                            existing.ResolveReferences();
                            existing.PostSetIndices();
                            ThingDefAllRecipesCache?.SetValue(existing, null);
                            clone = existing;
                            result.ThingDefsUpdated++;
                            EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 실행 중 Def 갱신: "
                                + source.defName + " -> " + clone.defName + " / " + preset.Name);
                        }

                        generatedDefs.Add(clone);
                        generatedEntries.Add(new GeneratedEquipmentEntry
                        {
                            Source = source,
                            Clone = clone,
                            Preset = preset
                        });
                    }
                    catch (Exception ex)
                    {
                        Log.Error("[Lilly Equipment Def Preset Creator] 장비 Def 복제 실패: "
                            + sourceDefName + " / " + preset.Name + "\n" + ex);
                    }
                }
            }

            if (generatedDefs.Count == 0 && !updateExisting)
            {
                EquipmentDefPresetCreatorMod.LogGeneralMessage(
                    "[Lilly Equipment Def Preset Creator] 현재 생성할 수 있는 장비가 없습니다. 저장된 복제 대상 수: "
                    + selectedSourceCount + " / 현재 누락 또는 유형 불일치 원본: "
                    + result.UnavailableSourceDefs
                    + ". 원본 Def가 다시 등록되면 저장된 설정으로 재생성할 수 있습니다.");
                return result;
            }

            if (generatedDefs.Count > 0)
            {
                EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 장비 Def 처리 완료: 신규 "
                    + result.ThingDefsCreated + "개 / 갱신 " + result.ThingDefsUpdated
                    + "개. 레시피 갱신을 처리합니다.");
                RefreshThingCategoryCaches(generatedDefs);
            }
            else if (updateExisting)
            {
                if (temporarilyUnavailableCloneNames.Count > 0)
                {
                    EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 원본 Def가 누락된 복제 대상 "
                        + temporarilyUnavailableCloneNames.Count + "개는 기존 레시피를 유지합니다. "
                        + "유효한 원본이 있는 대상만 갱신합니다.");
                }
                else
                {
                    EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 현재 선택된 복제 대상이 없습니다. "
                        + "기존 복제 Def는 유지하고 연결된 레시피를 비활성화합니다.");
                }
            }

            GenerateRecipeDefs(generatedEntries, updateExisting, content, result,
                temporarilyUnavailableCloneNames);
            DefDatabase<ThingDef>.InitializeShortHashDictionary();
            ApparelProperties.ResetStaticData();
            PawnApparelGenerator.Reset();

            EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] Def 반영 완료: 신규 장비 "
                + result.ThingDefsCreated + " / 갱신 장비 " + result.ThingDefsUpdated
                + " / 신규 레시피 " + result.RecipeDefsCreated
                + " / 갱신 레시피 " + result.RecipeDefsUpdated
                + " / 비활성화 레시피 " + result.RecipeDefsDisabled
                + " / 보류 원본 Def " + result.UnavailableSourceDefs
                + " / 건너뛴 누락 Def 참조 " + result.MissingDefReferences);
            return result;
        }

        public static bool IsSupportedEquipment(ThingDef def, EquipmentPresetTarget target)
        {
            if (def == null || def.modContentPack == EquipmentDefPresetCreatorMod.Instance?.Content)
                return false;

            bool apparel = def.IsApparel;
            bool weapon = def.IsWeapon;

            switch (target)
            {
                case EquipmentPresetTarget.Apparel:
                    return apparel;
                case EquipmentPresetTarget.Weapon:
                    return weapon;
                default:
                    return apparel || weapon;
            }
        }

        public static string BuildDefName(EquipmentDefPreset preset, ThingDef source)
        {
            return BuildDefName(preset, source?.defName);
        }

        private static string BuildDefName(EquipmentDefPreset preset, string sourceDefName)
        {
            if (preset == null || string.IsNullOrWhiteSpace(sourceDefName))
                return "";
            return SanitizeDefName(preset.DefNamePrefix) + sourceDefName;
        }

        private static string SanitizeDefName(string value)
        {
            string source = value ?? "LillyEquipment_";
            string normalized = new string(source.Where(c =>
                (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                || (c >= '0' && c <= '9') || c == '_').ToArray());
            return string.IsNullOrEmpty(normalized) ? "LillyEquipment_" : normalized;
        }

        private static ThingDef CloneThingDef(ThingDef source)
        {
            var clone = (ThingDef)MemberwiseCloneMethod.Invoke(source, null);

            // Keep graphic configuration independent, but resolve textures against the source
            // mod. The generated Def belongs to this mod, while its texture paths usually do not.
            clone.graphicData = CloneGraphicData(source.graphicData);
            InitializeGraphicCachesFromSource(source, clone);

            clone.statBases = CloneStatModifiers(source.statBases);
            clone.equippedStatOffsets = CloneStatModifiers(source.equippedStatOffsets);
            clone.tradeTags = source.tradeTags == null
                ? new List<string>() : new List<string>(source.tradeTags);
            clone.thingCategories = source.thingCategories == null
                ? new List<ThingCategoryDef>() : new List<ThingCategoryDef>(source.thingCategories);
            clone.costList = CloneCostList(source.costList);
            clone.costListForDifficulty = CloneCostListForDifficulty(source.costListForDifficulty);
            clone.stuffCategories = source.stuffCategories == null
                ? new List<StuffCategoryDef>() : new List<StuffCategoryDef>(source.stuffCategories);
            clone.modExtensions = source.modExtensions == null
                ? new List<DefModExtension>() : new List<DefModExtension>(source.modExtensions);
            clone.recipeMaker = CloneRecipeMaker(source.recipeMaker);
            clone.tools = CloneTools(source.tools);
            CloneVerbProperties(source, clone);

            if (source.apparel != null)
            {
                clone.apparel = (ApparelProperties)MemberwiseCloneMethod.Invoke(source.apparel, null);
                clone.apparel.tags = CloneStrings(source.apparel.tags);
                clone.apparel.bodyPartGroups = source.apparel.bodyPartGroups == null
                    ? new List<BodyPartGroupDef>() : new List<BodyPartGroupDef>(source.apparel.bodyPartGroups);
                clone.apparel.layers = source.apparel.layers == null
                    ? new List<ApparelLayerDef>() : new List<ApparelLayerDef>(source.apparel.layers);
                clone.apparel.forceEyesVisibleForRotations =
                    source.apparel.forceEyesVisibleForRotations == null
                        ? new List<int>() : new List<int>(source.apparel.forceEyesVisibleForRotations);
            }

            return clone;
        }

        private static GraphicData CloneGraphicData(
            GraphicData source,
            Dictionary<GraphicData, GraphicData> cache = null)
        {
            if (source == null)
                return null;

            cache ??= new Dictionary<GraphicData, GraphicData>();
            if (cache.TryGetValue(source, out GraphicData existing))
                return existing;

            // MemberwiseClone preserves all RimWorld 1.7 fields, including data omitted by
            // GraphicData.CopyFrom. Replace mutable containers and drop only the cached Graphic.
            var clone = (GraphicData)MemberwiseCloneMethod.Invoke(source, null);
            cache[source] = clone;

            // Graphic instances are immutable shared render resources. Keep the source cache
            // instead of forcing a second texture/mask lookup for an otherwise identical Def.

            clone.shaderParameters = CloneMemberwiseList(source.shaderParameters);
            clone.attachPoints = CloneMemberwiseList(source.attachPoints);
            clone.attachments = source.attachments == null
                ? null
                : source.attachments.Select(item => CloneGraphicData(item, cache)).ToList();

            clone.shadowData = source.shadowData == null
                ? null
                : (ShadowData)MemberwiseCloneMethod.Invoke(source.shadowData, null);

            if (source.damageData != null)
            {
                clone.damageData = (DamageGraphicData)MemberwiseCloneMethod.Invoke(source.damageData, null);
                clone.damageData.scratches = CloneStrings(source.damageData.scratches);
                clone.damageData.scratchMats = source.damageData.scratchMats == null
                    ? null : new List<Material>(source.damageData.scratchMats);
            }

            clone.asymmetricLink = source.asymmetricLink == null
                ? null
                : (AsymmetricLinkData)MemberwiseCloneMethod.Invoke(source.asymmetricLink, null);

            return clone;
        }

        private static List<T> CloneMemberwiseList<T>(List<T> source) where T : class
        {
            if (source == null)
                return null;

            var result = new List<T>(source.Count);
            foreach (T item in source)
            {
                result.Add(item == null
                    ? null
                    : (T)MemberwiseCloneMethod.Invoke(item, null));
            }
            return result;
        }

        private static void InitializeGraphicCachesFromSource(ThingDef source, ThingDef clone)
        {
            if (source == null || clone == null)
                return;

            // ContentFinderRequester is diagnostic context in RimWorld 1.7; it does not pin
            // ContentFinder to that mod's asset holder. Re-loading the same relative path here
            // can therefore pick a different mod's texture/mask. Reuse the already-resolved
            // source Graphic and icon caches; these render resources are safe to share.
            Def previousRequester = ContentFinderRequester.requester;
            ContentFinderRequester.requester = source;
            try
            {
                if (source.graphicData != null)
                {
                    Graphic sourceGraphic = source.graphicData.Graphic;
                    clone.graphic = sourceGraphic;
                    if (clone.graphicData != null)
                    {
                        GraphicDataCachedGraphic?.SetValue(clone.graphicData, sourceGraphic);
                        ShareAttachedGraphicCaches(source.graphicData, clone.graphicData,
                            new HashSet<GraphicData>());
                    }
                }
                else
                {
                    clone.graphic = source.graphic;
                }

                if ((source.uiIcon == null || source.uiIcon == BaseContent.BadTex)
                    && BuildableDefResolveIconMethod != null)
                {
                    BuildableDefResolveIconMethod.Invoke(source, null);
                }

                clone.uiIcon = source.uiIcon;
                clone.uiIconMaterial = source.uiIconMaterial;
                clone.uiIconColor = source.uiIconColor;
                clone.uiIconColorTwo = source.uiIconColorTwo;
                clone.uiIconAngle = source.uiIconAngle;
                clone.stuffUiIcons = source.stuffUiIcons == null
                    ? null
                    : new Dictionary<StuffAppearanceDef, Texture2D>(source.stuffUiIcons);
            }
            finally
            {
                ContentFinderRequester.requester = previousRequester;
            }

            if (clone.graphic == null || clone.graphic == BaseContent.BadGraphic)
            {
                Log.Warning("[Lilly Equipment Def Preset Creator] 원본 그래픽 캐시가 유효하지 않습니다: "
                    + source.defName);
                clone.graphic = source.graphic;
            }

            if ((clone.uiIcon == null || clone.uiIcon == BaseContent.BadTex)
                && source.uiIcon != null && source.uiIcon != BaseContent.BadTex)
            {
                Log.Warning("[Lilly Equipment Def Preset Creator] 원본 UI 아이콘 캐시를 복제 장비에 연결하지 못했습니다: "
                    + source.defName);
                clone.uiIcon = source.uiIcon;
                clone.uiIconMaterial = source.uiIconMaterial;
                clone.uiIconColor = source.uiIconColor;
                clone.uiIconColorTwo = source.uiIconColorTwo;
                clone.uiIconAngle = source.uiIconAngle;
            }
        }

        private static void ShareAttachedGraphicCaches(
            GraphicData source,
            GraphicData clone,
            HashSet<GraphicData> visited)
        {
            if (source == null || clone == null || !visited.Add(source))
                return;

            Graphic sourceGraphic = source.Graphic;
            GraphicDataCachedGraphic?.SetValue(clone, sourceGraphic);

            if (source.attachments == null || clone.attachments == null)
                return;

            int count = Math.Min(source.attachments.Count, clone.attachments.Count);
            for (int i = 0; i < count; i++)
            {
                ShareAttachedGraphicCaches(source.attachments[i], clone.attachments[i], visited);
            }
        }

        private static RecipeMakerProperties CloneRecipeMaker(RecipeMakerProperties source)
        {
            if (source == null)
                return null;

            var clone = (RecipeMakerProperties)MemberwiseCloneMethod.Invoke(source, null);
            clone.recipeUsers = source.recipeUsers == null
                ? null : new List<ThingDef>(source.recipeUsers);

            if (source.defaultIngredientFilter != null)
            {
                clone.defaultIngredientFilter = new ThingFilter();
                clone.defaultIngredientFilter.CopyAllowancesFrom(source.defaultIngredientFilter);
            }
            return clone;
        }

        private static CostListForDifficulty CloneCostListForDifficulty(CostListForDifficulty source)
        {
            if (source == null)
                return null;

            var clone = (CostListForDifficulty)MemberwiseCloneMethod.Invoke(source, null);
            clone.costList = CloneCostList(source.costList);
            return clone;
        }

        private static List<Tool> CloneTools(List<Tool> source)
        {
            if (source == null)
                return null;

            var result = new List<Tool>();
            foreach (Tool tool in source)
            {
                if (tool == null)
                {
                    result.Add(null);
                    continue;
                }

                Tool copy = (Tool)MemberwiseCloneMethod.Invoke(tool, null);
                copy.capacities = tool.capacities == null
                    ? new List<ToolCapacityDef>() : new List<ToolCapacityDef>(tool.capacities);
                copy.extraMeleeDamages = tool.extraMeleeDamages == null
                    ? null : new List<ExtraDamage>(tool.extraMeleeDamages);
                result.Add(copy);
            }
            return result;
        }

        private static void CloneVerbProperties(ThingDef source, ThingDef clone)
        {
            if (ThingDefVerbsField == null)
                throw new MissingFieldException(typeof(ThingDef).FullName, "verbs");

            List<VerbProperties> sourceVerbs =
                ThingDefVerbsField.GetValue(source) as List<VerbProperties>;
            ThingDefVerbsField.SetValue(clone,
                sourceVerbs == null ? null : CloneVerbs(sourceVerbs));
        }

        private static List<VerbProperties> CloneVerbs(List<VerbProperties> source)
        {
            if (source == null)
                return null;

            var result = new List<VerbProperties>();
            foreach (VerbProperties verb in source)
            {
                if (verb == null)
                {
                    result.Add(null);
                    continue;
                }

                VerbProperties copy = (VerbProperties)MemberwiseCloneMethod.Invoke(verb, null);
                copy.layerWhitelist = verb.layerWhitelist == null
                    ? null : new List<PlanetLayerDef>(verb.layerWhitelist);
                copy.layerBlacklist = verb.layerBlacklist == null
                    ? null : new List<PlanetLayerDef>(verb.layerBlacklist);
                result.Add(copy);
            }
            return result;
        }

        private static List<string> CloneStrings(List<string> source)
        {
            return source == null ? new List<string>() : new List<string>(source);
        }

        private static List<StatModifier> CloneStatModifiers(List<StatModifier> source)
        {
            if (source == null)
                return new List<StatModifier>();

            return source.Select(x => x == null ? null : new StatModifier
            {
                stat = x.stat,
                value = x.value
            }).ToList();
        }

        private static List<ThingDefCountClass> CloneCostList(List<ThingDefCountClass> source)
        {
            if (source == null)
                return null;

            return source.Select(x => x == null ? null
                : new ThingDefCountClass(x.thingDef, x.count) { stuff = x.stuff }).ToList();
        }

        private static void RecordMissingDefReference(
            RuntimeApplyResult result,
            string defType,
            string defName,
            string ownerDefName)
        {
            if (result != null)
                result.MissingDefReferences++;

            Log.Warning("[Lilly Equipment Def Preset Creator] " + defType + "를 찾을 수 없어 이번 적용에서 건너뜁니다. "
                + "저장된 설정값은 삭제하지 않습니다: " + defName
                + (string.IsNullOrWhiteSpace(ownerDefName) ? "" : " / 대상: " + ownerDefName));
        }

        private static List<string> GetMissingStatDefNames(EquipmentDefPreset preset)
        {
            return (preset.StatBases ?? new List<EquipmentStatOverride>())
                .Concat(preset.StatFactors ?? new List<EquipmentStatOverride>())
                .Concat(preset.StatOffsets ?? new List<EquipmentStatOverride>())
                .Where(entry => entry != null && entry.Mode != EquipmentStatMode.KeepOriginal
                    && !string.IsNullOrWhiteSpace(entry.StatDefName))
                .Select(entry => entry.StatDefName)
                .Distinct(StringComparer.Ordinal)
                .Where(name => DefDatabase<StatDef>.GetNamedSilentFail(name) == null)
                .ToList();
        }

        private static void ApplyCommonSettings(
            ThingDef clone,
            EquipmentDefPreset preset,
            RuntimeApplyResult result)
        {
            if (preset.OverrideStackLimit)
                clone.stackLimit = Math.Max(1, preset.StackLimit);

            List<string> missingStats = GetMissingStatDefNames(preset);
            if (preset.ClearOriginalStats && missingStats.Count == 0)
            {
                int removedBaseCount = clone.statBases?.Count ?? 0;
                int removedOffsetCount = clone.equippedStatOffsets?.Count ?? 0;
                if (clone.statBases == null)
                    clone.statBases = new List<StatModifier>();
                else
                    clone.statBases.Clear();
                if (clone.equippedStatOffsets == null)
                    clone.equippedStatOffsets = new List<StatModifier>();
                else
                    clone.equippedStatOffsets.Clear();

                EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 원본 스탯 초기화: "
                    + clone.defName + " / Base " + removedBaseCount
                    + " / Offset " + removedOffsetCount
                    + " / 체크된 Base·Factor·Offset만 적용합니다.");
            }
            else if (preset.ClearOriginalStats && missingStats.Count > 0)
            {
                Log.Warning("[Lilly Equipment Def Preset Creator] 누락된 StatDef가 있어 원본 스탯을 초기화하지 않습니다. "
                    + "사용 가능한 설정만 적용하고 원본 스탯은 유지합니다: "
                    + clone.defName + " / " + string.Join(", ", missingStats));
            }

            ApplyStatRemovals(clone.statBases, preset.StatBases, result, clone.defName);
            ApplyStatOverrides(clone.statBases, preset.StatBases, result, clone.defName);
            ApplyStatRemovals(clone.equippedStatOffsets, preset.StatOffsets, result, clone.defName);
            ApplyStatOverrides(clone.equippedStatOffsets, preset.StatOffsets, result, clone.defName);

            if (clone.tradeTags == null)
                clone.tradeTags = new List<string>();
            if (preset.ReplaceTradeTags)
                clone.tradeTags = CloneStrings(preset.TradeTags);
            else
                AddUnique(clone.tradeTags, preset.TradeTags);

            var factors = new List<StatModifier>();
            if (!preset.ClearOriginalStats && clone.modExtensions != null)
            {
                foreach (EquipmentStatFactorsExtension originalExtension in
                    clone.modExtensions.OfType<EquipmentStatFactorsExtension>())
                {
                    foreach (StatModifier originalFactor in originalExtension.statFactors ?? new List<StatModifier>())
                    {
                        if (originalFactor != null)
                        {
                            factors.Add(new StatModifier
                            {
                                stat = originalFactor.stat,
                                value = originalFactor.value
                            });
                        }
                    }
                }
            }

            clone.modExtensions ??= new List<DefModExtension>();
            clone.modExtensions.RemoveAll(x => x is EquipmentStatFactorsExtension);

            foreach (EquipmentStatOverride entry in (preset.StatFactors ?? new List<EquipmentStatOverride>())
                .Where(x => x != null && x.Mode != EquipmentStatMode.KeepOriginal
                    && !string.IsNullOrWhiteSpace(x.StatDefName)))
            {
                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName);
                if (stat == null)
                {
                    RecordMissingDefReference(result, "StatDef", entry.StatDefName, clone.defName);
                    continue;
                }

                factors.RemoveAll(modifier => modifier != null && modifier.stat == stat);
                if (entry.Mode == EquipmentStatMode.SetValue)
                    factors.Add(new StatModifier { stat = stat, value = entry.Value });
            }

            if (factors.Count > 0)
                clone.modExtensions.Add(new EquipmentStatFactorsExtension { statFactors = factors });
        }

        private static void ApplyStatRemovals(
            List<StatModifier> target,
            List<EquipmentStatOverride> entries,
            RuntimeApplyResult result,
            string ownerDefName)
        {
            if (target == null)
                return;

            foreach (EquipmentStatOverride entry in (entries ?? new List<EquipmentStatOverride>())
                .Where(x => x != null && x.Mode == EquipmentStatMode.RemoveOriginal
                    && !string.IsNullOrWhiteSpace(x.StatDefName)))
            {
                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName);
                if (stat == null)
                {
                    RecordMissingDefReference(result, "StatDef", entry.StatDefName, ownerDefName);
                    continue;
                }

                target.RemoveAll(modifier => modifier != null && modifier.stat == stat);
            }
        }

        private static void ApplyStatOverrides(
            List<StatModifier> target,
            List<EquipmentStatOverride> entries,
            RuntimeApplyResult result,
            string ownerDefName)
        {
            if (target == null)
                return;

            foreach (EquipmentStatOverride entry in (entries ?? new List<EquipmentStatOverride>())
                .Where(x => x != null && x.Mode == EquipmentStatMode.SetValue
                    && !string.IsNullOrWhiteSpace(x.StatDefName)))
            {
                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName);
                if (stat == null)
                {
                    RecordMissingDefReference(result, "StatDef", entry.StatDefName, ownerDefName);
                    continue;
                }

                StatModifier existing = target.FirstOrDefault(x => x != null && x.stat == stat);
                if (existing != null)
                    existing.value = entry.Value;
                else
                    target.Add(new StatModifier { stat = stat, value = entry.Value });
            }
        }

        private static void ApplyApparelSettings(
            ThingDef clone,
            EquipmentDefPreset preset,
            RuntimeApplyResult result)
        {
            if (clone?.apparel == null)
                return;

            RepairMissingApparelDefReferences(clone);

            if (preset.ReplaceApparelTags)
                clone.apparel.tags = CloneStrings(preset.ApparelTags);

            if (preset.ReplaceBodyPartGroups)
            {
                List<string> requestedGroups = (preset.BodyPartGroupDefNames ?? new List<string>())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal).ToList();
                var resolvedGroups = new List<BodyPartGroupDef>();

                foreach (string defName in requestedGroups)
                {
                    BodyPartGroupDef group = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail(defName);
                    if (group == null)
                        RecordMissingDefReference(result, "BodyPartGroupDef", defName, clone.defName);
                    else if (!resolvedGroups.Contains(group))
                        resolvedGroups.Add(group);
                }

                if (resolvedGroups.Count > 0 || requestedGroups.Count == 0)
                    clone.apparel.bodyPartGroups = resolvedGroups;
                else
                    Log.Warning("[Lilly Equipment Def Preset Creator] 유효한 BodyPartGroupDef가 없어 원본 신체 부위 그룹을 유지합니다: "
                        + clone.defName);
            }

            if (preset.ReplaceApparelLayers)
            {
                List<string> requestedNames = (preset.ApparelLayerDefNames ?? new List<string>())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal).ToList();
                var resolvedLayers = new List<ApparelLayerDef>();
                var unresolvedNames = new List<string>();

                foreach (string defName in requestedNames)
                {
                    ApparelLayerDef layer = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(defName);
                    if (layer == null)
                    {
                        unresolvedNames.Add(defName);
                        RecordMissingDefReference(result, "ApparelLayerDef", defName, clone.defName);
                    }
                    else if (!resolvedLayers.Contains(layer))
                        resolvedLayers.Add(layer);
                }

                if (unresolvedNames.Count > 0)
                {
                    Log.Warning("[Lilly Equipment Def Preset Creator] 등록되지 않은 ApparelLayerDefName을 무시합니다: "
                        + clone.defName + " / " + string.Join(", ", unresolvedNames));
                }

                if (resolvedLayers.Count > 0)
                {
                    clone.apparel.layers = resolvedLayers;
                }
                else
                {
                    // Apparel with an empty layers list triggers RimWorld's missing-last-layer
                    // error. Invalid/empty overrides must not erase a valid source layer list.
                    Log.Warning("[Lilly Equipment Def Preset Creator] 유효한 ApparelLayerDef가 없어 원본 장착 레이어를 유지합니다: "
                        + clone.defName + " / 원본 레이어: "
                        + string.Join(", ", (clone.apparel.layers ?? new List<ApparelLayerDef>())
                            .Where(layer => layer != null).Select(layer => layer.defName)));
                }
            }

            ApplyManualApparelLayerDrawOrder(clone, preset);

            if (ApparelInterferenceCache != null)
                ApparelInterferenceCache.SetValue(clone.apparel, null);
            clone.apparel.PostLoadSpecial(clone);
        }

        private static void RepairMissingApparelDefReferences(ThingDef clone)
        {
            ApparelProperties properties = clone?.apparel;
            if (properties == null)
                return;

            string defName = clone.defName ?? "(unknown)";

            if (properties.bodyPartGroups == null)
            {
                properties.bodyPartGroups = new List<BodyPartGroupDef>();
                WarnMissingApparelReferenceOnce(defName, "BodyPartGroupDef list was null and was reset");
            }
            else
            {
                int removedGroups = properties.bodyPartGroups.RemoveAll(group => group == null);
                if (removedGroups > 0)
                    WarnMissingApparelReferenceOnce(defName,
                        removedGroups + " unresolved BodyPartGroupDef reference(s) were removed");
            }

            if (properties.layers == null)
            {
                properties.layers = new List<ApparelLayerDef>();
                WarnMissingApparelReferenceOnce(defName, "ApparelLayerDef list was null and was reset");
            }
            else
            {
                int removedLayers = properties.layers.RemoveAll(layer => layer == null);
                if (removedLayers > 0)
                    WarnMissingApparelReferenceOnce(defName,
                        removedLayers + " unresolved ApparelLayerDef reference(s) were removed");
            }
        }

        private static void WarnMissingApparelReferenceOnce(string defName, string detail)
        {
            string key = defName + "|" + detail;
            if (!WarnedMissingApparelReferences.Add(key))
                return;

            Log.Warning("[Lilly Equipment Def Preset Creator] 복제 의류 Def '" + defName
                + "'에서 사용할 수 없는 참조를 정리했습니다: " + detail
                + ". 다른 모드의 업데이트·삭제로 Def가 사라졌을 수 있으며, 원본 Def를 임의로 재생성하지 않습니다.");
        }

        private static ApparelLayerDef GetLastValidApparelLayer(ApparelProperties properties)
        {
            List<ApparelLayerDef> layers = properties?.layers;
            if (layers != null)
            {
                for (int i = layers.Count - 1; i >= 0; i--)
                {
                    if (layers[i] != null)
                        return layers[i];
                }
            }

            // Match RimWorld's LastLayer fallback without dereferencing a missing DefOf.
            return ApparelLayerDefOf.Belt;
        }

        private static void ApplyManualApparelLayerDrawOrder(
            ThingDef clone,
            EquipmentDefPreset preset)
        {
            if (clone == null || preset == null)
                return;
            if (clone.modExtensions == null)
                clone.modExtensions = new List<DefModExtension>();

            clone.modExtensions.RemoveAll(extension =>
                extension is EquipmentApparelLayerDrawOrderExtension);

            if (clone.apparel == null || !preset.ReplaceApparelLayers)
                return;

            ApparelLayerDef lastLayer = GetLastValidApparelLayer(clone.apparel);
            if (lastLayer == null
                || !(preset.ApparelLayerDefNames ?? new List<string>()).Contains(lastLayer.defName))
                return;

            EquipmentApparelLayerDrawOrderOverride priority =
                (preset.ManualApparelLayerDrawOrderOverrides
                    ?? new List<EquipmentApparelLayerDrawOrderOverride>())
                .LastOrDefault(entry => entry != null
                    && string.Equals(entry.ApparelLayerDefName, lastLayer.defName, StringComparison.Ordinal));
            if (priority == null)
                return;

            clone.modExtensions.Add(new EquipmentApparelLayerDrawOrderExtension
            {
                ApparelLayerDefName = lastLayer.defName,
                DrawOrder = priority.DrawOrder
            });
        }

        private static void ApplyWeaponSettings(ThingDef clone, EquipmentDefPreset preset)
        {
            if (clone.tools != null)
            {
                foreach (Tool tool in clone.tools.Where(x => x != null))
                {
                    if (preset.OverrideMeleePower)
                        tool.power = preset.MeleePower;
                    if (preset.OverrideMeleeArmorPenetration)
                        tool.armorPenetration = preset.MeleeArmorPenetration;
                    if (preset.OverrideMeleeCooldown)
                        tool.cooldownTime = preset.MeleeCooldown;
                }
            }

            // ThingDef.Verbs is the public RimWorld 1.7 accessor.
            foreach (VerbProperties verb in clone.Verbs.Where(x => x != null && !x.IsMeleeAttack))
            {
                if (preset.OverrideRangedRange)
                    verb.range = Math.Max(0f, preset.RangedRange);
                if (preset.OverrideBurstShotCount)
                    verb.burstShotCount = Math.Max(1, preset.BurstShotCount);
                if (preset.OverrideRangedWarmup)
                    verb.warmupTime = Math.Max(0f, preset.RangedWarmup);
                if (preset.OverrideRangedCooldown)
                    verb.defaultCooldownTime = Math.Max(0f, preset.RangedCooldown);
            }
        }

        private static void ApplyPresetCategoryAndCraftingSettings(
            ThingDef clone,
            EquipmentDefPreset preset,
            RuntimeApplyResult result)
        {
            if (preset.UseLillyEquipmentPresetCategory)
            {
                // Keep the legacy apparel category DefName for existing storage filters.
                // Weapons use a separate category so they remain under the vanilla Weapons branch.
                string ownCategoryDefName = clone.IsApparel
                    ? "Lilly_EquipmentPresetCategory"
                    : clone.IsWeapon ? "Lilly_EquipmentPresetWeaponCategory" : null;
                ThingCategoryDef ownCategory = ownCategoryDefName == null
                    ? null
                    : DefDatabase<ThingCategoryDef>.GetNamedSilentFail(ownCategoryDefName);
                if (ownCategory != null)
                {
                    clone.thingCategories = new List<ThingCategoryDef> { ownCategory };
                }
                else
                {
                    Log.Error("[Lilly Equipment Def Preset Creator] 유형별 자체 ThingCategoryDef를 찾지 못했습니다: "
                        + (ownCategoryDefName ?? "Apparel/Weapon") + " (" + clone.defName
                        + "). 원본 카테고리를 유지합니다.");
                }
            }
            else if (preset.OverrideThingCategories)
            {
                List<string> requestedCategories = (preset.ThingCategoryDefNames ?? new List<string>())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal).ToList();
                var categories = new List<ThingCategoryDef>();
                foreach (string defName in requestedCategories)
                {
                    ThingCategoryDef category = DefDatabase<ThingCategoryDef>.GetNamedSilentFail(defName);
                    if (category == null)
                    {
                        RecordMissingDefReference(result, "ThingCategoryDef", defName, clone.defName);
                        continue;
                    }
                    if (!categories.Contains(category))
                        categories.Add(category);
                }

                if (categories.Count > 0 || requestedCategories.Count == 0)
                    clone.thingCategories = categories;
                else
                    Log.Warning("[Lilly Equipment Def Preset Creator] 유효한 ThingCategoryDef가 없어 원본 카테고리를 유지합니다: "
                        + clone.defName);
            }

            if (preset.OverrideCraftingCosts)
            {
                var customCosts = new List<ThingDefCountClass>();
                foreach (EquipmentCraftingCost entry in preset.CraftingCosts ?? new List<EquipmentCraftingCost>())
                {
                    if (entry == null || entry.Count <= 0 || string.IsNullOrWhiteSpace(entry.ThingDefName))
                        continue;
                    ThingDef material = DefDatabase<ThingDef>.GetNamedSilentFail(entry.ThingDefName);
                    if (material == null)
                    {
                        RecordMissingDefReference(result, "제작 재료 ThingDef", entry.ThingDefName, clone.defName);
                        continue;
                    }
                    customCosts.Add(new ThingDefCountClass(material, entry.Count));
                }

                if (preset.CraftingCosts != null && preset.CraftingCosts.Count > 0 && customCosts.Count == 0)
                {
                    Log.Warning("[Lilly Equipment Def Preset Creator] 유효한 제작 재료가 없어 원본 비용을 유지합니다: "
                        + clone.defName);
                }
                else
                {
                    clone.costList = customCosts;
                    clone.costListForDifficulty = null;
                }
            }

            if (preset.OverrideRecipeWorkAmount && clone.recipeMaker != null)
                clone.recipeMaker.workAmount = Math.Max(1, preset.RecipeWorkAmount);

            if (preset.OverrideCostStuffCount)
            {
                int count = Math.Max(0, preset.CostStuffCount);
                clone.costStuffCount = count;
                if (clone.costListForDifficulty != null)
                    clone.costListForDifficulty.costStuffCount = count;
            }

            if (preset.OverrideStuffCategories)
            {
                var categories = new List<StuffCategoryDef>();
                foreach (string defName in preset.StuffCategoryDefNames ?? Enumerable.Empty<string>())
                {
                    StuffCategoryDef category = DefDatabase<StuffCategoryDef>.GetNamedSilentFail(defName);
                    if (category == null)
                    {
                        RecordMissingDefReference(result, "StuffCategoryDef", defName, clone.defName);
                        continue;
                    }
                    if (!categories.Contains(category))
                        categories.Add(category);
                }

                if (preset.StuffCategoryDefNames != null
                    && preset.StuffCategoryDefNames.Count > 0 && categories.Count == 0)
                {
                    Log.Warning("[Lilly Equipment Def Preset Creator] 유효한 Stuff 카테고리가 없어 원본 목록을 유지합니다: "
                        + clone.defName);
                }
                else
                {
                    clone.stuffCategories = categories;
                    clone.stuffCategorySummary = null;
                }
            }

            // A zero stuff count means the product is not made from Stuff at all.
            // BuildableDef.MadeFromStuff is determined by stuffCategories, not CostStuffCount.
            if (preset.OverrideCostStuffCount && preset.CostStuffCount == 0)
            {
                clone.stuffCategories = new List<StuffCategoryDef>();
                clone.stuffCategorySummary = null;
            }

            switch (preset.RecipeUserMode)
            {
                case EquipmentRecipeUserMode.None:
                    clone.recipeMaker = null;
                    break;

                case EquipmentRecipeUserMode.Add:
                case EquipmentRecipeUserMode.Replace:
                    if (clone.recipeMaker == null)
                    {
                        // Worktable selection for standalone RecipeDefs is applied later,
                        // directly to the generated RecipeDef.recipeUsers list.
                        break;
                    }

                    var selectedWorkTables = ResolveSelectedWorkTables(
                        preset.RecipeUserDefNames, clone.defName, result);

                    if (preset.RecipeUserMode == EquipmentRecipeUserMode.Replace)
                    {
                        bool hasSavedWorktableNames = (preset.RecipeUserDefNames ?? new List<string>())
                            .Any(name => !string.IsNullOrWhiteSpace(name));
                        if (selectedWorkTables.Count > 0 || !hasSavedWorktableNames)
                            clone.recipeMaker.recipeUsers = selectedWorkTables;
                        else
                            Log.Warning("[Lilly Equipment Def Preset Creator] 선택한 제작대 Def가 모두 없어 원본 제작대 목록을 유지합니다: "
                                + clone.defName);
                    }
                    else
                    {
                        if (clone.recipeMaker.recipeUsers == null)
                            clone.recipeMaker.recipeUsers = new List<ThingDef>();
                        foreach (ThingDef workTable in selectedWorkTables)
                            if (!clone.recipeMaker.recipeUsers.Contains(workTable))
                                clone.recipeMaker.recipeUsers.Add(workTable);
                    }
                    break;
            }
        }

        private static List<ThingDef> ResolveSelectedWorkTables(
            IEnumerable<string> defNames,
            string ownerDefName,
            RuntimeApplyResult result)
        {
            var selectedWorkTables = new List<ThingDef>();
            foreach (string defName in defNames ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(defName))
                    continue;

                ThingDef workTable = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (workTable == null)
                {
                    RecordMissingDefReference(result, "제작대 ThingDef", defName, ownerDefName);
                    continue;
                }

                if (!workTable.IsWorkTable)
                {
                    Log.Warning("[Lilly Equipment Def Preset Creator] 저장된 제작대 항목이 현재 작업대 Def가 아닙니다. "
                        + "설정값은 유지하고 이번 적용에서 제외합니다: " + defName
                        + " / 대상: " + ownerDefName);
                    if (result != null)
                        result.MissingDefReferences++;
                    continue;
                }

                if (!selectedWorkTables.Contains(workTable))
                    selectedWorkTables.Add(workTable);
            }

            return selectedWorkTables;
        }

        private static void AddUnique(List<string> target, IEnumerable<string> values)
        {
            if (target == null || values == null)
                return;

            var seen = new HashSet<string>(
                target.Where(x => !string.IsNullOrWhiteSpace(x)), StringComparer.Ordinal);
            foreach (string value in values)
            {
                if (!string.IsNullOrWhiteSpace(value) && seen.Add(value.Trim()))
                    target.Add(value.Trim());
            }
        }

        private static void RefreshThingCategoryCaches(List<ThingDef> generatedDefs)
        {
            if (generatedDefs == null || generatedDefs.Count == 0)
                return;

            var updatedSet = new HashSet<ThingDef>(generatedDefs.Where(def => def != null));
            var affectedCategories = new HashSet<ThingCategoryDef>();

            // Remove old memberships first so changing a preset's category is reflected immediately.
            foreach (ThingCategoryDef category in DefDatabase<ThingCategoryDef>.AllDefsListForReading)
            {
                if (category?.childThingDefs == null)
                    continue;

                bool changed = category.childThingDefs.RemoveAll(def => updatedSet.Contains(def)) > 0;
                if (changed)
                    affectedCategories.Add(category);
            }

            foreach (ThingDef generated in generatedDefs)
            {
                if (generated?.thingCategories == null)
                    continue;

                foreach (ThingCategoryDef category in generated.thingCategories)
                {
                    if (category == null)
                        continue;

                    if (category.childThingDefs == null)
                        category.childThingDefs = new List<ThingDef>();
                    if (!category.childThingDefs.Contains(generated))
                        category.childThingDefs.Add(generated);

                    for (ThingCategoryDef current = category; current != null; current = current.parent)
                        affectedCategories.Add(current);
                }
            }

            foreach (ThingCategoryDef category in affectedCategories)
                category.ResolveReferences();

            StorageSettings.ResetStaticData();
        }

        private static void GenerateRecipeDefs(
            List<GeneratedEquipmentEntry> generatedEntries,
            bool updateExisting,
            ModContentPack content,
            RuntimeApplyResult result,
            HashSet<string> temporarilyUnavailableCloneNames)
        {
            generatedEntries ??= new List<GeneratedEquipmentEntry>();
            var generatedSet = new HashSet<ThingDef>(
                generatedEntries.Where(entry => entry?.Clone != null).Select(entry => entry.Clone));

            // Snapshot source recipes before registering/updating generated recipes.
            List<RecipeDef> sourceRecipes = DefDatabase<RecipeDef>.AllDefsListForReading
                .Where(recipe => recipe != null).ToList();
            var usedRecipeHashes = new HashSet<ushort>(sourceRecipes.Select(recipe => recipe.shortHash));
            var activeRecipeNames = new HashSet<string>(StringComparer.Ordinal);

            // Build/update implied recipes from the currently selected generated ThingDefs.
            foreach (RecipeDef candidate in RecipeDefGenerator.ImpliedRecipeDefs())
            {
                if (candidate == null || candidate.products == null
                    || !candidate.products.Any(product => product != null && generatedSet.Contains(product.thingDef)))
                    continue;

                try
                {
                    RecipeDef registered = RegisterOrUpdateRecipeDef(
                        candidate, updateExisting, content, usedRecipeHashes, result);
                    if (registered != null)
                    {
                        activeRecipeNames.Add(registered.defName);
                        EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] implied 레시피 반영: "
                            + registered.defName + " / 작업대: "
                            + FormatRecipeUsers(registered.recipeUsers));
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("[Lilly Equipment Def Preset Creator] implied 레시피 갱신 실패: "
                        + candidate.defName + "\\n" + ex);
                }
            }

            // Explicit RecipeDefs (without a ThingDef.recipeMaker) are cloned and updated separately.
            foreach (GeneratedEquipmentEntry entry in generatedEntries)
            {
                GenerateExplicitRecipeDefs(
                    entry, sourceRecipes, usedRecipeHashes, updateExisting,
                    content, result, activeRecipeNames);
            }

            // DefDatabase removal is unsafe during play. Old generated recipes are detached from
            // worktables; complete Def removal happens naturally after the next game restart.
            if (updateExisting)
                DisableStaleGeneratedRecipes(
                    content, activeRecipeNames, temporarilyUnavailableCloneNames, result);

            DefDatabase<RecipeDef>.InitializeShortHashDictionary();
            RefreshWorktableRecipeCaches();

            if (generatedEntries.Any(entry => entry?.Clone?.recipeMaker != null)
                && result.RecipeDefsCreated == 0 && result.RecipeDefsUpdated == 0)
            {
                Log.Warning("[Lilly Equipment Def Preset Creator] 복제 장비에 recipeMaker가 있지만 "
                    + "등록/갱신된 레시피가 없습니다. 원본 연결과 제작대 설정을 확인하세요.");
            }
        }

        private static RecipeDef RegisterOrUpdateRecipeDef(
            RecipeDef candidate,
            bool updateExisting,
            ModContentPack content,
            HashSet<ushort> usedRecipeHashes,
            RuntimeApplyResult result)
        {
            if (candidate == null)
                return null;

            candidate.modContentPack = content;
            candidate.generated = true;
            RecipeDef existing = DefDatabase<RecipeDef>.GetNamedSilentFail(candidate.defName);
            if (existing != null)
            {
                if (!updateExisting || !existing.generated || existing.modContentPack != content)
                {
                    Log.Warning("[Lilly Equipment Def Preset Creator] 같은 이름의 레시피가 있지만 "
                        + "이 모드에서 생성한 레시피가 아니므로 갱신하지 않습니다: " + candidate.defName);
                    return null;
                }

                CopyPublicDefFields(candidate, existing);
                existing.ClearCachedData();
                if (RecipeDefUiIconThing != null)
                    RecipeDefUiIconThing.SetValue(existing, RecipeDefUiIconThing.GetValue(candidate));
                existing.ResolveReferences();
                existing.PostSetIndices();
                ResetRecipeCaches(existing);
                result.RecipeDefsUpdated++;
                return existing;
            }

            candidate.shortHash = CreateUniqueShortHash(candidate.defName, usedRecipeHashes);
            DefGenerator.AddImpliedDef<RecipeDef>(candidate);
            candidate.ResolveReferences();
            candidate.PostSetIndices();
            ResetRecipeCaches(candidate);
            result.RecipeDefsCreated++;
            return candidate;
        }

        private static void ResetRecipeCaches(RecipeDef recipe)
        {
            if (recipe == null)
                return;

            RecipePremultipliedSmallIngredients?.SetValue(recipe, null);
            RecipeDefWorkerCache?.SetValue(recipe, null);
            RecipeDefWorkerCounterCache?.SetValue(recipe, null);
            RecipeDefIngredientValueGetterCache?.SetValue(recipe, null);
            RecipeDefCachedIcon?.SetValue(recipe, null);
            RecipeDefResolvedCachedIcon?.SetValue(recipe, false);
            RecipeDefSurgeryCache?.SetValue(recipe, null);
        }

        private static string FormatRecipeUsers(List<ThingDef> users)
        {
            return users == null || users.Count == 0
                ? "(작업대 지정 없음)"
                : string.Join(", ", users.Where(user => user != null).Select(user => user.defName));
        }

        private static void RefreshWorktableRecipeCaches()
        {
            if (ThingDefAllRecipesCache == null)
                return;

            foreach (ThingDef workTable in DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.IsWorkTable))
            {
                ThingDefAllRecipesCache.SetValue(workTable, null);
            }
        }

        private static void DisableStaleGeneratedRecipes(
            ModContentPack content,
            HashSet<string> activeRecipeNames,
            HashSet<string> temporarilyUnavailableCloneNames,
            RuntimeApplyResult result)
        {
            foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
            {
                if (recipe == null || !recipe.generated || recipe.modContentPack != content
                    || recipe.products == null
                    || !recipe.products.Any(product => product?.thingDef != null
                        && product.thingDef.generated && product.thingDef.modContentPack == content)
                    || recipe.products.Any(product => product?.thingDef != null
                        && temporarilyUnavailableCloneNames != null
                        && temporarilyUnavailableCloneNames.Contains(product.thingDef.defName))
                    || activeRecipeNames.Contains(recipe.defName))
                {
                    continue;
                }

                if (recipe.recipeUsers != null && recipe.recipeUsers.Count > 0)
                {
                    recipe.recipeUsers = new List<ThingDef>();
                    recipe.ClearCachedData();
                    recipe.ResolveReferences();
                    ResetRecipeCaches(recipe);
                    result.RecipeDefsDisabled++;
                    EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 오래된 복제 레시피를 작업대에서 비활성화: "
                        + recipe.defName);
                }
            }
        }

        private static void GenerateExplicitRecipeDefs(
            GeneratedEquipmentEntry entry,
            List<RecipeDef> sourceRecipes,
            HashSet<ushort> usedRecipeHashes,
            bool updateExisting,
            ModContentPack content,
            RuntimeApplyResult result,
            HashSet<string> activeRecipeNames)
        {
            if (entry?.Source == null || entry.Clone == null || entry.Preset == null
                || entry.Preset.RecipeUserMode == EquipmentRecipeUserMode.None)
                return;

            List<RecipeDef> matchingRecipes = sourceRecipes
                .Where(recipe => recipe != null && recipe.products != null
                    && recipe.products.Any(product => product != null && product.thingDef == entry.Source))
                .ToList();

            if (entry.Clone.recipeMaker == null)
            {
                EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 독립 RecipeDef 확인: "
                    + entry.Source.defName + " / " + matchingRecipes.Count
                    + "개. 지정 제작대는 복제 RecipeDef에 직접 연결합니다.");
            }

            foreach (RecipeDef sourceRecipe in matchingRecipes)
            {
                // Implied recipes have already been generated from the cloned ThingDef.recipeMaker.
                if (entry.Source.recipeMaker != null && IsImpliedRecipeFor(sourceRecipe, entry.Source))
                    continue;

                string generatedRecipeName = SanitizeDefName(
                    "Lilly_CloneRecipe_" + sourceRecipe.defName + "_" + entry.Clone.defName);

                try
                {
                    RecipeDef candidate = CloneExplicitRecipeDef(
                        sourceRecipe, entry.Source, entry.Clone, entry.Preset, generatedRecipeName, result);
                    RecipeDef registered = RegisterOrUpdateRecipeDef(
                        candidate, updateExisting, content, usedRecipeHashes, result);
                    if (registered != null)
                    {
                        activeRecipeNames.Add(registered.defName);
                        EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 별도 레시피 반영: "
                            + sourceRecipe.defName + " -> " + registered.defName
                            + " / 작업대: " + FormatRecipeUsers(registered.recipeUsers));
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("[Lilly Equipment Def Preset Creator] 별도 레시피 복제/갱신 실패: "
                        + sourceRecipe.defName + " -> " + generatedRecipeName + "\\n" + ex);
                }
            }

            if (entry.Clone.recipeMaker == null && matchingRecipes.Count == 0
                && (entry.Preset.RecipeUserMode == EquipmentRecipeUserMode.Add
                    || entry.Preset.RecipeUserMode == EquipmentRecipeUserMode.Replace))
            {
                GenerateFallbackRecipeDef(
                    entry, usedRecipeHashes, updateExisting, content, result, activeRecipeNames);
            }
        }

        private static void GenerateFallbackRecipeDef(
            GeneratedEquipmentEntry entry,
            HashSet<ushort> usedRecipeHashes,
            bool updateExisting,
            ModContentPack content,
            RuntimeApplyResult result,
            HashSet<string> activeRecipeNames)
        {
            var selectedWorkTables = ResolveSelectedWorkTables(
                entry.Preset.RecipeUserDefNames, entry.Clone?.defName, result);

            if (selectedWorkTables.Count == 0)
            {
                Log.Warning("[Lilly Equipment Def Preset Creator] 원본 레시피가 없어 기본 레시피를 만들 수 없습니다. "
                    + "유효한 제작대를 선택하세요: " + entry.Source.defName);
                return;
            }

            ThingDef clone = entry.Clone;
            int workAmount = entry.Preset.OverrideRecipeWorkAmount
                ? Math.Max(1, entry.Preset.RecipeWorkAmount)
                : -1;

            clone.recipeMaker = new RecipeMakerProperties
            {
                productCount = 1,
                targetCountAdjustment = 1,
                workAmount = workAmount,
                workSkill = SkillDefOf.Crafting,
                requiredGiverWorkType = WorkTypeDefOf.Crafting,
                useIngredientsForColor = true,
                recipeUsers = selectedWorkTables
            };

            string expectedRecipeName = "Make_" + clone.defName;
            RecipeDef candidate = RecipeDefGenerator.ImpliedRecipeDefs()
                .FirstOrDefault(recipe => recipe != null
                    && recipe.defName == expectedRecipeName
                    && recipe.products != null
                    && recipe.products.Any(product => product != null && product.thingDef == clone));

            if (candidate == null)
            {
                clone.recipeMaker = null;
                Log.Error("[Lilly Equipment Def Preset Creator] 복제 장비의 기본 RecipeDef 생성에 실패했습니다: "
                    + clone.defName);
                return;
            }

            try
            {
                RecipeDef registered = RegisterOrUpdateRecipeDef(
                    candidate, updateExisting, content, usedRecipeHashes, result);
                if (registered != null)
                {
                    activeRecipeNames.Add(registered.defName);
                    EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 기본 제작 레시피 반영: "
                        + clone.defName + " -> " + registered.defName
                        + " / 작업대: " + FormatRecipeUsers(registered.recipeUsers)
                        + " / 재료: " + registered.ingredients.Count);
                }
            }
            catch (Exception ex)
            {
                clone.recipeMaker = null;
                Log.Error("[Lilly Equipment Def Preset Creator] 기본 제작 레시피 등록/갱신 실패: "
                    + candidate.defName + "\\n" + ex);
            }
        }

        private static bool IsImpliedRecipeFor(RecipeDef recipe, ThingDef source)
        {
            if (recipe == null || source == null)
                return false;

            string prefix = "Make_" + source.defName;
            return string.Equals(recipe.defName, prefix, StringComparison.Ordinal)
                || recipe.defName.StartsWith(prefix + "Bulk", StringComparison.Ordinal);
        }

        private static RecipeDef CloneExplicitRecipeDef(
            RecipeDef sourceRecipe,
            ThingDef sourceProduct,
            ThingDef generatedProduct,
            EquipmentDefPreset preset,
            string generatedRecipeName,
            RuntimeApplyResult result)
        {
            var clone = (RecipeDef)MemberwiseCloneMethod.Invoke(sourceRecipe, null);
            clone.defName = generatedRecipeName;
            clone.modContentPack = generatedProduct.modContentPack;
            clone.generated = true;
            clone.shortHash = 0;
            clone.index = ushort.MaxValue;

            clone.products = sourceRecipe.products == null
                ? new List<ThingDefCountClass>()
                : sourceRecipe.products.Select(product =>
                {
                    if (product == null)
                        return null;

                    var copiedProduct = (ThingDefCountClass)MemberwiseCloneMethod.Invoke(product, null);
                    if (copiedProduct.thingDef == sourceProduct)
                        copiedProduct.thingDef = generatedProduct;
                    return copiedProduct;
                }).ToList();

            clone.ingredients = sourceRecipe.ingredients == null
                ? new List<IngredientCount>()
                : sourceRecipe.ingredients.Select(ingredient =>
                {
                    if (ingredient == null)
                        return null;

                    var copiedIngredient = (IngredientCount)MemberwiseCloneMethod.Invoke(ingredient, null);
                    copiedIngredient.filter = CloneRecipeThingFilter(ingredient.filter);
                    return copiedIngredient;
                }).ToList();

            clone.fixedIngredientFilter = CloneRecipeThingFilter(sourceRecipe.fixedIngredientFilter)
                ?? new ThingFilter();
            clone.defaultIngredientFilter = CloneRecipeThingFilter(sourceRecipe.defaultIngredientFilter);
            clone.skillRequirements = sourceRecipe.skillRequirements == null
                ? null
                : sourceRecipe.skillRequirements.Select(skill => skill == null
                    ? null
                    : (SkillRequirement)MemberwiseCloneMethod.Invoke(skill, null)).ToList();
            clone.recipeUsers = GetExplicitRecipeUsers(sourceRecipe, preset, result);

            clone.forceHiddenSpecialFilters = CloneList(sourceRecipe.forceHiddenSpecialFilters);
            clone.appliedOnFixedBodyParts = CloneList(sourceRecipe.appliedOnFixedBodyParts);
            clone.appliedOnFixedBodyPartGroups = CloneList(sourceRecipe.appliedOnFixedBodyPartGroups);
            clone.incompatibleWithHediffTags = CloneList(sourceRecipe.incompatibleWithHediffTags);
            clone.memePrerequisitesAny = CloneList(sourceRecipe.memePrerequisitesAny);
            clone.researchPrerequisites = CloneList(sourceRecipe.researchPrerequisites);
            clone.factionPrerequisiteTags = CloneList(sourceRecipe.factionPrerequisiteTags);
            clone.mutantPrerequisite = CloneList(sourceRecipe.mutantPrerequisite);
            clone.mutantBlacklist = CloneList(sourceRecipe.mutantBlacklist);
            clone.specialProducts = CloneList(sourceRecipe.specialProducts);
            clone.descriptionHyperlinks = sourceRecipe.descriptionHyperlinks == null
                ? null
                : sourceRecipe.descriptionHyperlinks.Select(link =>
                {
                    if (link == null)
                        return null;

                    var copiedLink = (DefHyperlink)MemberwiseCloneMethod.Invoke(link, null);
                    if (copiedLink.def == sourceProduct)
                        copiedLink.def = generatedProduct;
                    return copiedLink;
                }).ToList();

            string sourceLabel = sourceProduct.label.NullOrEmpty()
                ? sourceProduct.defName : sourceProduct.label;
            string generatedLabel = generatedProduct.label.NullOrEmpty()
                ? generatedProduct.defName : generatedProduct.label;
            if (!sourceRecipe.label.NullOrEmpty())
            {
                clone.label = sourceRecipe.label.IndexOf(sourceLabel, StringComparison.OrdinalIgnoreCase) >= 0
                    ? sourceRecipe.label.Replace(sourceLabel, generatedLabel)
                    : sourceRecipe.label + " (" + generatedLabel + ")";
            }
            if (!sourceRecipe.jobString.NullOrEmpty()
                && sourceRecipe.jobString.IndexOf(sourceLabel, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                clone.jobString = sourceRecipe.jobString.Replace(sourceLabel, generatedLabel);
            }

            ThingDef uiIconThing = RecipeDefUiIconThing?.GetValue(sourceRecipe) as ThingDef;
            if (uiIconThing == sourceProduct)
                RecipeDefUiIconThing.SetValue(clone, generatedProduct);

            RecipePremultipliedSmallIngredients?.SetValue(clone, null);
            RecipeDefWorkerCache?.SetValue(clone, null);
            RecipeDefWorkerCounterCache?.SetValue(clone, null);
            RecipeDefIngredientValueGetterCache?.SetValue(clone, null);
            RecipeDefCachedIcon?.SetValue(clone, null);
            RecipeDefResolvedCachedIcon?.SetValue(clone, false);
            RecipeDefSurgeryCache?.SetValue(clone, null);

            return clone;
        }

        private static List<ThingDef> GetExplicitRecipeUsers(
            RecipeDef sourceRecipe,
            EquipmentDefPreset preset,
            RuntimeApplyResult result)
        {
            var originalUsers = sourceRecipe.AllRecipeUsers
                .Where(user => user != null).Distinct().ToList();
            var selectedUsers = ResolveSelectedWorkTables(
                preset.RecipeUserDefNames, sourceRecipe.defName, result);

            switch (preset.RecipeUserMode)
            {
                case EquipmentRecipeUserMode.Replace:
                    bool hasSavedWorktableNames = (preset.RecipeUserDefNames ?? new List<string>())
                        .Any(name => !string.IsNullOrWhiteSpace(name));
                    if (selectedUsers.Count == 0 && hasSavedWorktableNames)
                    {
                        Log.Warning("[Lilly Equipment Def Preset Creator] 저장된 제작대 Def가 모두 없어 원본 레시피의 제작대 연결을 유지합니다: "
                            + sourceRecipe.defName);
                        return originalUsers;
                    }
                    return selectedUsers;
                case EquipmentRecipeUserMode.Add:
                    foreach (ThingDef workTable in selectedUsers)
                    {
                        if (!originalUsers.Contains(workTable))
                            originalUsers.Add(workTable);
                    }
                    return originalUsers;
                case EquipmentRecipeUserMode.KeepOriginal:
                default:
                    return originalUsers;
            }
        }

        private static ThingFilter CloneRecipeThingFilter(ThingFilter source)
        {
            if (source == null)
                return null;

            var clone = new ThingFilter();
            clone.CopyAllowancesFrom(source);
            return clone;
        }

        private static List<T> CloneList<T>(List<T> source)
        {
            return source == null ? null : new List<T>(source);
        }

        private static void CopyPublicDefFields(Def source, Def target)
        {
            if (source == null || target == null || source.GetType() != target.GetType())
                throw new ArgumentException("Def 갱신 시 원본과 대상의 형식이 같아야 합니다.");

            for (Type current = source.GetType();
                current != null && typeof(Def).IsAssignableFrom(current);
                current = current.BaseType)
            {
                foreach (FieldInfo field in current.GetFields(PublicInstanceDeclaredOnly))
                {
                    if (field.IsInitOnly || PreservedDefIdentityFields.Contains(field.Name))
                        continue;

                    field.SetValue(target, field.GetValue(source));
                }
            }
        }

        private static ushort CreateUniqueShortHash(string defName, HashSet<ushort> used)
        {
            int candidate = GenText.StableStringHash(defName) % 65535;
            if (candidate < 0)
                candidate = -candidate;

            ushort hash = (ushort)candidate;
            int attempts = 0;
            while (hash == 0 || used.Contains(hash))
            {
                hash = (ushort)(hash + 1);
                attempts++;
                if (attempts > 65534)
                    throw new InvalidOperationException("ThingDef shortHash 공간이 부족합니다.");
            }

            used.Add(hash);
            return hash;
        }
    }
}
