using HarmonyLib;
using RimWorld;
using Lilly.EquipmentDefPresetCreator.Generation;
using Lilly.EquipmentDefPresetCreator.Settings;
using Lilly.EquipmentDefPresetCreator.UI;
using UnityEngine;
using System.Collections.Generic;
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

        private Vector2 cloneBindingScroll;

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

            float descriptionY = presetButton.yMax + 7f;
            Widgets.Label(new Rect(inRect.x, descriptionY, inRect.width, 42f),
                "프리셋 관리와 복제 작업을 각각 엽니다. 새 복제 Def는 복제 설정을 저장한 뒤 게임을 다시 시작할 때 등록됩니다.");

            float queueTitleY = descriptionY + 43f;
            Widgets.Label(new Rect(inRect.x, queueTitleY, inRect.width, 23f),
                "복제 대기 목록 (" + Settings.CloneBindings.Count + ")");

            float saveHeight = 32f;
            Rect saveRect = new Rect(inRect.x, inRect.yMax - saveHeight, inRect.width, saveHeight);
            float queueY = queueTitleY + 24f;
            Rect queueRect = new Rect(inRect.x, queueY, inRect.width,
                Mathf.Max(70f, saveRect.y - queueY - 6f));
            DrawCloneBindingQueue(queueRect);

            if (Widgets.ButtonText(saveRect, "복제 설정 저장 · 다음 게임 시작 시 Def 생성"))
            {
                WriteSettings();
                Messages.Message("복제 설정을 저장했습니다. 게임 재시작 후 Def가 등록됩니다.",
                    MessageTypeDefOf.TaskCompletion, false);
            }
        }

        private void DrawCloneBindingQueue(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(5f);
            List<EquipmentCloneBinding> bindings = Settings.CloneBindings;
            float viewHeight = Mathf.Max(inner.height, bindings.Count * 34f);
            Widgets.BeginScrollView(inner, ref cloneBindingScroll,
                new Rect(0f, 0f, inner.width - 18f, viewHeight));

            float rowY = 0f;
            for (int i = 0; i < bindings.Count; i++)
            {
                EquipmentCloneBinding binding = bindings[i];
                EquipmentDefPreset preset = Settings.GetPreset(binding.PresetId);
                ThingDef source = DefDatabase<ThingDef>.GetNamedSilentFail(binding.SourceDefName);
                Rect row = new Rect(0f, rowY, inner.width - 18f, 32f);
                if (source != null)
                    Widgets.ThingIcon(new Rect(row.x + 2f, row.y + 2f, 28f, 28f),
                        source, null, null, 1f, null, null, 1f);

                string sourceLabel = source?.LabelCap.ToString() ?? binding.SourceDefName;
                string cloneName = preset == null || source == null
                    ? "(확인 필요)" : EquipmentDefGenerator.BuildDefName(preset, source);
                Rect labelRect = new Rect(row.x + 35f, row.y + 2f,
                    Mathf.Max(30f, row.width - 75f), 28f);
                Widgets.Label(labelRect,
                    (preset?.Name ?? "프리셋 없음") + " ← " + sourceLabel + " → " + cloneName);
                TooltipHandler.TipRegion(labelRect,
                    "원본 DefName: " + binding.SourceDefName + "\n생성 DefName: " + cloneName);

                if (Widgets.ButtonText(new Rect(row.xMax - 34f, row.y + 3f, 30f, 25f), "X"))
                {
                    bindings.RemoveAt(i);
                    i--;
                    continue;
                }
                rowY += 34f;
            }

            if (bindings.Count == 0)
                Widgets.Label(new Rect(4f, 4f, inner.width - 26f, 24f), "복제 대기 중인 장비가 없습니다.");

            Widgets.EndScrollView();
        }
    }
}
