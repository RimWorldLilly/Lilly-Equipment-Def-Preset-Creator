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
    /// Applies preset-local apparel ordering after RimWorld's normal ApparelLayerDef.drawOrder sort.
    /// </summary>
    [HarmonyPatch(typeof(Pawn_ApparelTracker), "SortWornApparelIntoDrawOrder")]
    public static class PawnApparelTrackerSortLayerOrderPatch
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_ApparelTracker __instance)
        {
            List<Apparel> wornApparel = __instance?.WornApparel;
            if (wornApparel == null || wornApparel.Count < 2)
                return;

            // OrderBy is stable, so equal priorities retain RimWorld's existing order.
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
            ApparelLayerDef lastLayer = apparel?.def?.apparel?.LastLayer;
            if (lastLayer == null)
                return 0;

            EquipmentApparelLayerDrawOrderExtension overrideExtension =
                apparel.def.GetModExtension<EquipmentApparelLayerDrawOrderExtension>();
            if (overrideExtension != null
                && string.Equals(overrideExtension.ApparelLayerDefName, lastLayer.defName,
                    StringComparison.Ordinal))
            {
                return overrideExtension.DrawOrder;
            }

            return lastLayer.drawOrder;
        }
    }
}
