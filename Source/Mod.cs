using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Lilly.EquipmentDefPresetCreator.Generation;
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

        public static void LogGeneralMessage(string message)
        {
            if (Instance?.Settings?.EnableGeneralLogs == true)
                Log.Message(message);
        }

        private List<EquipmentDefGenerator.UnavailableSourceDetail> unavailableSourceDetails =
            new List<EquipmentDefGenerator.UnavailableSourceDetail>();

        public IReadOnlyList<EquipmentDefGenerator.UnavailableSourceDetail> UnavailableSourceDetails =>
            unavailableSourceDetails;

        public void SetUnavailableSourceDetails(EquipmentDefGenerator.RuntimeApplyResult result)
        {
            unavailableSourceDetails = result?.UnavailableSources?.ToList()
                ?? new List<EquipmentDefGenerator.UnavailableSourceDetail>();
        }

        private string settingsBackupName = "기본 설정";
        private string selectedSettingsBackup;
        private bool runtimeApplyQueued;

        public EquipmentDefPresetCreatorMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<EquipmentDefPresetSettings>();
            Settings.EnsureDefaults();

            LogGeneralMessage("[Lilly Equipment Def Preset Creator] Mod 초기화 완료. 저장된 프리셋: "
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
            const float buttonGap = 6f;
            float buttonWidth = (inRect.width - buttonGap) * 0.5f;
            Rect presetButton = new Rect(inRect.x, y, buttonWidth, 36f);
            if (Widgets.ButtonText(presetButton, "프리셋 편집 열기"))
                Find.WindowStack.Add(new EquipmentDefCreatorWindow(this));

            Rect runtimeApplyButton = new Rect(presetButton.xMax + buttonGap, y,
                inRect.width - buttonWidth - buttonGap, 36f);
            if (runtimeApplyQueued) GUI.color = Color.gray;
            if (Widgets.ButtonText(runtimeApplyButton, runtimeApplyQueued ? "실시간 적용 대기 중..." : "실시간 Def 적용")
                && !runtimeApplyQueued)
            {
                QueueRuntimeDefApply();
            }
            GUI.color = Color.white;
            TooltipHandler.TipRegion(runtimeApplyButton,
                "현재 프리셋으로 복제 장비와 레시피를 실행 중 갱신합니다. 기존 Def는 삭제하지 않고, "
                + "더 이상 선택되지 않은 복제 레시피는 작업대에서 비활성화합니다.");

            y = presetButton.yMax + 6f;
            if (UnavailableSourceDetails.Count > 0)
            {
                const float detailsButtonWidth = 94f;
                Rect unavailableCountRect = new Rect(inRect.x, y,
                    Mathf.Max(0f, inRect.width - detailsButtonWidth - buttonGap), 24f);
                Widgets.Label(unavailableCountRect,
                    "LillyEquipmentDefPresetCreator.UnavailableSourceCount".Translate(
                        UnavailableSourceDetails.Count));

                Rect unavailableDetailsButton = new Rect(unavailableCountRect.xMax + buttonGap, y,
                    detailsButtonWidth, 24f);
                if (Widgets.ButtonText(unavailableDetailsButton,
                    "LillyEquipmentDefPresetCreator.UnavailableSourceDetailsButton".Translate()))
                {
                    Find.WindowStack.Add(new UnavailableSourceDetailsWindow(UnavailableSourceDetails));
                }
                TooltipHandler.TipRegion(unavailableDetailsButton,
                    "LillyEquipmentDefPresetCreator.UnavailableSourceDetailsTooltip".Translate());
                y += 30f;
            }

            Rect generalLogsRect = new Rect(inRect.x, y, inRect.width, 24f);
            bool previousGeneralLogs = Settings.EnableGeneralLogs;
            Widgets.CheckboxLabeled(generalLogsRect,
                "LillyEquipmentDefPresetCreator.EnableGeneralLogs".Translate(),
                ref Settings.EnableGeneralLogs);
            TooltipHandler.TipRegion(generalLogsRect,
                "LillyEquipmentDefPresetCreator.EnableGeneralLogsDescription".Translate());
            if (previousGeneralLogs != Settings.EnableGeneralLogs)
                WriteSettings();

            y += 28f;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 58f),
                "프리셋의 '복제 대상' 탭에서 원본 장비를 선택하세요. "
                + "설정을 저장한 뒤 '실시간 Def 적용'을 누르면 새 장비 추가와 기존 복제 Def·레시피 갱신이 현재 게임에 반영됩니다. "
                + "이미 등록된 복제 ThingDef의 완전 삭제는 안전을 위해 게임 재시작 후 반영됩니다.");

            y += 62f;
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

        private void QueueRuntimeDefApply()
        {
            if (runtimeApplyQueued)
                return;

            runtimeApplyQueued = true;
            EquipmentDefGenerator.RuntimeApplyResult result = null;
            Exception runtimeError = null;

            try
            {
                Settings.EnsureDefaults();
                WriteSettings();
                LogGeneralMessage("[Lilly Equipment Def Preset Creator] 사용자가 실시간 Def 적용을 요청했습니다.");

                LongEventHandler.QueueLongEvent(
                    () =>
                    {
                        try
                        {
                            result = EquipmentDefGenerator.ApplyRuntime(Settings, Content);
                            SetUnavailableSourceDetails(result);
                        }
                        catch (Exception ex)
                        {
                            runtimeError = ex;
                            Log.Error("[Lilly Equipment Def Preset Creator] 실시간 Def 적용 실패:\\n" + ex);
                        }
                    },
                    "Lilly Equipment Def Preset Creator - 실시간 Def 적용",
                    false,
                    ex =>
                    {
                        runtimeError = runtimeError ?? ex;
                        Log.Error("[Lilly Equipment Def Preset Creator] 실시간 Def 적용 장기 작업 실패:\\n" + ex);
                    },
                    true,
                    false,
                    () =>
                    {
                        runtimeApplyQueued = false;
                        if (runtimeError != null)
                        {
                            Messages.Message("실시간 Def 적용에 실패했습니다. Player.log를 확인하세요.",
                                MessageTypeDefOf.RejectInput, false);
                            return;
                        }

                        Messages.Message(
                            "실시간 적용 완료: 장비 신규 " + result.ThingDefsCreated
                            + " / 갱신 " + result.ThingDefsUpdated
                            + ", 레시피 신규 " + result.RecipeDefsCreated
                            + " / 갱신 " + result.RecipeDefsUpdated
                            + " / 비활성화 " + result.RecipeDefsDisabled
                            + ". 보류 원본 Def " + result.UnavailableSourceDefs
                            + " / 건너뛴 누락 Def 참조 " + result.MissingDefReferences
                            + ". 누락된 항목의 설정은 보존됩니다. 원본 모드 복구 후 다시 적용하세요. "
                            + "기존 장비 Def의 완전 삭제는 게임 재시작 후 반영됩니다.",
                            MessageTypeDefOf.PositiveEvent, false);
                    });
            }
            catch (Exception ex)
            {
                runtimeApplyQueued = false;
                Log.Error("[Lilly Equipment Def Preset Creator] 실시간 Def 적용 예약 실패:\\n" + ex);
                Messages.Message("실시간 Def 적용을 예약하지 못했습니다. Player.log를 확인하세요.",
                    MessageTypeDefOf.RejectInput, false);
            }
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
                CustomApparelLayerManager.RegisterAll(Settings.CustomApparelLayers, Content);
                WriteSettings();
                settingsBackupName = selectedSettingsBackup;
                Messages.Message("전체 설정을 불러왔습니다: " + selectedSettingsBackup
                    + ". 현재 게임에 적용하려면 모드 옵션의 '실시간 Def 적용'을 누르세요. 기존 복제 ThingDef의 완전 삭제는 게임 재시작 후 반영됩니다.",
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
