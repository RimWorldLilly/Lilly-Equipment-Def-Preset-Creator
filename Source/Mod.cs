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
            Rect presetButton = new Rect(inRect.x, inRect.y, inRect.width, 36f);
            if (Widgets.ButtonText(presetButton, "프리셋 편집 열기"))
                Find.WindowStack.Add(new EquipmentDefCreatorWindow(this));

            float descriptionY = presetButton.yMax + 8f;
            Widgets.Label(new Rect(inRect.x, descriptionY, inRect.width, 58f),
                "각 프리셋의 '복제 대상 의류' 탭에서 원본 장비를 선택하고 프리셋을 저장하세요. " +
                "선택한 장비는 해당 프리셋의 설정으로 다음 게임 시작 시 별도 Def로 생성됩니다.");
        }
    }
}
