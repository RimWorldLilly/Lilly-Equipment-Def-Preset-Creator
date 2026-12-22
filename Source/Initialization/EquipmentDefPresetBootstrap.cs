using Lilly.EquipmentDefPresetCreator.Generation;
using Verse;

namespace Lilly.EquipmentDefPresetCreator
{
    [StaticConstructorOnStartup]
    public static class EquipmentDefPresetBootstrap
    {
        static EquipmentDefPresetBootstrap()
        {
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                EquipmentDefPresetCreatorMod mod = EquipmentDefPresetCreatorMod.Instance;
                if (mod == null)
                    return;

                mod.Settings.EnsureDefaults();
                EquipmentDefGenerator.Generate(mod.Settings, mod.Content);
            });
        }
    }
}
