using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Lilly.EquipmentDefPresetCreator.Defs;
using RimWorld;
using Verse;

namespace Lilly.EquipmentDefPresetCreator.Patches
{
    /// <summary>
    /// Repairs unavailable apparel-layer cross references before vanilla compares LastLayer,
    /// then applies preset-local apparel ordering.
    /// </summary>
    [HarmonyPatch(typeof(Pawn_ApparelTracker), "SortWornApparelIntoDrawOrder")]
    public static class PawnApparelTrackerSortLayerOrderPatch
    {
        private static readonly HashSet<string> WarnedInvalidLayerDefinitions =
            new HashSet<string>(StringComparer.Ordinal);

        private static bool warnedInvalidWornApparel;

        [HarmonyPrefix]
        public static bool Prefix(Pawn_ApparelTracker __instance)
        {
            List<Apparel> wornApparel = __instance?.WornApparel;
            if (wornApparel == null)
                return true;

            bool requiresSafeSort = false;

            // A mod update/removal can leave null entries in cross-referenced Def lists.
            // Remove only unresolved entries from apparel currently being sorted.
            for (int i = 0; i < wornApparel.Count; i++)
            {
                Apparel apparel = wornApparel[i];
                ThingDef thingDef = apparel?.def;
                if (apparel == null || thingDef == null || thingDef.apparel == null)
                {
                    requiresSafeSort = true;
                    WarnInvalidWornApparelOnce();
                    continue;
                }

                ApparelProperties properties = thingDef.apparel;
                if (properties.layers == null)
                {
                    properties.layers = new List<ApparelLayerDef>();
                    WarnInvalidLayerDefinitionOnce(thingDef,
                        "the apparel layer list was null and has been reset to an empty list");
                }
                else
                {
                    int removedCount = properties.layers.RemoveAll(layer => layer == null);
                    if (removedCount > 0)
                    {
                        WarnInvalidLayerDefinitionOnce(thingDef,
                            removedCount + " unresolved ApparelLayerDef reference(s) were removed");
                    }
                }

                // Vanilla LastLayer falls back to Belt for an empty list. If even that
                // DefOf reference is unavailable, bypass the vanilla comparer as well.
                if (properties.layers.Count == 0 && ApparelLayerDefOf.Belt == null)
                    requiresSafeSort = true;
            }

            if (!requiresSafeSort)
                return true;

            SortSafely(wornApparel);
            return false;
        }

        [HarmonyPostfix]
        public static void Postfix(Pawn_ApparelTracker __instance)
        {
            List<Apparel> wornApparel = __instance?.WornApparel;
            if (wornApparel == null || wornApparel.Count < 2)
                return;

            SortSafely(wornApparel);
        }

        private static void SortSafely(List<Apparel> wornApparel)
        {
            if (wornApparel == null || wornApparel.Count < 2)
                return;

            // OrderBy is stable, so equal priorities retain RimWorld's current order.
            List<Apparel> sorted = wornApparel
                .OrderBy(GetEffectiveDrawOrder)
                .ToList();

            if (wornApparel.SequenceEqual(sorted))
                return;

            wornApparel.Clear();
            wornApparel.AddRange(sorted);
        }

        private static int GetEffectiveDrawOrder(Apparel apparel)
        {
            ThingDef thingDef = apparel?.def;
            ApparelLayerDef lastLayer = GetLastValidLayer(apparel);
            if (thingDef == null || lastLayer == null)
                return 0;

            EquipmentApparelLayerDrawOrderExtension overrideExtension =
                thingDef.GetModExtension<EquipmentApparelLayerDrawOrderExtension>();
            if (overrideExtension != null
                && string.Equals(overrideExtension.ApparelLayerDefName, lastLayer.defName,
                    StringComparison.Ordinal))
            {
                return overrideExtension.DrawOrder;
            }

            return lastLayer.drawOrder;
        }

        private static ApparelLayerDef GetLastValidLayer(Apparel apparel)
        {
            List<ApparelLayerDef> layers = apparel?.def?.apparel?.layers;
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

        private static void WarnInvalidLayerDefinitionOnce(ThingDef thingDef, string detail)
        {
            string defName = thingDef?.defName ?? "(unknown)";
            string key = defName + "|" + detail;
            if (!WarnedInvalidLayerDefinitions.Add(key))
                return;

            Log.Warning("[Lilly Equipment Def Preset Creator] Apparel ThingDef '" + defName
                + "' contained unavailable layer data; " + detail
                + ". This can happen after another mod removes or renames an ApparelLayerDef. "
                + "The unresolved runtime reference was skipped; the removed Def is not recreated.");
        }

        private static void WarnInvalidWornApparelOnce()
        {
            if (warnedInvalidWornApparel)
                return;

            warnedInvalidWornApparel = true;
            Log.Warning("[Lilly Equipment Def Preset Creator] Worn apparel contained an item without a valid ThingDef/ApparelProperties. "
                + "Vanilla draw-order comparison was bypassed for this tracker to prevent a load-time exception.");
        }
    }
}