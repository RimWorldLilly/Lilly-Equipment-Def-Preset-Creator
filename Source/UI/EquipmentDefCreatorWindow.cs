using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lilly.EquipmentDefPresetCreator.Generation;
using Lilly.EquipmentDefPresetCreator.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.EquipmentDefPresetCreator.UI
{
    public sealed class EquipmentDefCreatorWindow : Window
    {
        private enum PresetEditorTab { General, Stats, ThingCategory, TradeTags, CraftingMaterials, CraftingOptions, Apparel, Weapon, CloneTargets }

        private const float SourceTileSize = 64f;
        private const float SourceTileGap = 3f;

        private sealed class CraftingMaterialCategoryNode
        {
            public ThingCategoryDef Category;
            public readonly List<ThingDef> Materials = new List<ThingDef>();
            public readonly List<CraftingMaterialCategoryNode> Children =
                new List<CraftingMaterialCategoryNode>();
        }
        private readonly EquipmentDefPresetCreatorMod mod;
        private readonly EquipmentDefPresetSettings settings;

        private Vector2 categoryScroll;
        private Vector2 presetScroll;
        private readonly Dictionary<PresetEditorTab, Vector2> editorScrollByTab =
            new Dictionary<PresetEditorTab, Vector2>();
        private readonly Dictionary<PresetEditorTab, float> editorContentHeightByTab =
            new Dictionary<PresetEditorTab, float>();
        private PresetEditorTab selectedEditorTab = PresetEditorTab.General;
        private Vector2 sourceScroll;

        private string selectedCategoryId;
        private string selectedPresetId;
        private string categoryNameBuffer = "";
        private string categoryRenameBuffer = "";
        private string presetSearch = "";
        private string sourceSearch = "";
        private string statSearch = "";
        private string selectedStatModFilter = "__ALL_STAT_MODS__";
        private const string AllStatModsFilter = "__ALL_STAT_MODS__";
        private string tradeTagSearch = "";
        private string apparelTagSearch = "";
        private string bodyPartGroupSearch = "";
        private string apparelLayerSearch = "";
        private string apparelLayerManualInput = "";
        private string commonStatPresetName = "";
        private string copiedOptionListType;
        private List<string> copiedOptionListValues = new List<string>();
        private readonly Dictionary<string, string> optionListPresetNameBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private List<EquipmentStatOverride> copiedStatBases;
        private List<EquipmentStatOverride> copiedStatFactors;
        private List<EquipmentStatOverride> copiedStatOffsets;
        private bool hasCopiedCommonStats;
        private EquipmentDefPreset copiedTabPresetSnapshot;
        private string copiedTabPresetType;
        private readonly Dictionary<string, string> tabPresetNameBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private string craftingMaterialSearch = "";
        private string stuffCategorySearch = "";
        private string recipeWorkTableSearch = "";
        private string thingCategorySearch = "";
        private readonly List<string> pendingCraftingMaterialDefNames = new List<string>();
        private readonly Dictionary<string, string> craftingCostCountBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> selectedSourceNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector2> sourceScrollByCategory =
            new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private Vector2 sourceFilterScroll;
        private string sourceFilterSearch = "";
        private readonly HashSet<string> sourceFilterBodyPartGroups = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> sourceFilterApparelTags = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> sourceFilterTradeTags = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> sourceFilterApparelLayers = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> collapsedStatCategories = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> collapsedSourceMods = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> collapsedOptionGroups = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> collapsedCraftingMaterialCategories = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> bodyPartGroupHierarchyInfo = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> statNumericBuffers = new Dictionary<string, string>(StringComparer.Ordinal);

        public EquipmentDefCreatorWindow(EquipmentDefPresetCreatorMod mod)
        {
            this.mod = mod;
            settings = mod.Settings;
            settings.EnsureDefaults();
            CacheBodyPartGroupHierarchyInfo();
            selectedCategoryId = settings.Categories.FirstOrDefault()?.Id;
            categoryRenameBuffer = settings.Categories.FirstOrDefault()?.Name ?? "";
            selectedPresetId = settings.Presets.FirstOrDefault()?.Id;
            LoadSelectionForPreset(settings.GetPreset(selectedPresetId));

            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            draggable = false;
            resizeable = false;
            doCloseX = true;
            doCloseButton = false;
            preventCameraMotion = true;
        }

        public override Vector2 InitialSize =>
            new Vector2(global::Verse.UI.screenWidth, global::Verse.UI.screenHeight);

        protected override float Margin => 0f;

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.DrawMenuSection(inRect);
            Rect content = inRect.ContractedBy(8f);
            DrawHeader(content);
            Rect main = new Rect(content.x, content.y + 40f, content.width, content.height - 40f);
            DrawPresetManager(main);
        }

        public override void PreClose()
        {
            base.PreClose();
            mod.WriteSettings();
        }

        private void DrawHeader(Rect rect)
        {
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 30f),
                "Lilly 장비 Def 프리셋 제작기 · 프리셋 관리");
        }

        private void DrawPresetManager(Rect rect)
        {
            float gap = 8f;
            float previousCategoryWidth = Mathf.Max(155f, rect.width * 0.17f);
            float previousPresetWidth = Mathf.Max(105f, rect.width * 0.115f);
            float leftPanelWidth = (previousCategoryWidth + previousPresetWidth) * 0.5f;
            Rect categories = new Rect(rect.x, rect.y, leftPanelWidth, rect.height);
            Rect presets = new Rect(categories.xMax + gap, rect.y, leftPanelWidth, rect.height);
            Rect editor = new Rect(presets.xMax + gap, rect.y, rect.xMax - presets.xMax - gap, rect.height);

            DrawCategoryPanel(categories);
            DrawPresetListPanel(presets);
            DrawPresetEditorPanel(editor);
        }

        private void DrawCategoryPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Rect categoryHeaderRect = new Rect(inner.x, inner.y, inner.width, 25f);
            Widgets.Label(categoryHeaderRect, "분류");
            TooltipHandler.TipRegion(categoryHeaderRect, "프리셋을 주제별로 정리하는 분류입니다.");
            float y = inner.y + 27f;
            Rect categoryInputRect = new Rect(inner.x, y, inner.width, 24f);
            categoryNameBuffer = Widgets.TextField(categoryInputRect, categoryNameBuffer);
            TooltipHandler.TipRegion(categoryInputRect, "새 분류 이름을 입력합니다.");
            y += 28f;

            if (Widgets.ButtonText(new Rect(inner.x, y, inner.width, 25f), "분류 추가")
                && !string.IsNullOrWhiteSpace(categoryNameBuffer))
            {
                string newName = categoryNameBuffer.Trim();
                if (settings.Categories.Any(x => string.Equals(x.Name, newName, StringComparison.OrdinalIgnoreCase)))
                {
                    Messages.Message("같은 이름의 분류가 이미 있습니다.", MessageTypeDefOf.RejectInput, false);
                }
                else
                {
                    var category = new EquipmentPresetCategory(newName);
                    settings.Categories.Add(category);
                    selectedCategoryId = category.Id;
                    categoryRenameBuffer = category.Name;
                    mod.WriteSettings();
                }
                categoryNameBuffer = "";
            }
            y += 29f;

            EquipmentPresetCategory selectedCategory = settings.GetCategory(selectedCategoryId);
            categoryRenameBuffer = Widgets.TextField(new Rect(inner.x, y, inner.width, 23f),
                categoryRenameBuffer ?? selectedCategory?.Name ?? "");
            y += 25f;
            float categoryButtonWidth = (inner.width - 5f) / 2f;
            if (Widgets.ButtonText(new Rect(inner.x, y, categoryButtonWidth, 24f), "이름 변경")
                && selectedCategory != null && !string.IsNullOrWhiteSpace(categoryRenameBuffer))
            {
                string renamed = categoryRenameBuffer.Trim();
                if (settings.Categories.Any(x => x.Id != selectedCategory.Id
                    && string.Equals(x.Name, renamed, StringComparison.OrdinalIgnoreCase)))
                {
                    Messages.Message("같은 이름의 분류가 이미 있습니다.", MessageTypeDefOf.RejectInput, false);
                }
                else
                {
                    selectedCategory.Name = renamed;
                    mod.WriteSettings();
                }
            }
            if (Widgets.ButtonText(new Rect(inner.x + categoryButtonWidth + 5f, y,
                    categoryButtonWidth, 24f), "분류 삭제"))
                DeleteCategory(selectedCategory);
            y += 29f;

            Rect list = new Rect(inner.x, y, inner.width, inner.yMax - y);
            float viewHeight = Mathf.Max(list.height, settings.Categories.Count * 33f);
            Widgets.BeginScrollView(list, ref categoryScroll,
                new Rect(0f, 0f, list.width - 18f, viewHeight));

            float rowY = 0f;
            foreach (EquipmentPresetCategory category in settings.Categories)
            {
                Rect row = new Rect(0f, rowY, list.width - 18f, 29f);
                if (category.Id == selectedCategoryId) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                if (Widgets.ButtonInvisible(row))
                {
                    selectedCategoryId = category.Id;
                    categoryRenameBuffer = category.Name;
                }
                Widgets.Label(new Rect(row.x + 5f, row.y + 4f, row.width - 10f, 21f),
                    category.Name + " (" + settings.Presets.Count(p => p.CategoryId == category.Id) + ")");
                rowY += 33f;
            }
            Widgets.EndScrollView();
        }

        private void DrawPresetListPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Rect presetHeaderRect = new Rect(inner.x, inner.y, inner.width, 25f);
            Widgets.Label(presetHeaderRect, "프리셋 목록");
            TooltipHandler.TipRegion(presetHeaderRect, "현재 분류에 저장된 프리셋을 검색하고 선택합니다.");
            float y = inner.y + 27f;
            Rect presetSearchRect = new Rect(inner.x, y, inner.width, 24f);
            presetSearch = Widgets.TextField(presetSearchRect, presetSearch);
            TooltipHandler.TipRegion(presetSearchRect, "프리셋 이름이나 설명을 검색합니다.");
            y += 28f;

            float half = (inner.width - 5f) / 2f;
            if (Widgets.ButtonText(new Rect(inner.x, y, half, 25f), "+ 새 프리셋"))
                CreatePreset();
            if (Widgets.ButtonText(new Rect(inner.x + half + 5f, y, half, 25f), "선택 복제"))
                DuplicatePreset();
            y += 30f;

            List<EquipmentDefPreset> visible = settings.Presets
                .Where(p => p.CategoryId == selectedCategoryId)
                .Where(p => string.IsNullOrWhiteSpace(presetSearch)
                    || (p.Name ?? "").IndexOf(presetSearch, StringComparison.OrdinalIgnoreCase) >= 0
                    || (p.Description ?? "").IndexOf(presetSearch, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();

            Rect list = new Rect(inner.x, y, inner.width, inner.yMax - y);
            float viewHeight = Mathf.Max(list.height, visible.Count * 56f);
            Widgets.BeginScrollView(list, ref presetScroll,
                new Rect(0f, 0f, list.width - 18f, viewHeight));

            float rowY = 0f;
            foreach (EquipmentDefPreset preset in visible)
            {
                Rect row = new Rect(0f, rowY, list.width - 18f, 50f);
                if (preset.Id == selectedPresetId) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                if (Widgets.ButtonInvisible(row))
                {
                    SaveSelectionForPreset(settings.GetPreset(selectedPresetId));
                    SaveSourceScrollForCurrentCategory();
                    selectedPresetId = preset.Id;
                    statNumericBuffers.Clear();
                    pendingCraftingMaterialDefNames.Clear();
                    craftingCostCountBuffers.Clear();
                    LoadSelectionForPreset(preset);
                    RestoreSourceScrollForCategory(preset.CategoryId);
                }
                Widgets.Label(new Rect(row.x + 6f, row.y + 4f, row.width - 12f, 20f), preset.Name);
                Widgets.Label(new Rect(row.x + 6f, row.y + 25f, row.width - 12f, 18f),
                    TargetLabel(preset.Target) + " · " + preset.Description);
                rowY += 55f;
            }
            Widgets.EndScrollView();
        }

        private void DrawPresetEditorPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            EquipmentDefPreset preset = settings.GetPreset(selectedPresetId);
            if (preset == null)
            {
                Widgets.Label(rect.ContractedBy(10f), "프리셋을 선택하거나 새로 만드세요.");
                return;
            }

            Rect inner = rect.ContractedBy(8f);
            Rect titleRect = new Rect(inner.x, inner.y, inner.width, 25f);
            Widgets.Label(titleRect, "프리셋 편집: " + preset.Name);
            TooltipHandler.TipRegion(titleRect, "현재 프리셋의 장비 생성 설정을 편집합니다.");

            List<PresetEditorTab> tabs = GetAvailablePresetEditorTabs(preset);
            if (!tabs.Contains(selectedEditorTab)) selectedEditorTab = PresetEditorTab.General;
            Rect tabBar = new Rect(inner.x, inner.y + 29f, inner.width, 34f);
            Widgets.DrawBoxSolidWithOutline(tabBar, new Color(0.075f, 0.085f, 0.10f, 1f), new Color(0.36f, 0.40f, 0.45f, 1f));
            const float tabGap = 4f;
            float tabWidth = (tabBar.width - 10f - tabGap * (tabs.Count - 1)) / tabs.Count;
            for (int i = 0; i < tabs.Count; i++)
            {
                PresetEditorTab tabItem = tabs[i];
                Rect tabRect = new Rect(tabBar.x + 5f + i * (tabWidth + tabGap), tabBar.y + 3f, tabWidth, tabBar.height - 6f);
                bool selected = selectedEditorTab == tabItem;
                bool hovered = Mouse.IsOver(tabRect);
                if (selected)
                {
                    Widgets.DrawBoxSolidWithOutline(tabRect, new Color(0.19f, 0.34f, 0.49f, 1f), new Color(0.72f, 0.84f, 0.96f, 1f), 2);
                    Widgets.DrawBoxSolid(new Rect(tabRect.x + 3f, tabRect.y + 2f, tabRect.width - 6f, 3f), new Color(0.78f, 0.90f, 1f, 1f));
                }
                else if (hovered)
                    Widgets.DrawBoxSolidWithOutline(tabRect, new Color(0.24f, 0.29f, 0.35f, 1f), new Color(0.62f, 0.69f, 0.77f, 1f));
                else
                    Widgets.DrawBoxSolidWithOutline(tabRect, new Color(0.13f, 0.15f, 0.18f, 1f), new Color(0.34f, 0.38f, 0.43f, 1f));
                if (Widgets.ButtonInvisible(tabRect)) selectedEditorTab = tabItem;
                TextAnchor oldAnchor = Text.Anchor;
                GameFont oldFont = Text.Font;
                Color oldColor = GUI.color;
                Text.Anchor = TextAnchor.MiddleCenter;
                Text.Font = selected ? GameFont.Medium : GameFont.Small;
                GUI.color = selected ? Color.white : (hovered ? new Color(0.94f, 0.96f, 0.99f, 1f) : new Color(0.78f, 0.81f, 0.85f, 1f));
                Widgets.Label(tabRect.ContractedBy(2f), PresetEditorTabLabel(tabItem));
                GUI.color = oldColor;
                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
            }

            Rect tabActions = new Rect(inner.x, tabBar.yMax + 5f, inner.width, 25f);
            DrawPresetTabActionBar(tabActions, preset, selectedEditorTab);
            const float footerHeight = 32f;
            const float footerGap = 7f;
            float contentY = tabActions.yMax + 5f;
            Rect contentRect = new Rect(inner.x, contentY, inner.width, Mathf.Max(80f, inner.yMax - contentY - footerHeight - footerGap));
            Rect footer = new Rect(inner.x, inner.yMax - footerHeight, inner.width, footerHeight);
            Widgets.DrawLineHorizontal(footer.x, footer.y - 4f, footer.width);

            if (selectedEditorTab == PresetEditorTab.CloneTargets)
            {
                DrawCloneTargetTab(contentRect, preset);
                editorContentHeightByTab[selectedEditorTab] = contentRect.height;
                editorScrollByTab[selectedEditorTab] = Vector2.zero;
            }
            else
            {
                float knownHeight = editorContentHeightByTab.TryGetValue(selectedEditorTab, out float savedHeight) ? savedHeight : contentRect.height;
                Rect view = new Rect(0f, 0f, contentRect.width - 18f, Mathf.Max(contentRect.height, knownHeight));
                Vector2 scrollPosition = editorScrollByTab.TryGetValue(selectedEditorTab, out Vector2 previousScroll) ? previousScroll : Vector2.zero;
                Widgets.BeginScrollView(contentRect, ref scrollPosition, view);
                float y = 0f;
                float width = view.width;
                switch (selectedEditorTab)
                {
                    case PresetEditorTab.General: DrawPresetGeneralSettings(preset, width, ref y); break;
                    case PresetEditorTab.Stats: DrawStatSettingsTable(preset, width, ref y); break;
                    case PresetEditorTab.ThingCategory: DrawThingCategorySettings(preset, width, ref y); break;
                    case PresetEditorTab.TradeTags: DrawPresetTradeTagSettings(preset, width, ref y); break;
                    case PresetEditorTab.CraftingMaterials: DrawCraftingMaterialSettings(preset, width, ref y); break;
                    case PresetEditorTab.CraftingOptions: DrawCraftingOptionSettings(preset, width, ref y); break;
                    case PresetEditorTab.Apparel: DrawPresetApparelSettings(preset, width, ref y); break;
                    case PresetEditorTab.Weapon: DrawPresetWeaponSettings(preset, width, ref y); break;
                }
                editorContentHeightByTab[selectedEditorTab] = Mathf.Max(contentRect.height, y + 60f);
                editorScrollByTab[selectedEditorTab] = scrollPosition;
                Widgets.EndScrollView();
            }

            const float actionWidth = 104f;
            const float actionGap = 6f;
            Rect deleteRect = new Rect(footer.xMax - actionWidth * 2f - actionGap, footer.y + 3f, actionWidth, 26f);
            Rect saveRect = new Rect(deleteRect.xMax + actionGap, footer.y + 3f, actionWidth, 26f);
            if (Widgets.ButtonText(deleteRect, "프리셋 삭제")) DeletePreset(preset);
            TooltipHandler.TipRegion(deleteRect, "현재 프리셋과 연결된 복제 대상도 함께 삭제합니다.");
            if (Widgets.ButtonText(saveRect, "저장")) mod.WriteSettings();
            TooltipHandler.TipRegion(saveRect, "현재 프리셋의 모든 설정을 저장합니다.");
        }

        private static List<PresetEditorTab> GetAvailablePresetEditorTabs(EquipmentDefPreset preset)
        {
            var tabs = new List<PresetEditorTab>
            {
                PresetEditorTab.General, PresetEditorTab.Stats, PresetEditorTab.ThingCategory,
                PresetEditorTab.TradeTags, PresetEditorTab.CraftingMaterials, PresetEditorTab.CraftingOptions
            };
            if (preset.Target != EquipmentPresetTarget.Weapon) tabs.Add(PresetEditorTab.Apparel);
            if (preset.Target != EquipmentPresetTarget.Apparel) tabs.Add(PresetEditorTab.Weapon);
            tabs.Add(PresetEditorTab.CloneTargets);
            return tabs;
        }

        private static string PresetEditorTabLabel(PresetEditorTab tab)
        {
            switch (tab)
            {
                case PresetEditorTab.General: return "기본";
                case PresetEditorTab.Stats: return "스탯";
                case PresetEditorTab.ThingCategory: return "ThingCategory";
                case PresetEditorTab.TradeTags: return "거래 태그";
                case PresetEditorTab.CraftingMaterials: return "제작 재료";
                case PresetEditorTab.CraftingOptions: return "제작 옵션";
                case PresetEditorTab.Apparel: return "의류";
                case PresetEditorTab.Weapon: return "무기";
                case PresetEditorTab.CloneTargets: return "복제 대상 의류";
                default: return tab.ToString();
            }
        }
        private void DrawPresetTabActionBar(Rect rect, EquipmentDefPreset preset, PresetEditorTab tabType)
        {
            string key = tabType.ToString();
            if (!tabPresetNameBuffers.TryGetValue(key, out string name)) name = string.Empty;
            const float gap = 4f;
            float buttonWidth = Mathf.Max(48f, (rect.width - 132f - gap * 4f) / 4f);
            float nameWidth = Mathf.Max(70f, rect.width - buttonWidth * 4f - gap * 4f);
            if (nameWidth > 190f) { buttonWidth = (rect.width - 190f - gap * 4f) / 4f; nameWidth = 190f; }
            Rect nameRect = new Rect(rect.x, rect.y, nameWidth, rect.height);
            tabPresetNameBuffers[key] = Widgets.TextField(nameRect, name ?? string.Empty);
            TooltipHandler.TipRegion(nameRect, "현재 탭 설정 템플릿 이름입니다.");
            Rect copyRect = new Rect(nameRect.xMax + gap, rect.y, buttonWidth, rect.height);
            if (Widgets.ButtonText(copyRect, "복사"))
            {
                if (tabType == PresetEditorTab.CloneTargets) SaveSelectionForPreset(preset);
                copiedTabPresetSnapshot = ClonePreset(preset);
                copiedTabPresetType = key;
                Messages.Message(PresetEditorTabLabel(tabType) + " 탭 설정을 임시 복사했습니다.", MessageTypeDefOf.PositiveEvent, false);
            }
            Rect pasteRect = new Rect(copyRect.xMax + gap, rect.y, buttonWidth, rect.height);
            bool canPaste = copiedTabPresetSnapshot != null && string.Equals(copiedTabPresetType, key, StringComparison.Ordinal);
            if (Widgets.ButtonText(pasteRect, "붙여넣기"))
            {
                if (!canPaste) Messages.Message("같은 종류의 탭을 먼저 복사해야 붙여넣을 수 있습니다.", MessageTypeDefOf.RejectInput, false);
                else { ApplyPresetTabSnapshot(copiedTabPresetSnapshot, preset, tabType); Messages.Message(PresetEditorTabLabel(tabType) + " 탭 설정을 붙여넣었습니다.", MessageTypeDefOf.PositiveEvent, false); }
            }
            Rect saveRect = new Rect(pasteRect.xMax + gap, rect.y, buttonWidth, rect.height);
            if (Widgets.ButtonText(saveRect, "저장")) SavePresetTabTemplate(preset, tabType);
            Rect loadRect = new Rect(saveRect.xMax + gap, rect.y, buttonWidth, rect.height);
            if (Widgets.ButtonText(loadRect, "불러오기")) OpenPresetTabTemplateMenu(preset, tabType);
        }

        private void SavePresetTabTemplate(EquipmentDefPreset preset, PresetEditorTab tabType)
        {
            string key = tabType.ToString();
            string name = tabPresetNameBuffers.TryGetValue(key, out string buffer) ? (buffer ?? string.Empty).Trim() : string.Empty;
            if (name.Length == 0) { Messages.Message("저장할 탭 설정 이름을 입력하세요.", MessageTypeDefOf.RejectInput, false); return; }
            if (tabType == PresetEditorTab.CloneTargets) SaveSelectionForPreset(preset);
            EquipmentPresetTabPreset saved = settings.PresetTabPresets.FirstOrDefault(item =>
                string.Equals(item.TabType, key, StringComparison.Ordinal) && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
            if (saved == null) { saved = new EquipmentPresetTabPreset(); settings.PresetTabPresets.Add(saved); }
            saved.TabType = key;
            saved.Name = name;
            saved.Snapshot = ClonePreset(preset);
            mod.WriteSettings();
            Messages.Message(PresetEditorTabLabel(tabType) + " 탭 설정을 저장했습니다: " + name, MessageTypeDefOf.TaskCompletion, false);
        }

        private void OpenPresetTabTemplateMenu(EquipmentDefPreset preset, PresetEditorTab tabType)
        {
            string key = tabType.ToString();
            List<EquipmentPresetTabPreset> templates = settings.PresetTabPresets
                .Where(item => item != null && item.Snapshot != null && string.Equals(item.TabType, key, StringComparison.Ordinal))
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
            if (templates.Count == 0) { Messages.Message("이 탭에 저장된 설정이 없습니다.", MessageTypeDefOf.RejectInput, false); return; }
            var options = templates.Select(item => new FloatMenuOption(item.Name, () =>
            {
                ApplyPresetTabSnapshot(item.Snapshot, preset, tabType);
                tabPresetNameBuffers[key] = item.Name;
                mod.WriteSettings();
                Messages.Message(PresetEditorTabLabel(tabType) + " 탭 설정을 불러왔습니다: " + item.Name, MessageTypeDefOf.TaskCompletion, false);
            })).ToList();
            Find.WindowStack.Add(new FloatMenu(options, PresetEditorTabLabel(tabType) + " 설정"));
        }

        private void ApplyPresetTabSnapshot(EquipmentDefPreset source, EquipmentDefPreset target, PresetEditorTab tabType)
        {
            if (source == null || target == null) return;
            switch (tabType)
            {
                case PresetEditorTab.General:
                    target.Target = source.Target; target.Name = source.Name; target.Description = source.Description;
                    target.DefNamePrefix = source.DefNamePrefix; target.LabelSuffix = source.LabelSuffix;
                    target.OverrideDescription = source.OverrideDescription; target.CustomDescription = source.CustomDescription;
                    target.OverrideStackLimit = source.OverrideStackLimit; target.StackLimit = source.StackLimit;
                    break;
                case PresetEditorTab.Stats:
                    target.StatBases = CloneStats(source.StatBases); target.StatFactors = CloneStats(source.StatFactors); target.StatOffsets = CloneStats(source.StatOffsets);
                    break;
                case PresetEditorTab.ThingCategory:
                    target.OverrideThingCategories = source.OverrideThingCategories; target.UseLillyEquipmentPresetCategory = source.UseLillyEquipmentPresetCategory;
                    target.ThingCategoryDefNames = new List<string>(source.ThingCategoryDefNames ?? new List<string>());
                    break;
                case PresetEditorTab.TradeTags:
                    target.ReplaceTradeTags = source.ReplaceTradeTags; target.TradeTags = new List<string>(source.TradeTags ?? new List<string>());
                    break;
                case PresetEditorTab.CraftingMaterials:
                    target.OverrideCraftingCosts = source.OverrideCraftingCosts; target.CraftingCosts = CloneCraftingCosts(source.CraftingCosts);
                    craftingCostCountBuffers.Clear(); pendingCraftingMaterialDefNames.Clear();
                    break;
                case PresetEditorTab.CraftingOptions:
                    target.OverrideRecipeWorkAmount = source.OverrideRecipeWorkAmount; target.RecipeWorkAmount = source.RecipeWorkAmount;
                    target.OverrideCostStuffCount = source.OverrideCostStuffCount; target.CostStuffCount = source.CostStuffCount;
                    target.OverrideStuffCategories = source.OverrideStuffCategories; target.StuffCategoryDefNames = new List<string>(source.StuffCategoryDefNames ?? new List<string>());
                    target.RecipeUserMode = source.RecipeUserMode; target.RecipeUserDefNames = new List<string>(source.RecipeUserDefNames ?? new List<string>());
                    target.DedicatedEquipmentWorkTableDefaultInitialized = source.DedicatedEquipmentWorkTableDefaultInitialized;
                    break;
                case PresetEditorTab.Apparel:
                    target.ReplaceApparelTags = source.ReplaceApparelTags; target.ApparelTags = new List<string>(source.ApparelTags ?? new List<string>());
                    target.ReplaceBodyPartGroups = source.ReplaceBodyPartGroups; target.BodyPartGroupDefNames = new List<string>(source.BodyPartGroupDefNames ?? new List<string>());
                    target.ReplaceApparelLayers = source.ReplaceApparelLayers; target.ApparelLayerDefNames = new List<string>(source.ApparelLayerDefNames ?? new List<string>());
                    break;
                case PresetEditorTab.Weapon:
                    target.OverrideMeleePower = source.OverrideMeleePower; target.MeleePower = source.MeleePower;
                    target.OverrideMeleeArmorPenetration = source.OverrideMeleeArmorPenetration; target.MeleeArmorPenetration = source.MeleeArmorPenetration;
                    target.OverrideMeleeCooldown = source.OverrideMeleeCooldown; target.MeleeCooldown = source.MeleeCooldown;
                    target.OverrideRangedRange = source.OverrideRangedRange; target.RangedRange = source.RangedRange;
                    target.OverrideBurstShotCount = source.OverrideBurstShotCount; target.BurstShotCount = source.BurstShotCount;
                    target.OverrideRangedWarmup = source.OverrideRangedWarmup; target.RangedWarmup = source.RangedWarmup;
                    target.OverrideRangedCooldown = source.OverrideRangedCooldown; target.RangedCooldown = source.RangedCooldown;
                    break;
                case PresetEditorTab.CloneTargets:
                    target.SelectedSourceDefNames = FilterSelectionForPreset(source.SelectedSourceDefNames, target);
                    selectedSourceNames.Clear(); foreach (string defName in target.SelectedSourceDefNames) selectedSourceNames.Add(defName);
                    break;
            }
            target.EnsureDefaults();
            if (tabType == PresetEditorTab.CloneTargets) SaveSelectionForPreset(target);
            mod.WriteSettings();
        }
        private void DrawPresetGeneralSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            DrawTarget(preset, width, ref y);
            DrawTextRow("프리셋 이름", ref preset.Name, width, ref y,
                "프리셋 목록에서 구분할 이름입니다. 생성 장비의 표시 이름 자체는 바꾸지 않습니다.");
            DrawTextRow("설명", ref preset.Description, width, ref y,
                "프리셋 목록에서 용도를 알아보기 위한 메모입니다. 생성 장비 설명을 바꾸려면 아래 덮어쓰기 옵션을 사용하세요.");
            DrawTextRow("생성 DefName 접두사", ref preset.DefNamePrefix, width, ref y,
                "생성 ThingDef의 내부 이름 앞에 붙습니다. 원본 DefName과 합쳐집니다. 같은 원본에 여러 프리셋을 적용할 때 접두사를 다르게 하세요.");
            DrawTextRow("Label 접미사", ref preset.LabelSuffix, width, ref y,
                "게임에서 표시되는 생성 장비 이름 뒤에 추가할 문자열입니다.");

            Rect overrideDescriptionRect = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(overrideDescriptionRect,
                "원본 설명 대신 직접 작성한 설명 사용", ref preset.OverrideDescription);
            TooltipHandler.TipRegion(overrideDescriptionRect,
                "켜면 생성 장비 설명을 아래 내용으로 교체합니다. 끄면 원본 설명을 유지합니다.");
            y += 27f;
            if (preset.OverrideDescription)
                DrawTextRow("새 설명", ref preset.CustomDescription, width, ref y,
                    "생성 장비에 표시할 새 설명입니다. 위 옵션이 켜져 있을 때만 적용됩니다.");

            Rect stackCheckRect = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(stackCheckRect,
                "최대 중첩 수 직접 설정", ref preset.OverrideStackLimit);
            TooltipHandler.TipRegion(stackCheckRect,
                "켜면 원본 장비의 최대 스택 수를 아래 값으로 덮어씁니다. 끄면 원본 값을 유지합니다.");
            y += 26f;
            if (preset.OverrideStackLimit)
                DrawIntRow("최대 중첩 수", ref preset.StackLimit, width, ref y,
                    "같은 아이템을 인벤토리나 저장 공간의 한 스택에 모을 수 있는 최대 개수입니다. 예를 들어 75이면 한 스택에 최대 75개까지 쌓입니다. 최소값은 1입니다.");
        }

        private void DrawPresetTradeTagSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("Trade Tags", width, ref y);
            Rect tradeTagsCheck = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(tradeTagsCheck,
                "Trade Tags를 아래 목록으로 교체", ref preset.ReplaceTradeTags);
            TooltipHandler.TipRegion(tradeTagsCheck,
                "켜면 아래 선택한 Trade Tags로 원본 태그 전체를 교체합니다. 끄면 원본 태그에 선택한 태그를 추가합니다.");
            y += 26f;
            DrawStringList("Trade Tags", preset.TradeTags,
                BuildStringTagValues(false),
                ref tradeTagSearch, width, ref y);
        }

        private void DrawPresetApparelSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("의류 전용 설정", width, ref y);
            Rect apparelTagsCheck = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(apparelTagsCheck,
                "Apparel Tags 교체", ref preset.ReplaceApparelTags);
            TooltipHandler.TipRegion(apparelTagsCheck,
                "켜면 생성 의류의 Apparel Tags를 아래 선택 목록으로 교체합니다. 끄면 원본 태그를 유지합니다.");
            y += 26f;
            DrawStringList("Apparel Tags", preset.ApparelTags,
                BuildStringTagValues(true),
                ref apparelTagSearch, width, ref y);

            Rect coveredPartsCheck = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(coveredPartsCheck,
                "Covered Body Parts 교체", ref preset.ReplaceBodyPartGroups);
            TooltipHandler.TipRegion(coveredPartsCheck,
                "생성 의류가 가리는 신체 부위 그룹을 아래 선택 목록으로 교체합니다. 끄면 원본 설정을 유지합니다.");
            y += 26f;
            DrawDefList("BodyPartGroupDef", preset.BodyPartGroupDefNames,
                DefDatabase<BodyPartGroupDef>.AllDefsListForReading,
                ref bodyPartGroupSearch, width, ref y);

            Rect apparelLayersCheck = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(apparelLayersCheck,
                "Apparel Layers 교체", ref preset.ReplaceApparelLayers);
            TooltipHandler.TipRegion(apparelLayersCheck,
                "생성 의류의 ApparelLayerDef 목록을 아래 선택 항목으로 교체합니다. 끄면 원본 레이어를 유지합니다.");
            y += 26f;
            DrawDefList("ApparelLayerDef", preset.ApparelLayerDefNames,
                DefDatabase<ApparelLayerDef>.AllDefsListForReading,
                ref apparelLayerSearch, width, ref y);
            DrawManualDefNameEntry("ApparelLayerDefName 직접 추가", preset.ApparelLayerDefNames,
                ref apparelLayerManualInput, width, ref y);
        }

        private void DrawPresetWeaponSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("무기 전용 설정", width, ref y);
            DrawFloatOverride("근접 Tool 공격력", ref preset.OverrideMeleePower, ref preset.MeleePower, width, ref y,
                "복사된 무기의 모든 근접 Tool에 적용할 공격력(power)입니다.");
            DrawFloatOverride("근접 Tool 방어 관통", ref preset.OverrideMeleeArmorPenetration,
                ref preset.MeleeArmorPenetration, width, ref y,
                "복사된 무기의 모든 근접 Tool에 적용할 방어 관통 값입니다.");
            DrawFloatOverride("근접 Tool 재사용 대기", ref preset.OverrideMeleeCooldown,
                ref preset.MeleeCooldown, width, ref y,
                "복사된 무기의 모든 근접 Tool에 적용할 재사용 대기 시간(초)입니다.");
            DrawFloatOverride("원거리 사거리", ref preset.OverrideRangedRange,
                ref preset.RangedRange, width, ref y,
                "복사된 무기의 원거리 Verb에 적용할 사거리입니다. 근접 Verb에는 적용하지 않습니다.");
            DrawIntOverride("점사 횟수", ref preset.OverrideBurstShotCount,
                ref preset.BurstShotCount, width, ref y,
                "원거리 Verb 한 번의 공격에서 발사할 탄 수입니다. 최소 1입니다.");
            DrawFloatOverride("원거리 준비 시간", ref preset.OverrideRangedWarmup,
                ref preset.RangedWarmup, width, ref y,
                "원거리 Verb의 발사 전 준비 시간입니다. 단위는 초입니다.");
            DrawFloatOverride("원거리 재사용 대기", ref preset.OverrideRangedCooldown,
                ref preset.RangedCooldown, width, ref y,
                "원거리 Verb의 공격 후 기본 재사용 대기 시간입니다. 단위는 초입니다.");
        }

        private void DrawThingCategorySettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("Thing Categories", width, ref y);

            Rect inheritRect = new Rect(0f, y, width, 24f);
            if (DrawRadioButtonWithLabel(inheritRect, "원본 ThingCategory 목록 유지",
                !preset.OverrideThingCategories && !preset.UseLillyEquipmentPresetCategory))
            {
                preset.OverrideThingCategories = false;
                preset.UseLillyEquipmentPresetCategory = false;
            }
            y += 26f;

            Rect replaceRect = new Rect(0f, y, width, 24f);
            if (DrawRadioButtonWithLabel(replaceRect, "선택한 ThingCategory 목록으로 교체",
                preset.OverrideThingCategories && !preset.UseLillyEquipmentPresetCategory))
            {
                preset.OverrideThingCategories = true;
                preset.UseLillyEquipmentPresetCategory = false;
            }
            y += 26f;

            Rect ownCategoryRect = new Rect(0f, y, width, 24f);
            if (DrawRadioButtonWithLabel(ownCategoryRect,
                "Lilly_EquipmentPresetCategory 자체 카테고리 사용",
                preset.UseLillyEquipmentPresetCategory))
            {
                preset.OverrideThingCategories = false;
                preset.UseLillyEquipmentPresetCategory = true;
            }
            y += 26f;

            if (preset.OverrideThingCategories && !preset.UseLillyEquipmentPresetCategory)
                DrawDefList("ThingCategoryDef", preset.ThingCategoryDefNames,
                    DefDatabase<ThingCategoryDef>.AllDefsListForReading,
                    ref thingCategorySearch, width, ref y);
        }

        private void DrawCraftingMaterialSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("제작 재료", width, ref y);
            Rect costToggle = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(costToggle, "제작 재료를 프리셋에서 직접 설정", ref preset.OverrideCraftingCosts);
            TooltipHandler.TipRegion(costToggle,
                "켜면 원본 costList 대신 아래 재료와 수량을 사용합니다. 끄면 원본 제작 비용을 그대로 상속합니다.");
            y += 26f;

            if (preset.OverrideCraftingCosts)
            {
                for (int i = 0; i < preset.CraftingCosts.Count; i++)
                {
                    EquipmentCraftingCost entry = preset.CraftingCosts[i];
                    if (entry == null) continue;

                    ThingDef material = DefDatabase<ThingDef>.GetNamedSilentFail(entry.ThingDefName);
                    string materialLabel = material == null
                        ? "찾을 수 없는 재료 [" + entry.ThingDefName + "]"
                        : material.LabelCap.ToString() + " [" + material.defName + "]";

                    float countWidth = 76f;
                    float removeWidth = 30f;
                    float labelWidth = Mathf.Max(80f, width - countWidth - removeWidth - 10f);
                    Rect materialRect = new Rect(0f, y, labelWidth, 24f);
                    Widgets.Label(materialRect, Text.ClampTextWithEllipsis(materialRect, materialLabel));

                    Rect countRect = new Rect(materialRect.xMax + 4f, y, countWidth, 24f);
                    string bufferKey = preset.Id + ":" + entry.ThingDefName;
                    if (!craftingCostCountBuffers.TryGetValue(bufferKey, out string countBuffer))
                        countBuffer = entry.Count.ToString(CultureInfo.InvariantCulture);
                    string changedCount = Widgets.TextField(countRect, countBuffer);
                    craftingCostCountBuffers[bufferKey] = changedCount;
                    if (int.TryParse(changedCount, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count)
                        && count > 0 && count != entry.Count)
                    {
                        entry.Count = count;
                        mod.WriteSettings();
                    }
                    TooltipHandler.TipRegion(countRect, "이 재료의 필요 수량입니다. 1 이상의 정수를 입력합니다.");

                    Rect removeRect = new Rect(countRect.xMax + 4f, y, removeWidth, 24f);
                    if (Widgets.ButtonText(removeRect, "X"))
                    {
                        craftingCostCountBuffers.Remove(bufferKey);
                        preset.CraftingCosts.RemoveAt(i--);
                        mod.WriteSettings();
                    }
                    y += 27f;
                }

                if (preset.CraftingCosts.Count == 0)
                {
                    Widgets.Label(new Rect(0f, y, width, 22f),
                        "재료가 비어 있습니다. 이 설정을 적용하면 제작 비용이 0이 됩니다.");
                    y += 23f;
                }

                DrawCraftingMaterialTree(pendingCraftingMaterialDefNames, width, ref y);
                Rect addCostsRect = new Rect(0f, y, width, 25f);
                if (Widgets.ButtonText(addCostsRect,
                    "선택한 재료 추가 (" + pendingCraftingMaterialDefNames.Count + ")"))
                {
                    foreach (string defName in pendingCraftingMaterialDefNames)
                    {
                        if (!preset.CraftingCosts.Any(entry => entry != null
                            && string.Equals(entry.ThingDefName, defName, StringComparison.Ordinal)))
                            preset.CraftingCosts.Add(new EquipmentCraftingCost(defName, 1));
                    }
                    pendingCraftingMaterialDefNames.Clear();
                    mod.WriteSettings();
                }
                TooltipHandler.TipRegion(addCostsRect,
                    "위 목록에서 선택한 재료를 필요 수량 1로 추가합니다. 이미 추가된 재료는 중복되지 않습니다.");
                y += 28f;
            }
            else
            {
                Widgets.Label(new Rect(0f, y, width, 22f), "원본 장비의 제작 재료와 수량을 그대로 사용합니다.");
                y += 24f;
            }

        }

        private void DrawCraftingOptionSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("제작 작업량", width, ref y);
            DrawIntOverride("작업량 직접 설정", ref preset.OverrideRecipeWorkAmount,
                ref preset.RecipeWorkAmount, width, ref y,
                "RecipeMakerProperties.workAmount에 적용합니다. 원본 장비에 recipeMaker가 없으면 적용할 레시피도 없습니다.");

            Section("Stuff 설정", width, ref y);
            DrawNonNegativeIntOverride("costStuffCount 직접 설정", ref preset.OverrideCostStuffCount,
                ref preset.CostStuffCount, width, ref y,
                "Stuff 재료를 사용하는 장비의 기본 필요 수량입니다. 0도 설정할 수 있습니다. 난이도별 비용이 있으면 그 값에도 적용합니다.");

            Rect stuffToggle = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(stuffToggle, "stuffCategories 직접 설정", ref preset.OverrideStuffCategories);
            TooltipHandler.TipRegion(stuffToggle,
                "켜면 원본 StuffCategoryDef 목록 대신 아래에서 선택한 분류만 사용합니다. 목록을 비우면 Stuff 재료를 사용할 수 없습니다.");
            y += 26f;
            if (preset.OverrideStuffCategories)
                DrawDefList("StuffCategoryDef", preset.StuffCategoryDefNames,
                    DefDatabase<StuffCategoryDef>.AllDefsListForReading,
                    ref stuffCategorySearch, width, ref y);

            Section("레시피 제작대", width, ref y);
            DrawRecipeUserMode(preset, width, ref y);
            if (preset.RecipeUserMode == EquipmentRecipeUserMode.Add
                || preset.RecipeUserMode == EquipmentRecipeUserMode.Replace)
            {
                DrawDefList("사용할 제작대", preset.RecipeUserDefNames,
                    DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def != null && def.IsWorkTable),
                    ref recipeWorkTableSearch, width, ref y);
            }
            else if (preset.RecipeUserMode == EquipmentRecipeUserMode.None)
            {
                Widgets.Label(new Rect(0f, y, width, 24f), "이 프리셋으로 생성한 장비의 자동 제작 레시피를 생성하지 않습니다.");
                y += 25f;
            }
        }

        private List<ThingDef> GetAvailableCraftingMaterials()
        {
            return DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.category == ThingCategory.Item
                    && def.apparel == null && def.equipmentType == EquipmentType.None)
                .OrderBy(def => def.label ?? def.defName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.Ordinal).ToList();
        }

        private CraftingMaterialCategoryNode BuildCraftingMaterialCategoryNode(
            ThingCategoryDef category, HashSet<string> availableNames, HashSet<string> visited)
        {
            if (category == null || string.IsNullOrWhiteSpace(category.defName)
                || !visited.Add(category.defName)) return null;
            var node = new CraftingMaterialCategoryNode { Category = category };
            if (category.childThingDefs != null)
                node.Materials.AddRange(category.childThingDefs
                    .Where(def => def != null && availableNames.Contains(def.defName))
                    .GroupBy(def => def.defName, StringComparer.Ordinal)
                    .Select(group => group.First())
                    .OrderBy(def => def.label ?? def.defName, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(def => def.defName, StringComparer.Ordinal));
            foreach (ThingCategoryDef child in (category.childCategories ?? new List<ThingCategoryDef>())
                .Where(def => def != null)
                .OrderBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.Ordinal))
            {
                CraftingMaterialCategoryNode childNode = BuildCraftingMaterialCategoryNode(child, availableNames, visited);
                if (childNode != null) node.Children.Add(childNode);
            }
            return node;
        }

        private static bool MatchesCraftingMaterialCategory(ThingCategoryDef category, string search)
        {
            return category != null && !string.IsNullOrWhiteSpace(search)
                && ((category.label ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                    || (category.defName ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static bool MatchesCraftingMaterial(ThingDef def, string search)
        {
            if (def == null) return false;
            if (string.IsNullOrWhiteSpace(search)) return true;
            return (def.label ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                || (def.defName ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                || (def.modContentPack?.Name ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                || (def.modContentPack?.PackageId ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static int CountCraftingMaterialMatches(
            CraftingMaterialCategoryNode node, string search, bool inherited)
        {
            if (node == null) return 0;
            bool all = inherited || MatchesCraftingMaterialCategory(node.Category, search);
            int count = node.Materials.Count(def => all || MatchesCraftingMaterial(def, search));
            foreach (CraftingMaterialCategoryNode child in node.Children)
                count += CountCraftingMaterialMatches(child, search, all);
            return count;
        }

        private static int CountSelectedCraftingMaterialMatches(
            CraftingMaterialCategoryNode node, string search, HashSet<string> selected, bool inherited)
        {
            if (node == null) return 0;
            bool all = inherited || MatchesCraftingMaterialCategory(node.Category, search);
            int count = node.Materials.Count(def =>
                (all || MatchesCraftingMaterial(def, search)) && selected.Contains(def.defName));
            foreach (CraftingMaterialCategoryNode child in node.Children)
                count += CountSelectedCraftingMaterialMatches(child, search, selected, all);
            return count;
        }

        private void DrawCraftingMaterialTree(List<string> selected, float width, ref float y)
        {
            selected ??= new List<string>();
            var selectedSet = new HashSet<string>(selected, StringComparer.Ordinal);
            List<ThingDef> available = GetAvailableCraftingMaterials();
            var availableNames = new HashSet<string>(available.Select(def => def.defName), StringComparer.Ordinal);
            string search = (craftingMaterialSearch ?? string.Empty).Trim();

            Rect heading = new Rect(0f, y, width - 154f, 22f);
            Widgets.Label(heading, "추가할 제작 재료 후보 (" + selectedSet.Count + " / " + available.Count + ")");
            TooltipHandler.TipRegion(heading, "게임의 ThingCategoryDef 상위·하위 분류에 따라 재료 후보를 표시합니다.");
            Rect selectAll = new Rect(width - 150f, y, 73f, 22f);
            if (Widgets.ButtonText(selectAll, "전체 선택"))
                foreach (ThingDef item in available.Where(def => MatchesCraftingMaterial(def, search))) selectedSet.Add(item.defName);
            Rect deselectAll = new Rect(width - 73f, y, 73f, 22f);
            if (Widgets.ButtonText(deselectAll, "선택 해제"))
                foreach (ThingDef item in available.Where(def => MatchesCraftingMaterial(def, search))) selectedSet.Remove(item.defName);
            y += 23f;

            DrawOptionListActionBar("Def|추가할 제작 재료 후보", selectedSet, selected, width, ref y);
            Rect searchRect = new Rect(0f, y, width, 23f);
            craftingMaterialSearch = Widgets.TextField(searchRect, craftingMaterialSearch ?? string.Empty);
            TooltipHandler.TipRegion(searchRect, "재료명, DefName, 출처 모드 또는 PackageId를 검색합니다. 분류명을 검색하면 하위 재료도 표시합니다.");
            y += 26f;
            search = (craftingMaterialSearch ?? string.Empty).Trim();

            List<ThingCategoryDef> categories = DefDatabase<ThingCategoryDef>.AllDefsListForReading
                .Where(def => def != null).OrderBy(def => def.defName, StringComparer.Ordinal).ToList();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var roots = new List<CraftingMaterialCategoryNode>();
            foreach (ThingCategoryDef root in categories.Where(def => def.parent == null)
                .OrderBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.Ordinal))
            {
                CraftingMaterialCategoryNode node = BuildCraftingMaterialCategoryNode(root, availableNames, visited);
                if (node != null) roots.Add(node);
            }
            foreach (ThingCategoryDef category in categories.Where(def => !visited.Contains(def.defName)))
            {
                CraftingMaterialCategoryNode node = BuildCraftingMaterialCategoryNode(category, availableNames, visited);
                if (node != null) roots.Add(node);
            }

            var categorized = new HashSet<string>(StringComparer.Ordinal);
            foreach (CraftingMaterialCategoryNode root in roots)
            {
                DrawCraftingMaterialCategory(root, selectedSet, search, width, ref y, 0, false);
                CollectCraftingMaterialNames(root, categorized);
            }

            List<ThingDef> loose = available.Where(def => !categorized.Contains(def.defName)
                && MatchesCraftingMaterial(def, search)).ToList();
            DrawCraftingMaterialLooseItems("분류 없음", loose, selectedSet, width, ref y, "CraftingMaterials|Uncategorized");

            List<string> missing = selectedSet.Where(name => !availableNames.Contains(name))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
            if (missing.Count > 0)
            {
                const string key = "CraftingMaterials|Missing";
                bool collapsed = collapsedCraftingMaterialCategories.Contains(key);
                Rect header = new Rect(0f, y, width, 23f);
                if (Widgets.ButtonText(header, (collapsed ? "▶ " : "▼ ") + "저장된 항목 (현재 Def 없음) (" + missing.Count + ")"))
                {
                    if (collapsed) collapsedCraftingMaterialCategories.Remove(key);
                    else collapsedCraftingMaterialCategories.Add(key);
                }
                y += 24f;
                if (!collapsed)
                {
                    foreach (string name in missing)
                    {
                        bool active = selectedSet.Contains(name);
                        DrawCheckboxWithLabel(new Rect(12f, y, width - 12f, 22f), name, ref active);
                        if (active) selectedSet.Add(name);
                        else selectedSet.Remove(name);
                        y += 23f;
                    }
                }
            }
            selected.Clear();
            selected.AddRange(selectedSet.OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
            y += 5f;
        }

        private static void CollectCraftingMaterialNames(
            CraftingMaterialCategoryNode node, HashSet<string> names)
        {
            if (node == null) return;
            foreach (ThingDef item in node.Materials) names.Add(item.defName);
            foreach (CraftingMaterialCategoryNode child in node.Children)
                CollectCraftingMaterialNames(child, names);
        }

        private void DrawCraftingMaterialCategory(
            CraftingMaterialCategoryNode node, HashSet<string> selected, string search,
            float width, ref float y, int depth, bool inherited)
        {
            bool includeAll = inherited || MatchesCraftingMaterialCategory(node.Category, search);
            int count = CountCraftingMaterialMatches(node, search, inherited);
            if (count == 0) return;
            int selectedCount = CountSelectedCraftingMaterialMatches(node, search, selected, inherited);
            string key = "CraftingMaterials|" + node.Category.defName;
            bool collapsed = collapsedCraftingMaterialCategories.Contains(key);
            float indent = Mathf.Min(depth * 14f, width * 0.25f);
            Rect header = new Rect(indent, y, Mathf.Max(60f, width - indent), 24f);
            string label = (collapsed ? "▶ " : "▼ ") + node.Category.LabelCap
                + " (" + count + ")" + (selectedCount > 0 ? " · 선택 " + selectedCount : "");
            if (Widgets.ButtonText(header, Text.ClampTextWithEllipsis(header, label)))
            {
                if (collapsed) collapsedCraftingMaterialCategories.Remove(key);
                else collapsedCraftingMaterialCategories.Add(key);
            }
            TooltipHandler.TipRegion(header, "ThingCategoryDef: " + node.Category.defName
                + "\n하위 재료 수: " + count + "\n선택 수: " + selectedCount
                + "\n클릭하여 분류를 접거나 펼칩니다.");
            y += 25f;
            if (collapsed) return;

            List<ThingDef> direct = node.Materials
                .Where(def => includeAll || MatchesCraftingMaterial(def, search)).ToList();
            foreach (var group in direct
                .GroupBy(def => def.modContentPack?.PackageId ?? "__CORE__", StringComparer.Ordinal)
                .OrderBy(group => group.First().modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal))
            {
                DrawCraftingMaterialModGroup(node.Category, group.ToList(), selected, width, ref y, depth + 1);
            }
            foreach (CraftingMaterialCategoryNode child in node.Children)
                DrawCraftingMaterialCategory(child, selected, search, width, ref y, depth + 1, includeAll);
        }

        private void DrawCraftingMaterialModGroup(
            ThingCategoryDef category, List<ThingDef> materials, HashSet<string> selected,
            float width, ref float y, int depth)
        {
            if (materials == null || materials.Count == 0) return;
            string modKey = materials[0].modContentPack?.PackageId ?? "__CORE__";
            string modLabel = materials[0].modContentPack?.Name ?? "Core";
            string key = "CraftingMaterialsMod|" + category.defName + "|" + modKey;
            bool collapsed = collapsedOptionGroups.Contains(key);
            int selectedCount = materials.Count(def => selected.Contains(def.defName));
            float indent = Mathf.Min(depth * 14f, width * 0.30f);
            const float actionWidth = 68f;
            const float gap = 3f;
            float labelWidth = Mathf.Max(45f, width - indent - actionWidth * 2f - gap * 2f);
            Rect labelRect = new Rect(indent, y, labelWidth, 22f);
            string label = (collapsed ? "▶ " : "▼ ") + modLabel
                + " (" + materials.Count + ")" + (selectedCount > 0 ? " · 선택 " + selectedCount : "");
            if (Widgets.ButtonText(labelRect, Text.ClampTextWithEllipsis(labelRect, label)))
            {
                if (collapsed) collapsedOptionGroups.Remove(key);
                else collapsedOptionGroups.Add(key);
            }
            TooltipHandler.TipRegion(labelRect, "출처 모드: " + modLabel
                + (modKey == "__CORE__" ? "" : "\nPackageId: " + modKey));
            Rect selectRect = new Rect(labelRect.xMax + gap, y, actionWidth, 22f);
            if (Widgets.ButtonText(selectRect, "모두 선택"))
                foreach (ThingDef item in materials) selected.Add(item.defName);
            Rect deselectRect = new Rect(selectRect.xMax + gap, y, actionWidth, 22f);
            if (Widgets.ButtonText(deselectRect, "선택 해제"))
                foreach (ThingDef item in materials) selected.Remove(item.defName);
            y += 23f;
            if (collapsed) return;
            foreach (ThingDef material in materials)
            {
                bool active = selected.Contains(material.defName);
                float itemIndent = Mathf.Min(indent + 12f, width * 0.30f);
                Rect itemRect = new Rect(itemIndent, y, Mathf.Max(50f, width - itemIndent), 22f);
                DrawCheckboxWithLabel(itemRect, material.LabelCap + " [" + material.defName + "]", ref active);
                TooltipHandler.TipRegion(itemRect, "재료: " + material.LabelCap
                    + "\nDefName: " + material.defName
                    + "\nThingCategory: " + category.LabelCap
                    + "\n출처 모드: " + modLabel
                    + (modKey == "__CORE__" ? "" : "\nPackageId: " + modKey));
                if (active) selected.Add(material.defName);
                else selected.Remove(material.defName);
                y += 23f;
            }
        }

        private void DrawCraftingMaterialLooseItems(
            string label, List<ThingDef> materials, HashSet<string> selected,
            float width, ref float y, string key)
        {
            if (materials == null || materials.Count == 0) return;
            bool collapsed = collapsedCraftingMaterialCategories.Contains(key);
            int selectedCount = materials.Count(def => selected.Contains(def.defName));
            Rect header = new Rect(0f, y, width, 23f);
            if (Widgets.ButtonText(header, (collapsed ? "▶ " : "▼ ") + label
                + " (" + materials.Count + ")" + (selectedCount > 0 ? " · 선택 " + selectedCount : "")))
            {
                if (collapsed) collapsedCraftingMaterialCategories.Remove(key);
                else collapsedCraftingMaterialCategories.Add(key);
            }
            y += 24f;
            if (collapsed) return;
            foreach (ThingDef item in materials)
            {
                bool active = selected.Contains(item.defName);
                DrawCheckboxWithLabel(new Rect(12f, y, width - 12f, 22f),
                    item.LabelCap + " [" + item.defName + "]", ref active);
                if (active) selected.Add(item.defName);
                else selected.Remove(item.defName);
                y += 23f;
            }
        }



        private void DrawRecipeUserMode(EquipmentDefPreset preset, float width, ref float y)
        {
            EquipmentRecipeUserMode[] modes =
            {
                EquipmentRecipeUserMode.KeepOriginal,
                EquipmentRecipeUserMode.Add,
                EquipmentRecipeUserMode.Replace,
                EquipmentRecipeUserMode.None
            };
            string[] labels =
            {
                "원본 제작대 유지",
                "선택한 제작대 추가",
                "선택한 제작대로 교체",
                "레시피 생성 안 함"
            };
            string[] tooltips =
            {
                "원본 recipeMaker.recipeUsers 목록을 그대로 유지합니다.",
                "선택한 제작대를 원본 제작대 목록에 추가합니다.",
                "선택한 제작대만 사용하도록 원본 제작대 목록을 교체합니다. 선택을 비우면 제작대 제한이 없는 레시피가 됩니다.",
                "recipeMaker를 제거해 복제 장비의 자동 제작 레시피를 생성하지 않습니다."
            };

            float gap = 6f;
            float cellWidth = (width - gap) / 2f;
            for (int i = 0; i < modes.Length; i++)
            {
                int column = i % 2;
                int row = i / 2;
                Rect modeRect = new Rect(column * (cellWidth + gap), y + row * 25f, cellWidth, 23f);
                if (DrawRadioButtonWithLabel(modeRect, labels[i], preset.RecipeUserMode == modes[i]))
                    preset.RecipeUserMode = modes[i];
                TooltipHandler.TipRegion(modeRect, tooltips[i]);
            }
            y += 52f;
        }

        private void DrawTextRow(string label, ref string value, float width, ref float y, string tooltip)
        {
            Rect rowRect = new Rect(0f, y, width, 23f);
            Widgets.Label(new Rect(0f, y, 145f, 23f), label);
            value = Widgets.TextField(new Rect(150f, y, Mathf.Max(60f, width - 150f), 23f), value ?? "");
            TooltipHandler.TipRegion(rowRect, tooltip);
            y += 28f;
        }

        private void DrawTarget(EquipmentDefPreset preset, float width, ref float y)
        {
            Rect targetHeaderRect = new Rect(0f, y, width, 23f);
            Widgets.Label(new Rect(0f, y, 145f, 23f), "적용 장비 유형");
            TooltipHandler.TipRegion(targetHeaderRect, "이 프리셋을 적용할 원본 장비 종류를 제한합니다.");
            float x = 150f;
            foreach (EquipmentPresetTarget target in Enum.GetValues(typeof(EquipmentPresetTarget)))
            {
                float w = target == EquipmentPresetTarget.AnyEquipment ? 105f : 78f;
                Rect targetRect = new Rect(x, y, w, 23f);
                if (DrawRadioButtonWithLabel(targetRect, TargetLabel(target), preset.Target == target))
                    preset.Target = target;
                TooltipHandler.TipRegion(targetRect, target == EquipmentPresetTarget.AnyEquipment
                    ? "의류와 무기 모두에 적용할 수 있습니다."
                    : target == EquipmentPresetTarget.Apparel ? "의류 장비에만 적용합니다." : "무기 장비에만 적용합니다.");
                x += w + 3f;
            }
            y += 28f;
        }

        private void DrawIntRow(string label, ref int value, float width, ref float y, string tooltip)
        {
            Rect rowRect = new Rect(0f, y, width, 23f);
            Widgets.Label(new Rect(0f, y, 145f, 23f), label);
            string input = Widgets.TextField(new Rect(150f, y, 100f, 23f),
                value.ToString(CultureInfo.InvariantCulture));
            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                value = Math.Max(1, parsed);
            TooltipHandler.TipRegion(rowRect, tooltip);
            y += 28f;
        }

        private void Section(string label, float width, ref float y)
        {
            Widgets.DrawLineHorizontal(0f, y + 3f, width);
            y += 7f;
            Rect sectionRect = new Rect(0f, y, width, 24f);
            Widgets.Label(sectionRect, label);
            TooltipHandler.TipRegion(sectionRect,
                label == "의류 전용 설정"
                    ? "의류의 태그, 가리는 신체 부위 및 Apparel Layer를 설정합니다."
                    : label == "무기 전용 설정"
                        ? "무기의 근접 Tool과 원거리 Verb 수치를 설정합니다."
                        : "장비 공통 스탯과 거래 태그를 설정합니다.");
            y += 26f;
        }


        private void DrawStatSettingsTable(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("공통 스탯", width, ref y);
            float actionGap = 4f;
            float templateNameWidth = Mathf.Min(180f, width * 0.34f);
            float actionWidth = Mathf.Max(42f, (width - templateNameWidth - actionGap * 4f) / 4f);
            Rect nameRect = new Rect(0f, y, templateNameWidth, 23f);
            commonStatPresetName = Widgets.TextField(nameRect, commonStatPresetName ?? "");
            TooltipHandler.TipRegion(nameRect, "저장하거나 불러올 공통 스탯 템플릿 이름입니다.");

            float actionX = nameRect.xMax + actionGap;
            Rect copyRect = new Rect(actionX, y, actionWidth, 23f);
            if (Widgets.ButtonText(copyRect, "복사")) CopyCommonStats(preset);
            TooltipHandler.TipRegion(copyRect, "현재 프리셋의 Base / Factor / Offset 전체를 임시 복사합니다.");

            actionX += actionWidth + actionGap;
            Rect pasteRect = new Rect(actionX, y, actionWidth, 23f);
            if (Widgets.ButtonText(pasteRect, "붙여넣기")) PasteCommonStats(preset);
            TooltipHandler.TipRegion(pasteRect, "임시 복사한 공통 스탯을 현재 프리셋에 덮어씁니다.");

            actionX += actionWidth + actionGap;
            Rect saveRect = new Rect(actionX, y, actionWidth, 23f);
            if (Widgets.ButtonText(saveRect, "저장")) SaveCommonStatPreset(preset);
            TooltipHandler.TipRegion(saveRect, "이름을 지정해 현재 공통 스탯을 재사용 가능한 템플릿으로 저장합니다.");

            actionX += actionWidth + actionGap;
            Rect loadRect = new Rect(actionX, y, actionWidth, 23f);
            if (Widgets.ButtonText(loadRect, "불러오기")) OpenCommonStatPresetMenu(preset);
            TooltipHandler.TipRegion(loadRect, "저장된 공통 스탯 템플릿을 현재 프리셋에 불러옵니다.");

            y += 27f;
            Rect searchRect = new Rect(0f, y, Mathf.Min(320f, width * 0.38f), 23f);
            statSearch = Widgets.TextField(searchRect, statSearch ?? "");
            TooltipHandler.TipRegion(searchRect, "번역된 표시 이름, StatDefName 또는 설명으로 스탯을 검색합니다.");

            Rect modRect = new Rect(searchRect.xMax + 6f, y, Mathf.Min(220f, width * 0.25f), 23f);
            if (Widgets.ButtonText(modRect, GetSelectedStatModLabel() + " ▼")) OpenStatModMenu();
            TooltipHandler.TipRegion(modRect, "StatDef를 정의한 출처 모드별로 목록을 필터링합니다.");

            Rect summaryRect = new Rect(modRect.xMax + 8f, y, Mathf.Max(0f, width - modRect.xMax - 8f), 23f);
            Widgets.Label(summaryRect,
                "전체 " + DefDatabase<StatDef>.AllDefsListForReading.Count
                + " · Base " + CountEnabledEntries(preset.StatBases)
                + " · Factor " + CountEnabledEntries(preset.StatFactors)
                + " · Offset " + CountEnabledEntries(preset.StatOffsets));
            TooltipHandler.TipRegion(summaryRect, "현재 프리셋에서 활성화된 Base / Factor / Offset 항목 수입니다.");
            y += 27f;

            const float gap = 3f;
            float unit = Mathf.Max(1f, (width - gap * 3f) / 6f);
            float nameWidth = unit * 3f;
            float valueWidth = unit;
            Rect baseHeader = new Rect(0f, y, valueWidth, 25f);
            Rect factorHeader = new Rect(valueWidth + gap, y, valueWidth, 25f);
            Rect offsetHeader = new Rect((valueWidth + gap) * 2f, y, valueWidth, 25f);
            Rect nameHeader = new Rect((valueWidth + gap) * 3f, y, nameWidth, 25f);
            Widgets.Label(baseHeader, "Base");
            Widgets.Label(factorHeader, "Factor");
            Widgets.Label(offsetHeader, "Offset");
            Widgets.Label(nameHeader, "Stat 항목명");
            TooltipHandler.TipRegion(baseHeader, "체크한 기본 StatDef 값을 ThingDef.statBases에 적용합니다.");
            TooltipHandler.TipRegion(factorHeader, "체크한 StatDef의 곱셈 배율을 Stat Factor 확장 설정으로 저장합니다.");
            TooltipHandler.TipRegion(offsetHeader, "체크한 착용 시 보정값을 ThingDef.equippedStatOffsets에 적용합니다.");
            TooltipHandler.TipRegion(nameHeader, "마우스를 올리면 StatDefName과 설명을 확인할 수 있습니다.");
            y += 25f;

            foreach (PresetStatCategory group in BuildPresetStatCategories(preset))
            {
                bool collapsed = collapsedStatCategories.Contains(group.Key);
                const float headerHeight = 27f;
                const float resetWidth = 54f;
                Rect header = new Rect(0f, y, Mathf.Max(40f, width - resetWidth - 4f), headerHeight);
                string text = (collapsed ? "▶ " : "▼ ") + group.Label
                    + " (" + group.StatDefNames.Count + ")"
                    + "  Base " + group.BaseEnabled
                    + " / Factor " + group.FactorEnabled
                    + " / Offset " + group.OffsetEnabled;
                if (Widgets.ButtonText(header, Text.ClampTextWithEllipsis(header, text)))
                {
                    if (collapsedStatCategories.Contains(group.Key)) collapsedStatCategories.Remove(group.Key);
                    else collapsedStatCategories.Add(group.Key);
                }
                TooltipHandler.TipRegion(header,
                    "StatCategoryDef: " + (group.DefName ?? "미분류")
                    + "\n항목 수: " + group.StatDefNames.Count
                    + "\n활성 Base: " + group.BaseEnabled
                    + "\n활성 Factor: " + group.FactorEnabled
                    + "\n활성 Offset: " + group.OffsetEnabled
                    + "\n클릭하여 접거나 펼칩니다.");
                Rect reset = new Rect(header.xMax + 4f, y, resetWidth, headerHeight);
                if (Widgets.ButtonText(reset, "초기화")) ResetPresetStatCategory(preset, group);
                TooltipHandler.TipRegion(reset, group.Label + " 분류의 Base / Factor / Offset을 기본값으로 초기화하고 비활성화합니다.");
                y += headerHeight;

                if (!collapsed)
                    foreach (string name in group.StatDefNames)
                        DrawPresetStatRow(preset, name, width, nameWidth, valueWidth, gap, ref y);
            }
            y += 6f;
        }

        private void CopyCommonStats(EquipmentDefPreset preset)
        {
            if (preset == null) return;
            copiedStatBases = CloneStats(preset.StatBases);
            copiedStatFactors = CloneStats(preset.StatFactors);
            copiedStatOffsets = CloneStats(preset.StatOffsets);
            hasCopiedCommonStats = true;
            Messages.Message("공통 스탯을 임시 복사했습니다.", MessageTypeDefOf.PositiveEvent, false);
        }

        private void PasteCommonStats(EquipmentDefPreset preset)
        {
            if (preset == null || !hasCopiedCommonStats)
            {
                Messages.Message("먼저 공통 스탯을 복사하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            preset.StatBases = CloneStats(copiedStatBases);
            preset.StatFactors = CloneStats(copiedStatFactors);
            preset.StatOffsets = CloneStats(copiedStatOffsets);
            statNumericBuffers.Clear();
            mod.WriteSettings();
        }

        private void SaveCommonStatPreset(EquipmentDefPreset preset)
        {
            string name = (commonStatPresetName ?? string.Empty).Trim();
            if (preset == null || name.Length == 0)
            {
                Messages.Message("공통 스탯 템플릿 이름을 입력하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            EquipmentCommonStatPreset saved = settings.CommonStatPresets.FirstOrDefault(item =>
                string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
            if (saved == null)
            {
                saved = new EquipmentCommonStatPreset();
                settings.CommonStatPresets.Add(saved);
            }

            saved.Name = name;
            saved.StatBases = CloneStats(preset.StatBases);
            saved.StatFactors = CloneStats(preset.StatFactors);
            saved.StatOffsets = CloneStats(preset.StatOffsets);
            mod.WriteSettings();
            Messages.Message("공통 스탯 템플릿을 저장했습니다: " + name, MessageTypeDefOf.PositiveEvent, false);
        }

        private void OpenCommonStatPresetMenu(EquipmentDefPreset preset)
        {
            if (settings.CommonStatPresets.Count == 0)
            {
                Messages.Message("저장된 공통 스탯 템플릿이 없습니다.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            var options = settings.CommonStatPresets
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Select(item => new FloatMenuOption(
                    item.Name + " (Base " + CountEnabledEntries(item.StatBases)
                    + " / Factor " + CountEnabledEntries(item.StatFactors)
                    + " / Offset " + CountEnabledEntries(item.StatOffsets) + ")",
                    () =>
                    {
                        preset.StatBases = CloneStats(item.StatBases);
                        preset.StatFactors = CloneStats(item.StatFactors);
                        preset.StatOffsets = CloneStats(item.StatOffsets);
                        commonStatPresetName = item.Name;
                        statNumericBuffers.Clear();
                        mod.WriteSettings();
                    }))
                .ToList();

            Find.WindowStack.Add(new FloatMenu(options, "공통 스탯 템플릿"));
        }

        private List<PresetStatCategory> BuildPresetStatCategories(EquipmentDefPreset preset)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (StatDef stat in DefDatabase<StatDef>.AllDefsListForReading)
                if (stat != null) names.Add(stat.defName);
            foreach (EquipmentStatOverride entry in preset.StatBases.Concat(preset.StatFactors).Concat(preset.StatOffsets))
                if (entry != null && !string.IsNullOrWhiteSpace(entry.StatDefName)) names.Add(entry.StatDefName);

            var groups = new Dictionary<string, PresetStatCategory>(StringComparer.Ordinal);
            foreach (string name in names)
            {
                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(name);
                if (!IsStatVisible(stat, name)) continue;
                StatCategoryDef category = stat?.category;
                string key = category?.defName ?? "__UNCLASSIFIED_STAT_CATEGORY__";
                if (!groups.TryGetValue(key, out PresetStatCategory group))
                {
                    group = new PresetStatCategory
                    {
                        Key = key,
                        DefName = category?.defName,
                        Label = category == null ? "미분류" : category.LabelCap.ToString(),
                        DisplayOrder = category?.displayOrder ?? int.MaxValue
                    };
                    groups.Add(key, group);
                }
                group.StatDefNames.Add(name);
                if (FindStatEntry(preset.StatBases, name)?.Enabled == true) group.BaseEnabled++;
                if (FindStatEntry(preset.StatFactors, name)?.Enabled == true) group.FactorEnabled++;
                if (FindStatEntry(preset.StatOffsets, name)?.Enabled == true) group.OffsetEnabled++;
            }

            foreach (PresetStatCategory group in groups.Values)
            {
                group.StatDefNames.Sort((aName, bName) =>
                {
                    StatDef a = DefDatabase<StatDef>.GetNamedSilentFail(aName);
                    StatDef b = DefDatabase<StatDef>.GetNamedSilentFail(bName);
                    int cmp = string.Compare(a?.LabelCap.ToString() ?? aName,
                        b?.LabelCap.ToString() ?? bName, StringComparison.OrdinalIgnoreCase);
                    return cmp != 0 ? cmp : string.Compare(aName, bName, StringComparison.OrdinalIgnoreCase);
                });
            }
            return groups.Values.OrderBy(group => group.DisplayOrder)
                .ThenBy(group => group.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal).ToList();
        }

        private bool IsStatVisible(StatDef stat, string name)
        {
            if (!string.Equals(selectedStatModFilter, AllStatModsFilter, StringComparison.Ordinal)
                && (stat == null || !string.Equals(GetStatModKey(stat), selectedStatModFilter, StringComparison.Ordinal)))
                return false;
            string query = (statSearch ?? string.Empty).Trim();
            if (query.Length == 0) return true;
            string label = stat?.LabelCap.ToString() ?? name;
            string description = stat?.description ?? string.Empty;
            return label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || description.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void OpenStatModMenu()
        {
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption("전체 모드", () => { selectedStatModFilter = AllStatModsFilter; editorScrollByTab[PresetEditorTab.Stats] = Vector2.zero; })
            };
            var mods = DefDatabase<StatDef>.AllDefsListForReading.Where(stat => stat != null)
                .Select(stat => new { Key = GetStatModKey(stat), Label = GetStatModLabel(stat) })
                .GroupBy(item => item.Key, StringComparer.Ordinal).Select(group => group.First())
                .OrderBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Key, StringComparer.Ordinal).ToList();
            foreach (var item in mods)
            {
                string key = item.Key;
                string label = item.Label;
                options.Add(new FloatMenuOption(label, () => { selectedStatModFilter = key; editorScrollByTab[PresetEditorTab.Stats] = Vector2.zero; }));
            }
            Find.WindowStack.Add(new FloatMenu(options, "StatDef 출처 모드"));
        }

        private string GetSelectedStatModLabel()
        {
            if (string.Equals(selectedStatModFilter, AllStatModsFilter, StringComparison.Ordinal)) return "전체 모드";
            StatDef stat = DefDatabase<StatDef>.AllDefsListForReading.FirstOrDefault(item => item != null
                && string.Equals(GetStatModKey(item), selectedStatModFilter, StringComparison.Ordinal));
            return stat == null ? selectedStatModFilter : GetStatModLabel(stat);
        }

        private static string GetStatModKey(StatDef stat)
        {
            string packageId = stat?.modContentPack?.PackageId;
            return string.IsNullOrWhiteSpace(packageId) ? stat?.modContentPack?.Name ?? "Ludeon.Core" : packageId;
        }

        private static string GetStatModLabel(StatDef stat)
        {
            string name = stat?.modContentPack?.Name;
            if (string.IsNullOrWhiteSpace(name)) name = "Core";
            string packageId = stat?.modContentPack?.PackageId;
            return string.IsNullOrWhiteSpace(packageId) ? name : name + " [" + packageId + "]";
        }

        private static int CountEnabledEntries(List<EquipmentStatOverride> entries)
        {
            return (entries ?? new List<EquipmentStatOverride>()).Count(entry => entry != null && entry.Enabled);
        }

        private static EquipmentStatOverride FindStatEntry(List<EquipmentStatOverride> entries, string name)
        {
            return (entries ?? new List<EquipmentStatOverride>())
                .FirstOrDefault(entry => entry != null && string.Equals(entry.StatDefName, name, StringComparison.Ordinal));
        }

        private void DrawPresetStatRow(
            EquipmentDefPreset preset, string name, float width, float nameWidth,
            float valueWidth, float gap, ref float y)
        {
            float rowY = y;
            Rect wholeRow = new Rect(0f, rowY, width, 32f);
            float x = 0f;
            DrawPresetStatCell(wholeRow, new Rect(x, rowY, valueWidth, 32f), preset.StatBases, name, "Base", 0f, "Base");
            x += valueWidth + gap;
            DrawPresetStatCell(wholeRow, new Rect(x, rowY, valueWidth, 32f), preset.StatFactors, name, "Factor", 1f, "Factor");
            x += valueWidth + gap;
            DrawPresetStatCell(wholeRow, new Rect(x, rowY, valueWidth, 32f), preset.StatOffsets, name, "Offset", 0f, "Offset");

            StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(name);
            string label = stat?.LabelCap.ToString() ?? name;
            Rect labelRect = new Rect(x + valueWidth + gap, rowY, nameWidth, 32f);
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            bool oldWrap = Text.WordWrap;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, label));
            Text.WordWrap = oldWrap;
            Text.Anchor = oldAnchor;
            Text.Font = oldFont;
            TooltipHandler.TipRegion(labelRect,
                "표시 이름: " + label + "\nStatDefName: " + name + "\n\n" + (stat?.description ?? ""));
            y += 34f;
        }

        private void DrawPresetStatCell(
            Rect wholeRow, Rect cell, List<EquipmentStatOverride> entries,
            string name, string key, float defaultValue, string title)
        {
            EquipmentStatOverride entry = FindStatEntry(entries, name);
            bool enabled = entry?.Enabled ?? false;
            Rect checkboxRect = new Rect(cell.x + 1f, cell.y + 6f, 20f, 20f);
            Widgets.Checkbox(new Vector2(checkboxRect.x, checkboxRect.y), ref enabled, 20f);
            if (entry == null && enabled)
            {
                entry = new EquipmentStatOverride(name, defaultValue) { Enabled = true };
                entries.Add(entry);
            }
            else if (entry != null) entry.Enabled = enabled;

            string bufferKey = key + ":" + name;
            if (!statNumericBuffers.TryGetValue(bufferKey, out string buffer))
                buffer = (entry?.Value ?? defaultValue).ToString("0.###", CultureInfo.InvariantCulture);

            Rect valueRect = new Rect(cell.x + 24f, cell.y + 4f, Mathf.Max(25f, cell.width - 26f), 24f);
            GUI.SetNextControlName("LillyEquipmentDefPresetCreator_" + key + "_" + name);
            string changed = Widgets.TextField(valueRect, buffer);
            statNumericBuffers[bufferKey] = changed;

            if (float.TryParse(changed, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                && !float.IsNaN(parsed) && !float.IsInfinity(parsed))
            {
                if (entry == null && (enabled || Math.Abs(parsed - defaultValue) > 0.000001f))
                {
                    entry = new EquipmentStatOverride(name, parsed) { Enabled = enabled };
                    entries.Add(entry);
                }
                else if (entry != null) entry.Value = parsed;
            }

            TooltipHandler.TipRegion(wholeRow,
                title + "\nStatDefName: " + name
                + "\n체크와 숫자는 같은 행의 다른 Base / Factor / Offset 설정과 독립적으로 저장됩니다.");
        }

        private void ResetPresetStatCategory(EquipmentDefPreset preset, PresetStatCategory group)
        {
            foreach (string name in group.StatDefNames)
            {
                RemoveStatEntry(preset.StatBases, name);
                RemoveStatEntry(preset.StatFactors, name);
                RemoveStatEntry(preset.StatOffsets, name);
                statNumericBuffers.Remove("Base:" + name);
                statNumericBuffers.Remove("Factor:" + name);
                statNumericBuffers.Remove("Offset:" + name);
            }
            mod.WriteSettings();
        }

        private static void RemoveStatEntry(List<EquipmentStatOverride> entries, string name)
        {
            entries.RemoveAll(entry => entry == null || string.Equals(entry.StatDefName, name, StringComparison.Ordinal));
        }

        private sealed class PresetStatCategory
        {
            public string Key;
            public string DefName;
            public string Label;
            public int DisplayOrder;
            public readonly List<string> StatDefNames = new List<string>();
            public int BaseEnabled;
            public int FactorEnabled;
            public int OffsetEnabled;
        }

        private const string SavedOnlyGroupKey = "__SAVED_ONLY__";

        private sealed class ModGroupedValue
        {
            public string ModKey;
            public string ModLabel;
            public string PackageId;
            public string Value;
            public string DisplayLabel;
            public string Detail;
        }

        private static void DrawCheckboxWithLabel(Rect rect, string label, ref bool value)
        {
            Rect checkboxRect = new Rect(rect.x + 2f, rect.y + (rect.height - 20f) * 0.5f, 20f, 20f);
            Widgets.Checkbox(new Vector2(checkboxRect.x, checkboxRect.y), ref value, 20f);

            Rect labelRect = new Rect(rect.x + 27f, rect.y, Mathf.Max(0f, rect.width - 27f), rect.height);
            Widgets.Label(labelRect, label);
            if (Widgets.ButtonInvisible(labelRect))
                value = !value;
        }

        private static bool DrawRadioButtonWithLabel(Rect rect, string label, bool chosen)
        {
            Rect radioRect = new Rect(rect.x + 1f, rect.y + (rect.height - 24f) * 0.5f, 24f, 24f);
            bool clicked = Widgets.RadioButton(new Vector2(radioRect.x, radioRect.y), chosen);

            Rect labelRect = new Rect(rect.x + 28f, rect.y, Mathf.Max(0f, rect.width - 28f), rect.height);
            Widgets.Label(labelRect, label);
            if (Widgets.ButtonInvisible(labelRect))
                clicked = true;
            return clicked;
        }

        private static string GetDefinitionModKey(Def definition)
        {
            string packageId = definition?.modContentPack?.PackageId;
            return string.IsNullOrWhiteSpace(packageId)
                ? definition?.modContentPack?.Name ?? "Ludeon.Core"
                : packageId;
        }

        private static string GetDefinitionModLabel(Def definition)
        {
            string name = definition?.modContentPack?.Name;
            return string.IsNullOrWhiteSpace(name) ? "Core" : name;
        }

        private static ModGroupedValue MakeModGroupedValue(Def definition, string value)
        {
            return new ModGroupedValue
            {
                ModKey = GetDefinitionModKey(definition),
                ModLabel = GetDefinitionModLabel(definition),
                PackageId = definition?.modContentPack?.PackageId ?? string.Empty,
                Value = value
            };
        }

        private static bool MatchesModGroupedValue(ModGroupedValue item, string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText)) return true;
            return (item.Value ?? "").IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0
                || (item.DisplayLabel ?? "").IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0
                || (item.ModLabel ?? "").IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0
                || (item.PackageId ?? "").IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private List<ModGroupedValue> BuildStringTagValues(bool apparelTags)
        {
            var result = new List<ModGroupedValue>();
            foreach (ThingDef definition in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (definition == null) continue;
                IEnumerable<string> tags = apparelTags ? definition.apparel?.tags : definition.tradeTags;
                if (tags == null) continue;

                foreach (string tag in tags)
                {
                    if (!string.IsNullOrWhiteSpace(tag))
                        result.Add(MakeModGroupedValue(definition, tag));
                }
            }
            return result;
        }

        private void CacheBodyPartGroupHierarchyInfo()
        {
            var parentGroupsByChild = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            var parentPartsByChild = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);

            foreach (ThingDef raceDef in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                BodyDef body = raceDef?.race?.body;
                if (body == null) continue;

                foreach (BodyPartRecord part in body.AllParts)
                {
                    if (part?.groups == null || part.groups.Count == 0) continue;

                    var ancestorGroups = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                    var ancestorParts = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (BodyPartRecord parent = part.parent; parent != null; parent = parent.parent)
                    {
                        if (parent.groups != null)
                        {
                            foreach (BodyPartGroupDef parentGroup in parent.groups)
                            {
                                if (parentGroup != null)
                                    ancestorGroups.Add(parentGroup.LabelCap.ToString());
                            }
                        }

                        string parentLabel = parent.LabelCap;
                        if (!string.IsNullOrWhiteSpace(parentLabel))
                            ancestorParts.Add(parentLabel);
                    }

                    foreach (BodyPartGroupDef childGroup in part.groups)
                    {
                        if (childGroup == null) continue;
                        if (!parentGroupsByChild.TryGetValue(childGroup.defName, out SortedSet<string> groups))
                        {
                            groups = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                            parentGroupsByChild.Add(childGroup.defName, groups);
                        }
                        foreach (string groupLabel in ancestorGroups)
                            groups.Add(groupLabel);

                        if (!parentPartsByChild.TryGetValue(childGroup.defName, out SortedSet<string> parts))
                        {
                            parts = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                            parentPartsByChild.Add(childGroup.defName, parts);
                        }
                        foreach (string partLabel in ancestorParts)
                            parts.Add(partLabel);
                    }
                }
            }

            foreach (KeyValuePair<string, SortedSet<string>> entry in parentGroupsByChild)
            {
                var details = new List<string>();
                if (entry.Value.Count > 0)
                    details.Add("상위 그룹: " + string.Join(", ", entry.Value));
                if (parentPartsByChild.TryGetValue(entry.Key, out SortedSet<string> parentParts) && parentParts.Count > 0)
                    details.Add("상위 부위: " + string.Join(", ", parentParts));
                if (details.Count > 0)
                    bodyPartGroupHierarchyInfo[entry.Key] = string.Join(" / ", details);
            }
        }

        private List<ModGroupedValue> BuildDefValues(IEnumerable<Def> definitions)
        {
            var result = new List<ModGroupedValue>();
            foreach (Def definition in definitions ?? Enumerable.Empty<Def>())
            {
                if (definition == null || string.IsNullOrWhiteSpace(definition.defName)) continue;
                ModGroupedValue item = MakeModGroupedValue(definition, definition.defName);
                item.DisplayLabel = definition.LabelCap.ToString();
                if (definition is BodyPartGroupDef && bodyPartGroupHierarchyInfo.TryGetValue(definition.defName, out string hierarchy))
                    item.Detail = hierarchy;
                result.Add(item);
            }
            return result;
        }

        private void DrawStringList(
            string label,
            List<string> selected,
            IEnumerable<ModGroupedValue> availableValues,
            ref string search,
            float width,
            ref float y)
        {
            var selectedSet = new HashSet<string>(selected ?? new List<string>(), StringComparer.Ordinal);
            List<ModGroupedValue> values = (availableValues ?? Enumerable.Empty<ModGroupedValue>())
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.Value))
                .GroupBy(item => item.ModKey + "\\0" + item.Value, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList();

            var availableNames = new HashSet<string>(values.Select(item => item.Value), StringComparer.Ordinal);
            foreach (string savedValue in selectedSet)
            {
                if (!availableNames.Contains(savedValue))
                {
                    values.Add(new ModGroupedValue
                    {
                        ModKey = SavedOnlyGroupKey,
                        ModLabel = "저장된 항목 (출처 확인 불가)",
                        PackageId = string.Empty,
                        Value = savedValue
                    });
                }
            }

            Rect headingRect = new Rect(0f, y, width - 154f, 22f);
            Widgets.Label(headingRect, label + " (" + selectedSet.Count + " / " + values.Select(item => item.Value).Distinct(StringComparer.Ordinal).Count() + ")");
            TooltipHandler.TipRegion(headingRect, label == "Trade Tags"
                ? "장비 ThingDef의 거래 태그입니다. Replace를 끄면 원본 태그에 선택한 태그를 추가합니다."
                : "의류 ThingDef의 Apparel 태그입니다. Replace를 켜면 선택 목록으로 교체합니다.");

            string buttonSearchText = search ?? string.Empty;
            Rect selectAllRect = new Rect(width - 150f, y, 73f, 22f);
            if (Widgets.ButtonText(selectAllRect, "전체 선택"))
            {
                foreach (string value in values.Where(item => MatchesModGroupedValue(item, buttonSearchText))
                    .Select(item => item.Value).Distinct(StringComparer.Ordinal))
                    selectedSet.Add(value);
            }
            TooltipHandler.TipRegion(selectAllRect, "현재 검색 결과에 해당하는 모든 태그를 선택합니다. 같은 태그가 여러 모드에 있어도 선택은 함께 적용됩니다.");

            Rect deselectRect = new Rect(width - 73f, y, 73f, 22f);
            if (Widgets.ButtonText(deselectRect, "선택 해제"))
            {
                foreach (string value in values.Where(item => MatchesModGroupedValue(item, buttonSearchText))
                    .Select(item => item.Value).Distinct(StringComparer.Ordinal))
                    selectedSet.Remove(value);
            }
            TooltipHandler.TipRegion(deselectRect, "현재 검색 결과에 해당하는 태그의 선택을 해제합니다. 검색 결과 밖의 선택은 유지됩니다.");
            y += 23f;

            DrawOptionListActionBar("Tag|" + label, selectedSet, selected, width, ref y);

            Rect searchRect = new Rect(0f, y, width, 23f);
            search = Widgets.TextField(searchRect, search ?? "");
            TooltipHandler.TipRegion(searchRect, "태그 이름, 출처 모드 이름 또는 PackageId를 검색합니다.");
            y += 25f;

            string currentSearchText = search ?? string.Empty;
            var visibleGroups = values.Where(item => MatchesModGroupedValue(item, currentSearchText))
                .GroupBy(item => item.ModKey, StringComparer.Ordinal)
                .OrderBy(group => group.First().ModLabel, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .ToList();

            foreach (var group in visibleGroups)
            {
                List<ModGroupedValue> groupItems = group.GroupBy(item => item.Value, StringComparer.Ordinal)
                    .Select(items => items.First())
                    .OrderBy(item => item.Value, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                int selectedCount = groupItems.Count(item => selectedSet.Contains(item.Value));
                string collapseKey = label + "|" + group.Key;
                bool collapsed = collapsedOptionGroups.Contains(collapseKey);
                string groupLabel = (collapsed ? "▶ " : "▼ ") + group.First().ModLabel
                    + " (" + groupItems.Count + ")" + (selectedCount > 0 ? " · 선택 " + selectedCount : "");
                const float groupActionWidth = 68f;
                const float groupActionGap = 4f;
                float groupLabelWidth = Mathf.Max(0f, width - groupActionWidth * 2f - groupActionGap * 2f);
                Rect groupLabelRect = new Rect(0f, y, groupLabelWidth, 23f);
                if (Widgets.ButtonText(groupLabelRect, Text.ClampTextWithEllipsis(groupLabelRect, groupLabel)))
                {
                    if (collapsed) collapsedOptionGroups.Remove(collapseKey);
                    else collapsedOptionGroups.Add(collapseKey);
                }
                TooltipHandler.TipRegion(groupLabelRect, "출처 모드: " + group.First().ModLabel
                    + (string.IsNullOrWhiteSpace(group.First().PackageId) ? "" : "\\nPackageId: " + group.First().PackageId)
                    + "\\n클릭하여 모드 그룹을 접거나 펼칩니다.");

                Rect selectGroupRect = new Rect(groupLabelRect.xMax + groupActionGap, y,
                    groupActionWidth, 23f);
                if (Widgets.ButtonText(selectGroupRect, "모두 선택"))
                {
                    foreach (ModGroupedValue item in groupItems)
                        selectedSet.Add(item.Value);
                }
                TooltipHandler.TipRegion(selectGroupRect,
                    "현재 검색 결과에서 " + group.First().ModLabel + " 모드의 태그를 모두 선택합니다. 그룹이 접혀 있어도 사용할 수 있습니다. 같은 이름의 태그는 다른 모드 그룹과 선택 상태를 공유합니다.");

                Rect deselectGroupRect = new Rect(selectGroupRect.xMax + groupActionGap, y,
                    groupActionWidth, 23f);
                if (Widgets.ButtonText(deselectGroupRect, "선택 해제"))
                {
                    foreach (ModGroupedValue item in groupItems)
                        selectedSet.Remove(item.Value);
                }
                TooltipHandler.TipRegion(deselectGroupRect,
                    "현재 검색 결과에서 " + group.First().ModLabel + " 모드의 태그만 선택 해제합니다. 그룹이 접혀 있어도 사용할 수 있습니다. 같은 이름의 태그는 다른 모드 그룹에서도 함께 해제됩니다.");
                y += 24f;

                if (!collapsed)
                {
                    foreach (ModGroupedValue item in groupItems)
                    {
                        bool isSelected = selectedSet.Contains(item.Value);
                        Rect itemRect = new Rect(0f, y, width, 22f);
                        DrawCheckboxWithLabel(itemRect, item.Value, ref isSelected);
                        TooltipHandler.TipRegion(itemRect, "태그: " + item.Value + "\\n출처 모드: " + item.ModLabel
                            + (string.IsNullOrWhiteSpace(item.PackageId) ? "" : "\\nPackageId: " + item.PackageId)
                            + "\\n같은 이름의 태그는 다른 모드 그룹에서도 동일한 선택 상태를 공유합니다.");
                        if (isSelected) selectedSet.Add(item.Value);
                        else selectedSet.Remove(item.Value);
                        y += 23f;
                    }
                }
                y += 3f;
            }

            selected.Clear();
            selected.AddRange(selectedSet.OrderBy(value => value, StringComparer.OrdinalIgnoreCase));
            y += 5f;
        }

        private void DrawDefList(
            string label,
            List<string> selected,
            IEnumerable<Def> all,
            ref string search,
            float width,
            ref float y)
        {
            var selectedSet = new HashSet<string>(selected ?? new List<string>(), StringComparer.Ordinal);
            List<ModGroupedValue> values = BuildDefValues(all)
                .GroupBy(item => item.ModKey + "\\0" + item.Value, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList();

            var availableNames = new HashSet<string>(values.Select(item => item.Value), StringComparer.Ordinal);
            foreach (string savedValue in selectedSet)
            {
                if (!availableNames.Contains(savedValue))
                {
                    values.Add(new ModGroupedValue
                    {
                        ModKey = SavedOnlyGroupKey,
                        ModLabel = "저장된 항목 (현재 Def 없음)",
                        PackageId = string.Empty,
                        Value = savedValue
                    });
                }
            }

            Rect headingRect = new Rect(0f, y, width - 154f, 22f);
            Widgets.Label(headingRect, label + " (" + selectedSet.Count + " / " + values.Select(item => item.Value).Distinct(StringComparer.Ordinal).Count() + ")");
            string headingTooltip = label == "BodyPartGroupDef"
                ? "의류가 가리는 신체 부위 그룹입니다."
                : label == "ApparelLayerDef"
                    ? "의류가 속할 Apparel Layer입니다."
                    : label == "ThingCategoryDef"
                        ? "생성 장비가 속할 ThingCategoryDef 목록입니다."
                        : label == "StuffCategoryDef"
                            ? "Stuff 재료로 사용할 수 있는 StuffCategoryDef 목록입니다."
                            : label == "사용할 제작대"
                                ? "자동 제작 레시피를 사용할 수 있는 제작대 목록입니다."
                                : label == "추가할 제작 재료 후보"
                                    ? "제작 costList에 추가할 재료 ThingDef 목록입니다."
                                    : "출처 모드별 Def 목록입니다. 검색과 다중 선택을 지원합니다.";
            TooltipHandler.TipRegion(headingRect, headingTooltip);

            string buttonSearchText = search ?? string.Empty;
            Rect selectAllRect = new Rect(width - 150f, y, 73f, 22f);
            if (Widgets.ButtonText(selectAllRect, "전체 선택"))
            {
                foreach (string name in values.Where(item => MatchesModGroupedValue(item, buttonSearchText))
                    .Select(item => item.Value).Distinct(StringComparer.Ordinal))
                    selectedSet.Add(name);
            }
            TooltipHandler.TipRegion(selectAllRect, "현재 검색 결과의 모든 Def를 선택합니다.");

            Rect deselectRect = new Rect(width - 73f, y, 73f, 22f);
            if (Widgets.ButtonText(deselectRect, "선택 해제"))
            {
                foreach (string name in values.Where(item => MatchesModGroupedValue(item, buttonSearchText))
                    .Select(item => item.Value).Distinct(StringComparer.Ordinal))
                    selectedSet.Remove(name);
            }
            TooltipHandler.TipRegion(deselectRect, "현재 검색 결과의 Def만 선택 해제합니다. 검색 결과 밖의 선택은 유지됩니다.");
            y += 23f;

            DrawOptionListActionBar("Def|" + label, selectedSet, selected, width, ref y);

            Rect searchRect = new Rect(0f, y, width, 23f);
            search = Widgets.TextField(searchRect, search ?? "");
            TooltipHandler.TipRegion(searchRect, "표시 이름, DefName, 출처 모드 이름 또는 PackageId를 검색합니다. 기존 선택은 유지됩니다.");
            y += 25f;

            string currentSearchText = search ?? string.Empty;
            var visibleGroups = values.Where(item => MatchesModGroupedValue(item, currentSearchText))
                .GroupBy(item => item.ModKey, StringComparer.Ordinal)
                .OrderBy(group => group.First().ModLabel, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .ToList();

            foreach (var group in visibleGroups)
            {
                List<ModGroupedValue> groupItems = group.GroupBy(item => item.Value, StringComparer.Ordinal)
                    .Select(items => items.First())
                    .OrderBy(item => item.Value, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                int selectedCount = groupItems.Count(item => selectedSet.Contains(item.Value));
                string collapseKey = label + "|" + group.Key;
                bool collapsed = collapsedOptionGroups.Contains(collapseKey);
                string groupLabel = (collapsed ? "▶ " : "▼ ") + group.First().ModLabel
                    + " (" + groupItems.Count + ")" + (selectedCount > 0 ? " · 선택 " + selectedCount : "");
                const float groupActionWidth = 68f;
                const float groupActionGap = 4f;
                float groupLabelWidth = Mathf.Max(0f, width - groupActionWidth * 2f - groupActionGap * 2f);
                Rect groupLabelRect = new Rect(0f, y, groupLabelWidth, 23f);
                if (Widgets.ButtonText(groupLabelRect, Text.ClampTextWithEllipsis(groupLabelRect, groupLabel)))
                {
                    if (collapsed) collapsedOptionGroups.Remove(collapseKey);
                    else collapsedOptionGroups.Add(collapseKey);
                }
                TooltipHandler.TipRegion(groupLabelRect, "출처 모드: " + group.First().ModLabel
                    + (string.IsNullOrWhiteSpace(group.First().PackageId) ? "" : "\\nPackageId: " + group.First().PackageId)
                    + "\\n클릭하여 모드 그룹을 접거나 펼칩니다.");

                Rect selectGroupRect = new Rect(groupLabelRect.xMax + groupActionGap, y,
                    groupActionWidth, 23f);
                if (Widgets.ButtonText(selectGroupRect, "모두 선택"))
                {
                    foreach (ModGroupedValue item in groupItems)
                        selectedSet.Add(item.Value);
                }
                TooltipHandler.TipRegion(selectGroupRect,
                    "현재 검색 결과에서 " + group.First().ModLabel + " 모드의 Def를 모두 선택합니다. 그룹이 접혀 있어도 사용할 수 있습니다.");

                Rect deselectGroupRect = new Rect(selectGroupRect.xMax + groupActionGap, y,
                    groupActionWidth, 23f);
                if (Widgets.ButtonText(deselectGroupRect, "선택 해제"))
                {
                    foreach (ModGroupedValue item in groupItems)
                        selectedSet.Remove(item.Value);
                }
                TooltipHandler.TipRegion(deselectGroupRect,
                    "현재 검색 결과에서 " + group.First().ModLabel + " 모드의 Def만 선택 해제합니다. 그룹이 접혀 있어도 사용할 수 있습니다.");
                y += 24f;

                if (!collapsed)
                {
                    foreach (ModGroupedValue item in groupItems)
                    {
                        bool isSelected = selectedSet.Contains(item.Value);
                        Rect itemRect = new Rect(0f, y, width, 22f);
                        string displayLabel = string.IsNullOrWhiteSpace(item.DisplayLabel)
                            ? item.Value : item.DisplayLabel + " [" + item.Value + "]";
                        if (!string.IsNullOrWhiteSpace(item.Detail))
                            displayLabel += "  (" + item.Detail + ")";
                        DrawCheckboxWithLabel(itemRect, displayLabel, ref isSelected);

                        string tooltip = "표시 이름: " + (item.DisplayLabel ?? item.Value)
                            + "\\nDefName: " + item.Value + "\\n출처 모드: " + item.ModLabel
                            + (string.IsNullOrWhiteSpace(item.PackageId) ? "" : "\\nPackageId: " + item.PackageId);
                        if (!string.IsNullOrWhiteSpace(item.Detail))
                            tooltip += "\\n" + item.Detail
                                + "\\n상위 정보는 설치된 종족의 BodyDef에서 해당 그룹이 적용된 부위와 부모 부위의 관계를 기준으로 수집했습니다. 종족별 신체 구조에 따라 다를 수 있습니다.";
                        TooltipHandler.TipRegion(itemRect, tooltip);

                        if (isSelected) selectedSet.Add(item.Value);
                        else selectedSet.Remove(item.Value);
                        y += 23f;
                    }
                }
                y += 3f;
            }

            selected.Clear();
            selected.AddRange(selectedSet.OrderBy(value => value, StringComparer.OrdinalIgnoreCase));
            y += 5f;
        }

        private void DrawOptionListActionBar(
            string listType,
            HashSet<string> selectedValues,
            List<string> selectedList,
            float width,
            ref float y)
        {
            const float gap = 4f;
            const float rowHeight = 23f;
            float nameWidth = Mathf.Clamp(width * 0.30f, 112f, 210f);
            float buttonWidth = Mathf.Max(42f, (width - nameWidth - gap * 4f) / 4f);

            if (!optionListPresetNameBuffers.TryGetValue(listType, out string presetName))
                presetName = string.Empty;

            Rect nameRect = new Rect(0f, y, nameWidth, rowHeight);
            optionListPresetNameBuffers[listType] = Widgets.TextField(nameRect, presetName ?? string.Empty);
            TooltipHandler.TipRegion(nameRect, "현재 목록을 저장하거나 불러올 때 사용할 이름입니다. 같은 종류의 목록에서 같은 이름을 저장하면 덮어씁니다.");

            Rect copyRect = new Rect(nameRect.xMax + gap, y, buttonWidth, rowHeight);
            if (Widgets.ButtonText(copyRect, "복사"))
                CopyOptionList(listType, selectedValues);
            TooltipHandler.TipRegion(copyRect, "현재 목록에서 선택한 항목을 임시 복사합니다. 동일한 종류의 목록에 붙여넣을 수 있습니다.");

            Rect pasteRect = new Rect(copyRect.xMax + gap, y, buttonWidth, rowHeight);
            if (Widgets.ButtonText(pasteRect, "붙여넣기"))
            {
                if (!string.Equals(copiedOptionListType, listType, StringComparison.Ordinal))
                {
                    Messages.Message("같은 종류의 목록을 먼저 복사해야 붙여넣을 수 있습니다.", MessageTypeDefOf.RejectInput, false);
                }
                else
                {
                    selectedValues.Clear();
                    foreach (string value in copiedOptionListValues)
                        selectedValues.Add(value);
                    Messages.Message("목록을 붙여넣었습니다. (" + selectedValues.Count + "개)", MessageTypeDefOf.PositiveEvent, false);
                }
            }
            TooltipHandler.TipRegion(pasteRect, "같은 종류의 목록에서 마지막으로 복사한 선택 항목으로 현재 선택을 교체합니다.");

            Rect saveRect = new Rect(pasteRect.xMax + gap, y, buttonWidth, rowHeight);
            if (Widgets.ButtonText(saveRect, "저장"))
                SaveOptionListPreset(listType, selectedValues);
            TooltipHandler.TipRegion(saveRect, "이름을 입력해 현재 목록을 저장합니다. 같은 종류에서 같은 이름이면 덮어씁니다.");

            Rect loadRect = new Rect(saveRect.xMax + gap, y, buttonWidth, rowHeight);
            if (Widgets.ButtonText(loadRect, "불러오기"))
                OpenOptionListPresetMenu(listType, selectedList);
            TooltipHandler.TipRegion(loadRect, "현재 목록 종류로 저장한 목록을 선택해 불러옵니다.");

            y += rowHeight + 2f;
        }

        private void CopyOptionList(string listType, HashSet<string> selectedValues)
        {
            copiedOptionListType = listType;
            copiedOptionListValues = (selectedValues ?? new HashSet<string>(StringComparer.Ordinal))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToList();
            Messages.Message("목록을 복사했습니다. (" + copiedOptionListValues.Count + "개)", MessageTypeDefOf.PositiveEvent, false);
        }

        private void SaveOptionListPreset(string listType, HashSet<string> selectedValues)
        {
            string name = optionListPresetNameBuffers.TryGetValue(listType, out string buffer)
                ? (buffer ?? string.Empty).Trim()
                : string.Empty;
            if (name.Length == 0)
            {
                Messages.Message("저장할 목록의 이름을 입력하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            EquipmentOptionListPreset saved = settings.OptionListPresets.FirstOrDefault(item =>
                string.Equals(item.ListType, listType, StringComparison.Ordinal)
                && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
            if (saved == null)
            {
                saved = new EquipmentOptionListPreset();
                settings.OptionListPresets.Add(saved);
            }

            saved.ListType = listType;
            saved.Name = name;
            saved.Values = (selectedValues ?? new HashSet<string>(StringComparer.Ordinal))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToList();
            saved.EnsureDefaults();
            mod.WriteSettings();
            Messages.Message("목록을 저장했습니다: " + name + " (" + saved.Values.Count + "개)", MessageTypeDefOf.PositiveEvent, false);
        }

        private void OpenOptionListPresetMenu(string listType, List<string> selectedList)
        {
            List<EquipmentOptionListPreset> presets = settings.OptionListPresets
                .Where(item => item != null && string.Equals(item.ListType, listType, StringComparison.Ordinal))
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (presets.Count == 0)
            {
                Messages.Message("이 종류에 저장된 목록이 없습니다.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            var options = presets.Select(item => new FloatMenuOption(
                item.Name + " (" + item.Values.Count + "개)",
                () =>
                {
                    selectedList.Clear();
                    selectedList.AddRange(item.Values);
                    optionListPresetNameBuffers[listType] = item.Name;
                    mod.WriteSettings();
                    Messages.Message("목록을 불러왔습니다: " + item.Name + " (" + item.Values.Count + "개)",
                        MessageTypeDefOf.PositiveEvent, false);
                })).ToList();
            Find.WindowStack.Add(new FloatMenu(options, "저장된 목록"));
        }

        private void DrawManualDefNameEntry(
            string label,
            List<string> values,
            ref string buffer,
            float width,
            ref float y)
        {
            Widgets.Label(new Rect(0f, y, width, 21f), label);
            y += 22f;

            buffer = Widgets.TextField(new Rect(0f, y, width - 82f, 23f), buffer ?? "");
            if (Widgets.ButtonText(new Rect(width - 77f, y, 77f, 23f), "직접 추가")
                && !string.IsNullOrWhiteSpace(buffer))
            {
                string value = buffer.Trim();
                if (values.Any(existing => string.Equals(existing, value, StringComparison.Ordinal)))
                {
                    Messages.Message("이미 추가된 ApparelLayerDefName입니다.", MessageTypeDefOf.RejectInput, false);
                }
                else
                {
                    values.Add(value);
                    buffer = "";
                }
            }

            y += 28f;
        }

        private void DrawFloatOverride(
            string label, ref bool enabled, ref float value, float width, ref float y, string tooltip)
        {
            Rect rowRect = new Rect(0f, y, width, 23f);
            DrawCheckboxWithLabel(new Rect(0f, y, width * 0.58f, 23f), label, ref enabled);
            Rect valueRect = new Rect(width * 0.61f, y, width * 0.37f, 23f);
            string input = Widgets.TextField(valueRect, value.ToString("0.###", CultureInfo.InvariantCulture));
            if (float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                && !float.IsNaN(parsed) && !float.IsInfinity(parsed)) value = parsed;
            TooltipHandler.TipRegion(rowRect, tooltip + (enabled ? "" : "\n체크하면 이 값을 생성 Def에 적용합니다."));
            y += 26f;
        }

        private void DrawIntOverride(
            string label, ref bool enabled, ref int value, float width, ref float y, string tooltip)
        {
            Rect rowRect = new Rect(0f, y, width, 23f);
            DrawCheckboxWithLabel(new Rect(0f, y, width * 0.58f, 23f), label, ref enabled);
            Rect valueRect = new Rect(width * 0.61f, y, width * 0.37f, 23f);
            string input = Widgets.TextField(valueRect, value.ToString(CultureInfo.InvariantCulture));
            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                value = Math.Max(1, parsed);
            TooltipHandler.TipRegion(rowRect, tooltip + (enabled ? "" : "\n체크하면 이 값을 생성 Def에 적용합니다."));
            y += 26f;
        }

        private void DrawNonNegativeIntOverride(
            string label, ref bool enabled, ref int value, float width, ref float y, string tooltip)
        {
            Rect rowRect = new Rect(0f, y, width, 23f);
            DrawCheckboxWithLabel(new Rect(0f, y, width * 0.58f, 23f), label, ref enabled);
            Rect valueRect = new Rect(width * 0.61f, y, width * 0.37f, 23f);
            string input = Widgets.TextField(valueRect, value.ToString(CultureInfo.InvariantCulture));
            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                value = Math.Max(0, parsed);
            TooltipHandler.TipRegion(rowRect, tooltip + (enabled ? "" : "\n체크하면 이 값을 생성 Def에 적용합니다."));
            y += 26f;
        }

        private void DrawCloneTargetTab(Rect rect, EquipmentDefPreset preset)
        {
            const float gap = 7f;
            float filterWidth = Mathf.Clamp(rect.width * 0.25f, 205f, 300f);
            filterWidth = Mathf.Min(filterWidth, Mathf.Max(170f, rect.width * 0.42f));
            float sourceWidth = Mathf.Max(120f, rect.width - filterWidth - gap);
            Rect sourceRect = new Rect(rect.x, rect.y, sourceWidth, rect.height);
            Rect filterRect = new Rect(sourceRect.xMax + gap, rect.y, Mathf.Max(0f, rect.xMax - sourceRect.xMax - gap), rect.height);
            DrawSourceAndBindings(sourceRect, preset);
            DrawSourceFilterPanel(filterRect, preset);
        }
        private void SaveSourceScrollForCurrentCategory()
        {
            EquipmentDefPreset currentPreset = settings.GetPreset(selectedPresetId);
            if (!string.IsNullOrWhiteSpace(currentPreset?.CategoryId))
                sourceScrollByCategory[currentPreset.CategoryId] = sourceScroll;
        }

        private void RestoreSourceScrollForCategory(string categoryId)
        {
            if (!string.IsNullOrWhiteSpace(categoryId)
                && sourceScrollByCategory.TryGetValue(categoryId, out Vector2 savedScroll))
            {
                sourceScroll = savedScroll;
                return;
            }

            sourceScroll = Vector2.zero;
        }

        private void SaveSelectionForPreset(EquipmentDefPreset preset)
        {
            if (preset == null) return;
            preset.SelectedSourceDefNames = selectedSourceNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal).ToList();
        }

        private void LoadSelectionForPreset(EquipmentDefPreset preset)
        {
            selectedSourceNames.Clear();
            if (preset?.SelectedSourceDefNames == null) return;
            foreach (string name in preset.SelectedSourceDefNames)
            {
                ThingDef source = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (source != null && EquipmentDefGenerator.IsSupportedEquipment(source, preset.Target))
                    selectedSourceNames.Add(name);
            }
            SaveSelectionForPreset(preset);
        }

        private static List<string> FilterSelectionForPreset(IEnumerable<string> names, EquipmentDefPreset targetPreset)
        {
            return (names ?? Enumerable.Empty<string>())
                .Where(name =>
                {
                    ThingDef source = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                    return source != null && EquipmentDefGenerator.IsSupportedEquipment(source, targetPreset.Target);
                })
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal).ToList();
        }


        private void DrawSourceAndBindings(Rect rect, EquipmentDefPreset preset)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            Rect titleRect = new Rect(inner.x, inner.y, inner.width, 24f);
            Widgets.Label(titleRect, "원본 장비 선택");
            TooltipHandler.TipRegion(titleRect, "현재 프리셋 유형에 맞는 장비를 출처 모드별로 묶어 표시합니다.");

            if (preset == null)
            {
                Widgets.Label(new Rect(inner.x, inner.y + 30f, inner.width, 30f), "왼쪽 목록에서 프리셋을 선택하세요.");
                return;
            }

            float y = titleRect.yMax + 3f;
            Rect searchRect = new Rect(inner.x, y, inner.width, 23f);
            sourceSearch = Widgets.TextField(searchRect, sourceSearch ?? "");
            TooltipHandler.TipRegion(searchRect, "표시 이름, DefName, 출처 모드 이름 또는 PackageId로 검색합니다.");
            y += 26f;

            const float gap = 5f;
            float buttonWidth = (inner.width - gap * 2f) / 3f;
            Rect selectAllRect = new Rect(inner.x, y, buttonWidth, 24f);
            if (Widgets.ButtonText(selectAllRect, "모두 선택"))
                foreach (ThingDef source in GetVisibleSources(preset)) selectedSourceNames.Add(source.defName);
            TooltipHandler.TipRegion(selectAllRect, "현재 검색 결과의 모든 장비를 선택합니다. 접은 그룹도 포함합니다.");

            Rect clearRect = new Rect(selectAllRect.xMax + gap, y, buttonWidth, 24f);
            if (Widgets.ButtonText(clearRect, "선택 해제"))
                foreach (ThingDef source in GetVisibleSources(preset)) selectedSourceNames.Remove(source.defName);
            TooltipHandler.TipRegion(clearRect, "현재 검색 결과의 선택만 해제합니다. 검색 결과 밖의 선택은 유지합니다.");

            Rect addRect = new Rect(clearRect.xMax + gap, y, buttonWidth, 24f);
            if (Widgets.ButtonText(addRect, "대기 목록 추가")) AddSelectedBindings(preset);
            TooltipHandler.TipRegion(addRect,
                "선택한 장비와 프리셋을 복제 대기 목록에 추가합니다. 실제 Def 생성은 Mod Settings 메인 화면에서 저장한 뒤 재시작하면 진행됩니다.");
            y += 29f;

            Rect sourceRect = new Rect(inner.x, y, inner.width, Mathf.Max(120f, inner.yMax - y));
            DrawSourceList(sourceRect, preset);
            SaveSelectionForPreset(preset);
        }

        private List<ThingDef> GetVisibleSources(EquipmentDefPreset preset)
        {
            return DefDatabase<ThingDef>.AllDefsListForReading
                .Where(x => EquipmentDefGenerator.IsSupportedEquipment(x, preset.Target))
                .Where(MatchesSelectedSourceFilters)
                .Where(x => string.IsNullOrWhiteSpace(sourceSearch)
                    || (x.label ?? "").IndexOf(sourceSearch, StringComparison.OrdinalIgnoreCase) >= 0
                    || x.defName.IndexOf(sourceSearch, StringComparison.OrdinalIgnoreCase) >= 0
                    || (x.modContentPack?.Name ?? "").IndexOf(sourceSearch, StringComparison.OrdinalIgnoreCase) >= 0
                    || (x.modContentPack?.PackageId ?? "").IndexOf(sourceSearch, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(x => x.label ?? x.defName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.defName, StringComparer.Ordinal).ToList();
        }


        private void DrawSourceFilterPanel(Rect rect, EquipmentDefPreset preset)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Rect titleRect = new Rect(inner.x, inner.y, inner.width, 24f);
            Widgets.Label(titleRect, "원본 장비 필터");
            TooltipHandler.TipRegion(titleRect,
                "원본 의류의 속성으로 장비 목록을 좁힙니다. 같은 분류 안에서는 OR, 서로 다른 분류끼리는 AND 조건입니다.");

            if (preset == null)
            {
                Widgets.Label(new Rect(inner.x, titleRect.yMax + 6f, inner.width, 24f), "프리셋을 먼저 선택하세요.");
                return;
            }

            if (preset.Target == EquipmentPresetTarget.Weapon)
            {
                Widgets.Label(new Rect(inner.x, titleRect.yMax + 6f, inner.width, 48f),
                    "의류 프리셋 또는 전체 장비 프리셋에서 사용할 수 있는 필터입니다.");
                return;
            }

            List<SourceFilterGroup> groups = BuildSourceFilterGroups(preset);
            float y = titleRect.yMax + 3f;
            Rect searchRect = new Rect(inner.x, y, inner.width, 23f);
            sourceFilterSearch = Widgets.TextField(searchRect, sourceFilterSearch ?? "");
            TooltipHandler.TipRegion(searchRect,
                "필터 이름, DefName 또는 태그 값을 검색합니다. 예: Royalty");
            y += 26f;

            const float buttonGap = 4f;
            float buttonWidth = Mathf.Max(40f, (inner.width - buttonGap) * 0.5f);
            Rect selectAllRect = new Rect(inner.x, y, buttonWidth, 23f);
            if (Widgets.ButtonText(selectAllRect, "전체 선택"))
                ApplySourceFilterSelection(groups, true);
            TooltipHandler.TipRegion(selectAllRect,
                "현재 필터 검색 결과에 표시된 모든 조건을 선택합니다.");

            Rect clearRect = new Rect(selectAllRect.xMax + buttonGap, y, buttonWidth, 23f);
            if (Widgets.ButtonText(clearRect, "전체 해제"))
                ApplySourceFilterSelection(groups, false);
            TooltipHandler.TipRegion(clearRect,
                "현재 필터 검색 결과에 표시된 조건의 선택을 해제합니다. 검색 결과 밖의 선택은 유지합니다.");
            y += 26f;

            int selectedCount = sourceFilterBodyPartGroups.Count + sourceFilterApparelTags.Count
                + sourceFilterTradeTags.Count + sourceFilterApparelLayers.Count;
            Rect summaryRect = new Rect(inner.x, y, inner.width, 20f);
            Widgets.Label(summaryRect, "활성 필터 " + selectedCount + "개");
            TooltipHandler.TipRegion(summaryRect,
                "선택한 필터가 하나 이상인 분류만 원본 장비 목록에 조건으로 적용됩니다.");
            y += 22f;

            Rect scrollRect = new Rect(inner.x, y, inner.width, Mathf.Max(0f, inner.yMax - y));
            List<KeyValuePair<SourceFilterGroup, List<SourceFilterValue>>> visibleGroups = groups
                .Select(group => new KeyValuePair<SourceFilterGroup, List<SourceFilterValue>>(
                    group,
                    group.Values.Where(value => MatchesSourceFilterSearch(value, sourceFilterSearch)).ToList()))
                .Where(pair => pair.Value.Count > 0)
                .ToList();

            if (visibleGroups.Count == 0)
            {
                Widgets.Label(scrollRect, "표시할 필터 항목이 없습니다.");
                return;
            }

            float contentHeight = 0f;
            foreach (KeyValuePair<SourceFilterGroup, List<SourceFilterValue>> group in visibleGroups)
                contentHeight += 24f + group.Value.Count * 22f + 5f;

            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, scrollRect.width - 16f),
                Mathf.Max(scrollRect.height, contentHeight));
            Widgets.BeginScrollView(scrollRect, ref sourceFilterScroll, viewRect);
            float rowY = 0f;

            foreach (KeyValuePair<SourceFilterGroup, List<SourceFilterValue>> group in visibleGroups)
            {
                Rect headerRect = new Rect(0f, rowY, viewRect.width, 22f);
                Widgets.DrawBoxSolid(headerRect, new Color(0f, 0f, 0f, 0.22f));
                Widgets.Label(new Rect(headerRect.x + 4f, headerRect.y + 2f,
                    headerRect.width - 8f, 19f), Text.ClampTextWithEllipsis(headerRect, group.Key.Label));
                rowY += 24f;

                HashSet<string> selectedValues = GetSourceFilterSelection(group.Key);
                foreach (SourceFilterValue option in group.Value)
                {
                    Rect itemRect = new Rect(0f, rowY, viewRect.width, 22f);
                    bool isSelected = selectedValues.Contains(option.Value);
                    DrawCheckboxWithLabel(itemRect, option.Label, ref isSelected);
                    if (isSelected) selectedValues.Add(option.Value);
                    else selectedValues.Remove(option.Value);
                    TooltipHandler.TipRegion(itemRect,
                        group.Key.Label + ": " + option.Value
                        + "\n체크하면 이 속성을 가진 원본 의류만 표시합니다.");
                    rowY += 22f;
                }
                rowY += 5f;
            }

            Widgets.EndScrollView();
        }

        private void ApplySourceFilterSelection(List<SourceFilterGroup> groups, bool selected)
        {
            string query = (sourceFilterSearch ?? string.Empty).Trim();
            foreach (SourceFilterGroup group in groups)
            {
                HashSet<string> selectedValues = GetSourceFilterSelection(group);
                foreach (SourceFilterValue option in group.Values)
                {
                    if (!MatchesSourceFilterSearch(option, query)) continue;
                    if (selected) selectedValues.Add(option.Value);
                    else selectedValues.Remove(option.Value);
                }
            }
        }

        private static bool MatchesSourceFilterSearch(SourceFilterValue option, string searchText)
        {
            string query = (searchText ?? string.Empty).Trim();
            return query.Length == 0
                || (option.Value ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || (option.Label ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private List<SourceFilterGroup> BuildSourceFilterGroups(EquipmentDefPreset preset)
        {
            List<ThingDef> apparelSources = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(source => source != null && source.apparel != null
                    && EquipmentDefGenerator.IsSupportedEquipment(source, preset.Target))
                .ToList();

            IEnumerable<string> bodyPartGroups = apparelSources
                .Where(source => source.apparel.bodyPartGroups != null)
                .SelectMany(source => source.apparel.bodyPartGroups)
                .Where(value => value != null)
                .Select(value => value.defName);

            IEnumerable<string> apparelTags = apparelSources
                .Where(source => source.apparel.tags != null)
                .SelectMany(source => source.apparel.tags)
                .Where(value => !string.IsNullOrWhiteSpace(value));

            IEnumerable<string> tradeTags = apparelSources
                .Where(source => source.tradeTags != null)
                .SelectMany(source => source.tradeTags)
                .Where(value => !string.IsNullOrWhiteSpace(value));

            IEnumerable<string> apparelLayers = apparelSources
                .Where(source => source.apparel.layers != null)
                .SelectMany(source => source.apparel.layers)
                .Where(value => value != null)
                .Select(value => value.defName);

            return new List<SourceFilterGroup>
            {
                CreateSourceFilterGroup("BodyPartGroups", "가리는 신체 부위", bodyPartGroups, value =>
                {
                    BodyPartGroupDef definition = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail(value);
                    return definition == null ? value : definition.LabelCap.ToString() + " [" + value + "]";
                }),
                CreateSourceFilterGroup("ApparelTags", "Apparel Tags", apparelTags, value => value),
                CreateSourceFilterGroup("TradeTags", "Trade Tags", tradeTags, value => value),
                CreateSourceFilterGroup("ApparelLayers", "Apparel Layers", apparelLayers, value =>
                {
                    ApparelLayerDef definition = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(value);
                    return definition == null ? value : definition.LabelCap.ToString() + " [" + value + "]";
                })
            };
        }

        private static SourceFilterGroup CreateSourceFilterGroup(
            string key, string label, IEnumerable<string> values, Func<string, string> displayLabel)
        {
            return new SourceFilterGroup
            {
                Key = key,
                Label = label,
                Values = (values ?? Enumerable.Empty<string>())
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(value => displayLabel(value), StringComparer.OrdinalIgnoreCase)
                    .ThenBy(value => value, StringComparer.Ordinal)
                    .Select(value => new SourceFilterValue
                    {
                        Value = value,
                        Label = displayLabel(value)
                    })
                    .ToList()
            };
        }

        private HashSet<string> GetSourceFilterSelection(SourceFilterGroup group)
        {
            switch (group.Key)
            {
                case "BodyPartGroups": return sourceFilterBodyPartGroups;
                case "ApparelTags": return sourceFilterApparelTags;
                case "TradeTags": return sourceFilterTradeTags;
                case "ApparelLayers": return sourceFilterApparelLayers;
                default: return new HashSet<string>(StringComparer.Ordinal);
            }
        }

        private bool MatchesSelectedSourceFilters(ThingDef source)
        {
            if (sourceFilterBodyPartGroups.Count == 0 && sourceFilterApparelTags.Count == 0
                && sourceFilterTradeTags.Count == 0 && sourceFilterApparelLayers.Count == 0)
                return true;

            if (source?.apparel == null) return false;

            if (sourceFilterBodyPartGroups.Count > 0
                && !(source.apparel.bodyPartGroups?.Any(value => value != null
                    && sourceFilterBodyPartGroups.Contains(value.defName)) ?? false))
                return false;

            if (sourceFilterApparelTags.Count > 0
                && !(source.apparel.tags?.Any(value => sourceFilterApparelTags.Contains(value)) ?? false))
                return false;

            if (sourceFilterTradeTags.Count > 0
                && !(source.tradeTags?.Any(value => sourceFilterTradeTags.Contains(value)) ?? false))
                return false;

            if (sourceFilterApparelLayers.Count > 0
                && !(source.apparel.layers?.Any(value => value != null
                    && sourceFilterApparelLayers.Contains(value.defName)) ?? false))
                return false;

            return true;
        }


        private void DrawSourceList(Rect rect, EquipmentDefPreset preset)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(5f);
            List<ThingDef> visible = GetVisibleSources(preset);
            List<SourceModGroup> groups = BuildSourceModGroups(visible);

            Rect viewRect = new Rect(inner.x, inner.y, inner.width, Mathf.Max(0f, inner.height - 23f));
            int columns = Mathf.Max(1, Mathf.FloorToInt(
                (viewRect.width - 16f + SourceTileGap) / (SourceTileSize + SourceTileGap)));
            float stride = SourceTileSize + SourceTileGap;
            const float headerHeight = 25f;
            const float groupGap = 4f;

            float contentHeight = 0f;
            foreach (SourceModGroup group in groups)
            {
                contentHeight += headerHeight;
                if (!collapsedSourceMods.Contains(group.Key))
                    contentHeight += Mathf.CeilToInt(group.Items.Count / (float)columns) * stride;
                contentHeight += groupGap;
            }

            Rect scrollViewRect = new Rect(0f, 0f, Mathf.Max(0f, viewRect.width - 16f),
                Mathf.Max(viewRect.height, contentHeight));
            Widgets.BeginScrollView(viewRect, ref sourceScroll, scrollViewRect);

            float top = sourceScroll.y;
            float bottom = sourceScroll.y + viewRect.height;
            float groupY = 0f;
            foreach (SourceModGroup group in groups)
            {
                Rect headerRect = new Rect(0f, groupY, scrollViewRect.width, headerHeight);
                bool collapsed = collapsedSourceMods.Contains(group.Key);
                int selectedCount = group.Items.Count(item => selectedSourceNames.Contains(item.defName));
                string headerText = (collapsed ? "▶ " : "▼ ") + group.Label
                    + " (" + group.Items.Count + ")"
                    + (selectedCount > 0 ? " · 선택 " + selectedCount : "");

                if (headerRect.yMax >= top && headerRect.y <= bottom)
                {
                    const float groupActionWidth = 74f;
                    const float groupActionGap = 4f;
                    float labelWidth = Mathf.Max(100f,
                        headerRect.width - groupActionWidth * 2f - groupActionGap * 2f);
                    Rect groupLabelRect = new Rect(headerRect.x, headerRect.y,
                        labelWidth, headerRect.height);
                    if (Widgets.ButtonText(groupLabelRect,
                        Text.ClampTextWithEllipsis(groupLabelRect, headerText)))
                    {
                        if (collapsedSourceMods.Contains(group.Key)) collapsedSourceMods.Remove(group.Key);
                        else collapsedSourceMods.Add(group.Key);
                    }
                    TooltipHandler.TipRegion(groupLabelRect,
                        "출처 모드: " + group.Label
                        + (string.IsNullOrWhiteSpace(group.PackageId) ? "" : "\nPackageId: " + group.PackageId)
                        + "\n장비 수: " + group.Items.Count
                        + "\n선택 수: " + selectedCount
                        + "\n클릭하여 모드 그룹을 접거나 펼칩니다.");

                    Rect selectGroupRect = new Rect(headerRect.xMax - groupActionWidth * 2f - groupActionGap,
                        headerRect.y, groupActionWidth, headerRect.height);
                    if (Widgets.ButtonText(selectGroupRect, "모두 선택"))
                    {
                        foreach (ThingDef source in group.Items)
                            selectedSourceNames.Add(source.defName);
                    }
                    TooltipHandler.TipRegion(selectGroupRect,
                        "현재 검색 결과에서 이 모드 그룹에 표시된 장비를 모두 선택합니다. 그룹이 접혀 있어도 사용할 수 있습니다.");

                    Rect deselectGroupRect = new Rect(headerRect.xMax - groupActionWidth,
                        headerRect.y, groupActionWidth, headerRect.height);
                    if (Widgets.ButtonText(deselectGroupRect, "선택 해제"))
                    {
                        foreach (ThingDef source in group.Items)
                            selectedSourceNames.Remove(source.defName);
                    }
                    TooltipHandler.TipRegion(deselectGroupRect,
                        "현재 검색 결과에서 이 모드 그룹에 표시된 장비의 선택만 해제합니다. 다른 모드의 선택은 유지됩니다.");
                }

                groupY += headerHeight;
                if (!collapsed)
                {
                    int rows = Mathf.CeilToInt(group.Items.Count / (float)columns);
                    int firstRow = Mathf.Clamp(Mathf.FloorToInt((top - groupY) / stride), 0, Mathf.Max(0, rows - 1));
                    int lastRow = Mathf.Clamp(Mathf.CeilToInt((bottom - groupY) / stride), 0, Mathf.Max(0, rows - 1));
                    if (rows > 0 && groupY + (lastRow + 1) * stride >= top
                        && groupY + firstRow * stride <= bottom)
                    {
                        int firstIndex = firstRow * columns;
                        int lastIndex = Mathf.Min(group.Items.Count, (lastRow + 1) * columns);
                        for (int i = firstIndex; i < lastIndex; i++)
                        {
                            ThingDef source = group.Items[i];
                            int column = i % columns;
                            int row = i / columns;
                            Rect tile = new Rect(column * stride, groupY + row * stride, SourceTileSize, SourceTileSize);
                            bool selected = selectedSourceNames.Contains(source.defName);
                            Widgets.DrawBoxSolid(tile, selected
                                ? new Color(0.18f, 0.42f, 0.62f, 0.42f)
                                : new Color(0f, 0f, 0f, 0.18f));
                            if (source.uiIcon != null) Widgets.DrawTextureFitted(tile, source.uiIcon, 1f);
                            else Widgets.Label(tile, "?");
                            if (selected) Widgets.DrawBox(tile, 2);

                            if (Widgets.ButtonInvisible(tile))
                            {
                                if (selected) selectedSourceNames.Remove(source.defName);
                                else selectedSourceNames.Add(source.defName);
                            }
                            TooltipHandler.TipRegion(tile,
                                (source.label ?? source.defName) + "\nDefName: " + source.defName
                                + "\n출처: " + group.Label
                                + (string.IsNullOrWhiteSpace(group.PackageId) ? "" : "\nPackageId: " + group.PackageId)
                                + "\n클릭하여 선택하거나 선택 해제합니다.");
                        }
                    }
                    groupY += rows * stride;
                }
                groupY += groupGap;
            }

            Widgets.EndScrollView();
            Rect countRect = new Rect(rect.x + 8f, rect.yMax - 21f, rect.width - 16f, 18f);
            Widgets.Label(countRect,
                "출처 모드 " + groups.Count + "개 · 검색 결과 " + visible.Count
                + "개 · 선택 " + selectedSourceNames.Count + "개");
            TooltipHandler.TipRegion(countRect, "검색 결과의 모드 그룹, 장비 수와 선택 장비 수입니다.");
        }

        private List<SourceModGroup> BuildSourceModGroups(List<ThingDef> visible)
        {
            return visible.GroupBy(source => GetSourceModKey(source), StringComparer.Ordinal)
                .Select(group =>
                {
                    ThingDef first = group.First();
                    return new SourceModGroup
                    {
                        Key = group.Key,
                        Label = GetSourceModLabel(first),
                        PackageId = first.modContentPack?.PackageId ?? string.Empty,
                        Items = group.OrderBy(item => item.label ?? item.defName, StringComparer.OrdinalIgnoreCase)
                            .ThenBy(item => item.defName, StringComparer.Ordinal).ToList()
                    };
                })
                .OrderBy(group => group.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal).ToList();
        }

        private static string GetSourceModKey(ThingDef source)
        {
            string packageId = source?.modContentPack?.PackageId;
            return string.IsNullOrWhiteSpace(packageId)
                ? source?.modContentPack?.Name ?? "Ludeon.Core"
                : packageId;
        }

        private static string GetSourceModLabel(ThingDef source)
        {
            string name = source?.modContentPack?.Name;
            return string.IsNullOrWhiteSpace(name) ? "Core" : name;
        }

        private sealed class SourceModGroup
        {
            public string Key;
            public string Label;
            public string PackageId;
            public List<ThingDef> Items = new List<ThingDef>();
        }

        private sealed class SourceFilterGroup
        {
            public string Key;
            public string Label;
            public List<SourceFilterValue> Values = new List<SourceFilterValue>();
        }

        private sealed class SourceFilterValue
        {
            public string Value;
            public string Label;
        }

        private void AddSelectedBindings(EquipmentDefPreset preset)
        {
            if (selectedSourceNames.Count == 0)
            {
                Messages.Message("원본 장비를 먼저 선택하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            foreach (string sourceName in selectedSourceNames)
            {
                if (!settings.CloneBindings.Any(x =>
                    x.PresetId == preset.Id && x.SourceDefName == sourceName))
                    settings.CloneBindings.Add(new EquipmentCloneBinding(preset.Id, sourceName));
            }

            SaveSelectionForPreset(preset);
            Messages.Message("복제 대기 목록에 추가했습니다. 모드 옵션 메인 화면에서 복제 설정을 저장하세요.",
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void DeleteCategory(EquipmentPresetCategory category)
        {
            if (category == null)
                return;
            if (settings.Categories.Count <= 1)
            {
                Messages.Message("마지막 분류는 삭제할 수 없습니다.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            EquipmentPresetCategory replacement = settings.Categories.First(x => x.Id != category.Id);
            foreach (EquipmentDefPreset preset in settings.Presets.Where(x => x.CategoryId == category.Id))
                preset.CategoryId = replacement.Id;

            settings.Categories.Remove(category);
            selectedCategoryId = replacement.Id;
            categoryRenameBuffer = replacement.Name;
            selectedPresetId = settings.Presets.FirstOrDefault(x => x.CategoryId == selectedCategoryId)?.Id;
            LoadSelectionForPreset(settings.GetPreset(selectedPresetId));
            mod.WriteSettings();
        }

        private void CreatePreset()
        {
            if (string.IsNullOrEmpty(selectedCategoryId))
                return;

            EquipmentPresetTarget target = EquipmentPresetTarget.AnyEquipment;
            EquipmentPresetCategory category = settings.GetCategory(selectedCategoryId);
            if (category != null && category.Name.IndexOf("무기", StringComparison.OrdinalIgnoreCase) >= 0)
                target = EquipmentPresetTarget.Weapon;
            else if (category != null && category.Name.IndexOf("의류", StringComparison.OrdinalIgnoreCase) >= 0)
                target = EquipmentPresetTarget.Apparel;

            var preset = new EquipmentDefPreset(selectedCategoryId,
                "새 프리셋 " + (settings.Presets.Count + 1), target);
            SaveSelectionForPreset(settings.GetPreset(selectedPresetId));
            settings.Presets.Add(preset);
            selectedPresetId = preset.Id;
            LoadSelectionForPreset(preset);
            RestoreSourceScrollForCategory(preset.CategoryId);
            mod.WriteSettings();
        }

        private void DuplicatePreset()
        {
            EquipmentDefPreset source = settings.GetPreset(selectedPresetId);
            if (source == null)
                return;

            SaveSelectionForPreset(source);
            EquipmentDefPreset copy = ClonePreset(source);
            copy.Id = Guid.NewGuid().ToString("N");
            copy.Name = source.Name + " Copy";
            settings.Presets.Add(copy);
            selectedPresetId = copy.Id;
            statNumericBuffers.Clear();
            LoadSelectionForPreset(copy);
            mod.WriteSettings();
        }

        private static EquipmentDefPreset ClonePreset(EquipmentDefPreset p)
        {
            return new EquipmentDefPreset(p.CategoryId, p.Name, p.Target)
            {
                Description = p.Description,
                DefNamePrefix = p.DefNamePrefix,
                LabelSuffix = p.LabelSuffix,
                OverrideDescription = p.OverrideDescription,
                CustomDescription = p.CustomDescription,
                OverrideStackLimit = p.OverrideStackLimit,
                StackLimit = p.StackLimit,
                OverrideThingCategories = p.OverrideThingCategories,
                UseLillyEquipmentPresetCategory = p.UseLillyEquipmentPresetCategory,
                ThingCategoryDefNames = new List<string>(p.ThingCategoryDefNames ?? new List<string>()),
                OverrideCraftingCosts = p.OverrideCraftingCosts,
                CraftingCosts = CloneCraftingCosts(p.CraftingCosts),
                OverrideRecipeWorkAmount = p.OverrideRecipeWorkAmount,
                RecipeWorkAmount = p.RecipeWorkAmount,
                OverrideCostStuffCount = p.OverrideCostStuffCount,
                CostStuffCount = p.CostStuffCount,
                OverrideStuffCategories = p.OverrideStuffCategories,
                StuffCategoryDefNames = new List<string>(p.StuffCategoryDefNames ?? new List<string>()),
                RecipeUserMode = p.RecipeUserMode,
                RecipeUserDefNames = new List<string>(p.RecipeUserDefNames ?? new List<string>()),
                DedicatedEquipmentWorkTableDefaultInitialized = p.DedicatedEquipmentWorkTableDefaultInitialized,
                StatBases = CloneStats(p.StatBases),
                StatFactors = CloneStats(p.StatFactors),
                StatOffsets = CloneStats(p.StatOffsets),
                SelectedSourceDefNames = new List<string>(p.SelectedSourceDefNames ?? new List<string>()),
                ReplaceTradeTags = p.ReplaceTradeTags,
                TradeTags = new List<string>(p.TradeTags),
                ReplaceApparelTags = p.ReplaceApparelTags,
                ApparelTags = new List<string>(p.ApparelTags),
                ReplaceBodyPartGroups = p.ReplaceBodyPartGroups,
                BodyPartGroupDefNames = new List<string>(p.BodyPartGroupDefNames),
                ReplaceApparelLayers = p.ReplaceApparelLayers,
                ApparelLayerDefNames = new List<string>(p.ApparelLayerDefNames),
                OverrideMeleePower = p.OverrideMeleePower,
                MeleePower = p.MeleePower,
                OverrideMeleeArmorPenetration = p.OverrideMeleeArmorPenetration,
                MeleeArmorPenetration = p.MeleeArmorPenetration,
                OverrideMeleeCooldown = p.OverrideMeleeCooldown,
                MeleeCooldown = p.MeleeCooldown,
                OverrideRangedRange = p.OverrideRangedRange,
                RangedRange = p.RangedRange,
                OverrideBurstShotCount = p.OverrideBurstShotCount,
                BurstShotCount = p.BurstShotCount,
                OverrideRangedWarmup = p.OverrideRangedWarmup,
                RangedWarmup = p.RangedWarmup,
                OverrideRangedCooldown = p.OverrideRangedCooldown,
                RangedCooldown = p.RangedCooldown
            };
        }

        private static List<EquipmentCraftingCost> CloneCraftingCosts(List<EquipmentCraftingCost> source)
        {
            return (source ?? new List<EquipmentCraftingCost>())
                .Where(entry => entry != null)
                .Select(entry => new EquipmentCraftingCost(entry.ThingDefName, entry.Count))
                .ToList();
        }

        private static List<EquipmentStatOverride> CloneStats(List<EquipmentStatOverride> source)
        {
            return (source ?? new List<EquipmentStatOverride>())
                .Select(x => x == null ? null
                    : new EquipmentStatOverride(x.StatDefName, x.Value) { Enabled = x.Enabled }).ToList();
        }

        private void DeletePreset(EquipmentDefPreset preset)
        {
            settings.Presets.Remove(preset);
            settings.CloneBindings.RemoveAll(x => x.PresetId == preset.Id);
            selectedPresetId = settings.Presets.FirstOrDefault(x => x.CategoryId == selectedCategoryId)?.Id;
            statNumericBuffers.Clear();
            LoadSelectionForPreset(settings.GetPreset(selectedPresetId));
            mod.WriteSettings();
        }

        private static string TargetLabel(EquipmentPresetTarget target)
        {
            switch (target)
            {
                case EquipmentPresetTarget.Apparel: return "의류";
                case EquipmentPresetTarget.Weapon: return "무기";
                default: return "전체 장비";
            }
        }
    }
}
