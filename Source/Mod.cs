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
            const float gap = 8f;
            float buttonWidth = (inRect.width - gap) / 2f;
            Rect presetButton = new Rect(inRect.x, inRect.y, buttonWidth, 36f);
            Rect cloneButton = new Rect(presetButton.xMax + gap, inRect.y, buttonWidth, 36f);

            if (Widgets.ButtonText(presetButton, "프리셋 관리"))
                Find.WindowStack.Add(new EquipmentDefCreatorWindow(this, false));

            if (Widgets.ButtonText(cloneButton, "복제 작업"))
                Find.WindowStack.Add(new EquipmentDefCreatorWindow(this, true));

            Widgets.Label(new Rect(inRect.x, presetButton.yMax + 8f, inRect.width, 55f),
                "프리셋 관리와 복제 작업을 각각 열 수 있습니다. 의류와 무기 ThingDef를 프리셋으로 복제하며, 새 복제 Def는 게임을 다시 시작할 때 등록됩니다.");
        }
    }
}
