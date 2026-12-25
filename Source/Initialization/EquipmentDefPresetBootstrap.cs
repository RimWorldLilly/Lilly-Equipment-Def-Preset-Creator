using System;
using System.Linq;
using Lilly.EquipmentDefPresetCreator.Generation;
using Verse;

namespace Lilly.EquipmentDefPresetCreator
{
    public static class EquipmentDefPresetBootstrap
    {
        private static bool scheduled;

        public static void Schedule(EquipmentDefPresetCreatorMod mod)
        {
            if (mod == null || scheduled)
                return;

            scheduled = true;
            EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 장비 Def 생성 초기화 예약. 프리셋: "
                + mod.Settings.Presets.Count);

            // ThingDef.PostLoad and BuildableDef.PostLoad queue Graphic and UI-icon
            // initialization through ExecuteWhenFinished. Queueing generation into that
            // same callback list can run before callbacks registered later by vanilla Defs.
            // A separate long event starts only after the current event has drained the
            // complete ExecuteWhenFinished list, so source render caches are ready to reuse.
            LongEventHandler.QueueLongEvent(
                () =>
                {
                    EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 장비 Def 생성 초기화 실행.");
                    try
                    {
                        mod.Settings.EnsureDefaults();
                        int selectedCount = mod.Settings.Presets
                            .Where(preset => preset != null)
                            .Sum(preset => (preset.SelectedSourceDefNames ?? new System.Collections.Generic.List<string>())
                                .Where(name => !string.IsNullOrWhiteSpace(name))
                                .Distinct(StringComparer.Ordinal).Count());

                        EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 로드된 프리셋: "
                            + mod.Settings.Presets.Count + " / 저장된 복제 대상: " + selectedCount);

                        EquipmentDefGenerator.RuntimeApplyResult result =
                            EquipmentDefGenerator.Generate(mod.Settings, mod.Content);
                        mod.SetUnavailableSourceDetails(result);
                        EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 장비 Def 생성 처리 종료.");
                    }
                    catch (Exception ex)
                    {
                        Log.Error("[Lilly Equipment Def Preset Creator] 장비 Def 생성 초기화 실패:\n" + ex);
                    }
                },
                "Lilly Equipment Def Preset Creator - 초기 장비 Def 생성",
                false,
                ex => Log.Error("[Lilly Equipment Def Preset Creator] 초기 장비 Def 생성 장기 작업 실패:\n" + ex),
                false,
                false);
        }
    }
}