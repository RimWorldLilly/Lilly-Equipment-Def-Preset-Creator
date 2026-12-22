using System;
using System.Linq;
using HarmonyLib;
using Lilly.EquipmentDefPresetCreator.Settings;
using Lilly.EquipmentDefPresetCreator.UI;
using RimWorld;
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

        private string settingsBackupName = "기본 설정";
        private string selectedSettingsBackup;

        public EquipmentDefPresetCreatorMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<EquipmentDefPresetSettings>();
            Settings.EnsureDefaults();

            Log.Message("[Lilly Equipment Def Preset Creator] Mod 초기화 완료. 저장된 프리셋: "
                + Settings.Presets.Count);

            EquipmentDefPresetBootstrap.Schedule(this);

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
            float y = inRect.y;
            Rect presetButton = new Rect(inRect.x, y, inRect.width, 36f);
            if (Widgets.ButtonText(presetButton, "프리셋 편집 열기"))
                Find.WindowStack.Add(new EquipmentDefCreatorWindow(this));

            y = presetButton.yMax + 6f;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 42f),
                "각 프리셋의 '복제 대상 의류' 탭에서 원본 장비를 선택하고 저장하세요. "
                + "복제 장비와 제작 레시피는 게임을 다시 시작할 때 등록됩니다.");

            y += 46f;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), "전체 설정 백업");
            y += 24f;

            const float gap = 6f;
            const float labelWidth = 82f;
            const float saveButtonWidth = 118f;
            Rect nameLabel = new Rect(inRect.x, y, labelWidth, 26f);
            Widgets.Label(nameLabel, "파일 이름");
            Rect nameField = new Rect(nameLabel.xMax, y,
                Mathf.Max(80f, inRect.width - labelWidth - saveButtonWidth - gap), 26f);
            settingsBackupName = Widgets.TextField(nameField, settingsBackupName ?? string.Empty);
            Rect saveButton = new Rect(nameField.xMax + gap, y, saveButtonWidth, 26f);
            if (Widgets.ButtonText(saveButton, "전체 설정 저장"))
                SaveSettingsBackup();

            y += 31f;
            var backups = EquipmentSettingsBackupManager.GetBackupNames();
            if (string.IsNullOrWhiteSpace(selectedSettingsBackup)
                || !backups.Contains(selectedSettingsBackup, StringComparer.OrdinalIgnoreCase))
            {
                selectedSettingsBackup = backups.FirstOrDefault();
            }

            float loadButtonWidth = 142f;
            float selectButtonWidth = Mathf.Max(100f, inRect.width - loadButtonWidth - gap);
            Rect selectBackupButton = new Rect(inRect.x, y, selectButtonWidth, 26f);
            string selectionLabel = string.IsNullOrWhiteSpace(selectedSettingsBackup)
                ? "저장된 설정 파일 없음"
                : "불러올 파일: " + selectedSettingsBackup;
            if (Widgets.ButtonText(selectBackupButton, selectionLabel) && backups.Count > 0)
            {
                Find.WindowStack.Add(new FloatMenu(backups.Select(name =>
                    new FloatMenuOption(name, () => selectedSettingsBackup = name)).ToList()));
            }

            Rect loadBackupButton = new Rect(selectBackupButton.xMax + gap, y, loadButtonWidth, 26f);
            bool canLoad = !string.IsNullOrWhiteSpace(selectedSettingsBackup);
            if (!canLoad) GUI.color = Color.gray;
            if (Widgets.ButtonText(loadBackupButton, "전체 설정 불러오기") && canLoad)
                LoadSettingsBackup();
            GUI.color = Color.white;

            y += 31f;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 40f),
                "백업에는 분류, 프리셋, 복제 대상 장비, 각 탭 템플릿과 목록 템플릿이 모두 포함됩니다. "
                + "불러오기는 현재 모드 설정 전체를 백업 내용으로 교체합니다.");
        }

        private void SaveSettingsBackup()
        {
            string name = (settingsBackupName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                Messages.Message("저장할 설정 파일 이름을 입력하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            try
            {
                Settings.EnsureDefaults();
                WriteSettings();
                selectedSettingsBackup = EquipmentSettingsBackupManager.Save(Settings, name);
                settingsBackupName = selectedSettingsBackup;
                Messages.Message("전체 설정을 저장했습니다: " + selectedSettingsBackup,
                    MessageTypeDefOf.PositiveEvent, false);
            }
            catch (Exception ex)
            {
                Log.Error("[Lilly Equipment Def Preset Creator] 전체 설정 저장 실패: " + ex);
                Messages.Message("전체 설정 저장에 실패했습니다. Player.log를 확인하세요.",
                    MessageTypeDefOf.RejectInput, false);
            }
        }

        private void LoadSettingsBackup()
        {
            if (string.IsNullOrWhiteSpace(selectedSettingsBackup))
                return;

            try
            {
                EquipmentDefPresetSettings loaded =
                    EquipmentSettingsBackupManager.Load(selectedSettingsBackup);
                Settings.ReplaceWith(loaded);
                Settings.EnsureDefaults();
                WriteSettings();
                settingsBackupName = selectedSettingsBackup;
                Messages.Message("전체 설정을 불러왔습니다: " + selectedSettingsBackup
                    + ". 복제 Def와 레시피는 게임 재시작 후 반영됩니다.",
                    MessageTypeDefOf.PositiveEvent, false);
            }
            catch (Exception ex)
            {
                Log.Error("[Lilly Equipment Def Preset Creator] 전체 설정 불러오기 실패: " + ex);
                Messages.Message("전체 설정 불러오기에 실패했습니다. Player.log를 확인하세요.",
                    MessageTypeDefOf.RejectInput, false);
            }
        }
    }
}
