using Verse;

namespace Lilly.EquipmentDefPresetCreator.Defs
{
    /// <summary>
    /// Stores a per-generated-apparel sort priority without changing the shared ApparelLayerDef.
    /// </summary>
    public sealed class EquipmentApparelLayerDrawOrderExtension : DefModExtension
    {
        public string ApparelLayerDefName;
        public int DrawOrder;
    }
}
