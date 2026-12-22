using HarmonyLib;
using Lilly.EquipmentDefPresetCreator.Settings;
using Lilly.EquipmentDefPresetCreator.UI;
using UnityEngine;
using Verse;

namespace Lilly.EquipmentDefPresetCreator
{
    public sealed class EquipmentDefPresetCreatorMod : Mod
    {
        public const string HarmonyId = "Lilly.EquipmentDefPresetCreator";
        private static bool harmonyPatched;

        public static EquipmentDefPresetCreatorMod Instance { get; private set; }
        public EquipmentDefPresetSettings Settings { get; }

        public EquipmentDefPresetCreatorMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<EquipmentDefPresetSettings>();
            Settings.EnsureDefaults();

            if (!harmonyPatched)
            {
                new Harmony(HarmonyId).PatchAll(typeof(EquipmentDefPresetCreatorMod).Assembly);
                harmonyPatched = true;
            }
        }

        public override string SettingsCategory()
        {
            return "LillyEquipmentDefPresetCreator.SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Rect button = new Rect(inRect.x, inRect.y, inRect.width, 36f);
            if (Widgets.ButtonText(button, "장비 Def 프리셋 제작기 열기"))
                Find.WindowStack.Add(new EquipmentDefCreatorWindow(this));

            Widgets.Label(new Rect(inRect.x, button.yMax + 8f, inRect.width, 55f),
                "의류와 무기 ThingDef를 프리셋으로 복제합니다. 설정과 원본-프리셋 연결은 저장되며, 새 복제 Def는 게임을 다시 시작할 때 등록됩니다.");
        }
    }
}
