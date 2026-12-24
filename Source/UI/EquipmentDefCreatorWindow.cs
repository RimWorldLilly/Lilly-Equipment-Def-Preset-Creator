using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lilly.EquipmentDefPresetCreator.Defs;
using Lilly.EquipmentDefPresetCreator.Generation;
using Lilly.EquipmentDefPresetCreator.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.EquipmentDefPresetCreator.UI
{
    public sealed class EquipmentDefCreatorWindow : Window
    {
        private enum PresetEditorTab { General, Stats, ThingCategory, TradeTags, CraftingMaterials, CraftingOptions, RecipeWorktables, Apparel, BodyParts, ApparelLayers, Weapon, CloneTargets }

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
        private ThingDef comparisonDef;
        private bool comparisonDefPickerOpen;
        private string comparisonDefSearch = string.Empty;
        private string selectedComparisonDefModKey = string.Empty;
        private Vector2 comparisonDefModScroll;
        private Vector2 comparisonDefTileScroll;

        private Vector2 categoryScroll;
        private Vector2 presetScroll;
        private readonly Dictionary<PresetEditorTab, Vector2> editorScrollByTab =
            new Dictionary<PresetEditorTab, Vector2>();
        private readonly Dictionary<PresetEditorTab, float> editorContentHeightByTab =
            new Dictionary<PresetEditorTab, float>();
        private float editorViewportHeight;
        private PresetEditorTab selectedEditorTab = PresetEditorTab.General;
        private Vector2 sourceScroll;

        private string selectedCategoryId;
        private string selectedPresetId;
        private string categoryNameBuffer = "";
        private string editingCategoryId = "";
        private string editingCategoryNameBuffer = "";
        private string presetSearch = "";
        private string sourceSearch = "";
        private string statSearch = "";
        private string selectedStatModFilter = "__ALL_STAT_MODS__";
        private const string AllStatModsFilter = "__ALL_STAT_MODS__";
        private string tradeTagSearch = "";
        private string apparelTagSearch = "";
        private string bodyPartGroupSearch = "";
        private string apparelLayerSearch = "";
        private string apparelLayerCustomDefName = "Lilly_CustomLayer";
        private string apparelLayerCustomLabel = "커스텀 레이어";
        private string apparelLayerCustomDrawOrder = "0";
        private readonly Dictionary<string, string> apparelLayerDrawOrderBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private string commonStatPresetName = "";
        private string copiedOptionListType;
        private List<string> copiedOptionListValues = new List<string>();
        private readonly Dictionary<string, string> optionListPresetNameBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private List<EquipmentStatOverride> copiedStatBases;
        private List<EquipmentStatOverride> copiedStatFactors;
        private List<EquipmentStatOverride> copiedStatOffsets;
        private bool copiedClearOriginalStats;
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
        private readonly HashSet<string> collapsedPresetCategories = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> selectedModGroupByList = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector2> groupedListLeftScroll = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector2> groupedListRightScroll = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private string selectedCraftingMaterialCategoryDefName = string.Empty;
        private Vector2 craftingMaterialCategoryScroll;
        private Vector2 craftingMaterialListScroll;
        private readonly Dictionary<string, string> bodyPartGroupHierarchyInfo = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> statNumericBuffers = new Dictionary<string, string>(StringComparer.Ordinal);

        public EquipmentDefCreatorWindow(EquipmentDefPresetCreatorMod mod)
        {
            this.mod = mod;
            settings = mod.Settings;
            settings.EnsureDefaults();
            CacheBodyPartGroupHierarchyInfo();
            selectedCategoryId = settings.Categories.FirstOrDefault()?.Id;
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
            const float buttonHeight = 26f;
            const float gap = 5f;
            const float comparisonButtonWidth = 104f;
            const float comparisonLabelWidth = 190f;
            const float categoryAreaWidth = 180f;
            const float deleteButtonWidth = 104f;
            const float saveButtonWidth = 72f;

            EquipmentDefPreset preset = settings.GetPreset(selectedPresetId);
            float controlsWidth = comparisonButtonWidth + gap + comparisonLabelWidth;
            if (preset != null)
                controlsWidth += gap + categoryAreaWidth + gap + deleteButtonWidth + gap + saveButtonWidth;

            float controlsX = rect.xMax - controlsWidth - 42f;
            Rect titleRect = new Rect(rect.x, rect.y, Mathf.Max(80f, controlsX - rect.x - gap), buttonHeight);
            const string headerTitle = "Lilly 장비 Def 프리셋 제작기 · 프리셋 관리";
            Widgets.Label(titleRect, Text.ClampTextWithEllipsis(titleRect, headerTitle));

            float x = controlsX;
            Rect comparisonButtonRect = new Rect(x, rect.y, comparisonButtonWidth, buttonHeight);
            if (Widgets.ButtonText(comparisonButtonRect,
                comparisonDefPickerOpen ? "비교 Def 닫기" : "비교 Def 선택"))
                comparisonDefPickerOpen = !comparisonDefPickerOpen;
            TooltipHandler.TipRegion(comparisonButtonRect,
                "스탯 표에서 원본 값을 확인할 장비 Def를 모드별 아이콘 목록에서 선택합니다.");

            x = comparisonButtonRect.xMax + gap;
            Rect comparisonLabelRect = new Rect(x, rect.y, comparisonLabelWidth, buttonHeight);
            string comparisonLabel = comparisonDef == null ? "선택 안 됨" : comparisonDef.LabelCap.ToString();
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            bool oldWordWrap = Text.WordWrap;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            Widgets.Label(comparisonLabelRect.ContractedBy(4f),
                Text.ClampTextWithEllipsis(comparisonLabelRect.ContractedBy(4f), comparisonLabel));
            Text.WordWrap = oldWordWrap;
            Text.Anchor = oldAnchor;
            Text.Font = oldFont;
            TooltipHandler.TipRegion(comparisonLabelRect,
                comparisonDef == null
                    ? "비교할 Def가 선택되지 않았습니다."
                    : "표시 이름: " + comparisonDef.LabelCap
                      + "\nDefName: " + comparisonDef.defName
                      + "\n출처 모드: " + (comparisonDef.modContentPack?.Name ?? "Core"));

            if (preset == null)
                return;

            x = comparisonLabelRect.xMax + gap;
            Rect categoryRect = new Rect(x, rect.y, categoryAreaWidth, buttonHeight);
            DrawPresetCategorySelector(categoryRect, preset);

            x = categoryRect.xMax + gap;
            Rect deleteRect = new Rect(x, rect.y, deleteButtonWidth, buttonHeight);
            if (Widgets.ButtonText(deleteRect, "프리셋 삭제"))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "'" + preset.Name + "' 프리셋을 삭제할까요?\n저장된 설정과 복제 대상 선택도 함께 삭제됩니다.",
                    () => DeletePreset(preset),
                    true,
                    "프리셋 삭제 확인"));
            }
            TooltipHandler.TipRegion(deleteRect, "현재 프리셋과 해당 프리셋에 저장된 복제 대상 선택도 함께 삭제합니다.");

            x = deleteRect.xMax + gap;
            Rect saveRect = new Rect(x, rect.y, saveButtonWidth, buttonHeight);
            if (Widgets.ButtonText(saveRect, "저장"))
                mod.WriteSettings();
            TooltipHandler.TipRegion(saveRect, "현재 프리셋의 모든 설정을 저장합니다.");
        }

        private void DrawComparisonDefPicker(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            const float rowHeight = 24f;
            const float gap = 6f;
            float y = inner.y;

            Rect titleRect = new Rect(inner.x, y, inner.width - 190f, rowHeight);
            Widgets.Label(titleRect, "비교할 장비 Def 선택");
            TooltipHandler.TipRegion(titleRect,
                "복제 대상 탭과 같은 모드별 탐색 방식으로 비교할 의류·무기 Def를 선택합니다.");
            Rect clearRect = new Rect(inner.xMax - 184f, y, 88f, rowHeight);
            if (Widgets.ButtonText(clearRect, "선택 해제"))
                comparisonDef = null;
            TooltipHandler.TipRegion(clearRect, "현재 선택된 비교 Def를 해제합니다.");
            Rect closeRect = new Rect(clearRect.xMax + gap, y, 90f, rowHeight);
            if (Widgets.ButtonText(closeRect, "편집기로 돌아가기"))
                comparisonDefPickerOpen = false;
            y += rowHeight + 3f;

            string currentComparison = comparisonDef == null
                ? "현재 비교 Def: 선택 안 됨"
                : "현재 비교 Def: " + comparisonDef.LabelCap + " [" + comparisonDef.defName + "]";
            Rect currentRect = new Rect(inner.x, y, inner.width, 20f);
            Widgets.Label(currentRect, Text.ClampTextWithEllipsis(currentRect, currentComparison));
            y += 22f;

            const float searchLabelWidth = 48f;
            Widgets.Label(new Rect(inner.x, y, searchLabelWidth, rowHeight), "검색 :");
            Rect searchRect = new Rect(inner.x + searchLabelWidth, y,
                inner.width - searchLabelWidth, rowHeight);
            comparisonDefSearch = Widgets.TextField(searchRect, comparisonDefSearch ?? string.Empty);
            TooltipHandler.TipRegion(searchRect,
                "표시 이름, DefName, 출처 모드 이름 또는 PackageId로 의류와 무기를 검색합니다.");
            y += rowHeight + 5f;

            string query = (comparisonDefSearch ?? string.Empty).Trim();
            List<ThingDef> visible = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && (def.IsApparel || def.IsWeapon))
                .Where(def => query.Length == 0
                    || (def.label ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || def.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || (def.modContentPack?.Name ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || (def.modContentPack?.PackageId ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label ?? def.defName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .ToList();
            List<SourceModGroup> groups = BuildSourceModGroups(visible);

            if (!groups.Any(group => group.Key == selectedComparisonDefModKey))
            {
                selectedComparisonDefModKey = groups.FirstOrDefault()?.Key ?? string.Empty;
                comparisonDefModScroll = Vector2.zero;
                comparisonDefTileScroll = Vector2.zero;
            }

            const float panelGap = 6f;
            float leftWidth = Mathf.Clamp(inner.width * 0.25f, 185f, 275f);
            leftWidth = Mathf.Min(leftWidth, Mathf.Max(150f, inner.width * 0.40f));
            Rect leftPane = new Rect(inner.x, y, leftWidth, inner.yMax - y - 22f);
            Rect rightPane = new Rect(leftPane.xMax + panelGap, y,
                inner.xMax - leftPane.xMax - panelGap, leftPane.height);
            Widgets.DrawMenuSection(leftPane);
            Widgets.DrawMenuSection(rightPane);

            Rect leftTitle = new Rect(leftPane.x + 6f, leftPane.y + 4f, leftPane.width - 12f, 21f);
            Widgets.Label(leftTitle, "출처 모드 (" + groups.Count + ")");
            Rect leftList = new Rect(leftPane.x + 4f, leftTitle.yMax + 2f,
                leftPane.width - 8f, leftPane.yMax - leftTitle.yMax - 10f);
            Rect leftView = new Rect(0f, 0f, leftList.width - 16f,
                Mathf.Max(leftList.height, groups.Count * 26f));
            Widgets.BeginScrollView(leftList, ref comparisonDefModScroll, leftView);
            float leftY = 0f;
            foreach (SourceModGroup group in groups)
            {
                Rect row = new Rect(0f, leftY, leftView.width, 25f);
                bool selectedGroup = group.Key == selectedComparisonDefModKey;
                if (selectedGroup) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                if (Widgets.ButtonInvisible(row))
                {
                    if (selectedComparisonDefModKey != group.Key)
                    {
                        selectedComparisonDefModKey = group.Key;
                        comparisonDefTileScroll = Vector2.zero;
                    }
                }
                Widgets.Label(new Rect(row.x + 5f, row.y + 2f, row.width - 10f, 21f),
                    Text.ClampTextWithEllipsis(row, group.Label + " (" + group.Items.Count + ")"));
                TooltipHandler.TipRegion(row, "출처 모드: " + group.Label
                    + (string.IsNullOrWhiteSpace(group.PackageId) ? string.Empty : "\nPackageId: " + group.PackageId));
                leftY += 26f;
            }
            Widgets.EndScrollView();

            SourceModGroup activeGroup = groups.FirstOrDefault(group =>
                group.Key == selectedComparisonDefModKey);
            Rect rightTitle = new Rect(rightPane.x + 6f, rightPane.y + 4f,
                rightPane.width - 12f, 21f);
            Widgets.Label(rightTitle, activeGroup == null
                ? "장비 목록"
                : activeGroup.Label + " · " + activeGroup.Items.Count + "개");
            Rect tileList = new Rect(rightPane.x + 4f, rightTitle.yMax + 2f,
                rightPane.width - 8f, rightPane.yMax - rightTitle.yMax - 10f);

            List<ThingDef> items = activeGroup?.Items ?? new List<ThingDef>();
            const float tileStride = SourceTileSize + SourceTileGap;
            int columns = Mathf.Max(1, Mathf.FloorToInt(
                (tileList.width - 16f + SourceTileGap) / tileStride));
            int rows = Mathf.CeilToInt(items.Count / (float)columns);
            Rect tileView = new Rect(0f, 0f, Mathf.Max(0f, tileList.width - 16f),
                Mathf.Max(tileList.height, rows * tileStride));
            Widgets.BeginScrollView(tileList, ref comparisonDefTileScroll, tileView);
            float top = comparisonDefTileScroll.y;
            float bottom = comparisonDefTileScroll.y + tileList.height;
            if (items.Count == 0)
            {
                Widgets.Label(new Rect(6f, 6f, tileView.width - 12f, 24f),
                    query.Length == 0 ? "표시할 장비가 없습니다." : "검색 결과가 없습니다.");
            }
            else
            {
                int firstRow = Mathf.Clamp(Mathf.FloorToInt(top / tileStride), 0, Mathf.Max(0, rows - 1));
                int lastRow = Mathf.Clamp(Mathf.CeilToInt(bottom / tileStride), 0, Mathf.Max(0, rows - 1));
                int firstIndex = firstRow * columns;
                int lastIndex = Mathf.Min(items.Count, (lastRow + 1) * columns);
                for (int i = firstIndex; i < lastIndex; i++)
                {
                    ThingDef item = items[i];
                    int column = i % columns;
                    int row = i / columns;
                    Rect tile = new Rect(column * tileStride, row * tileStride,
                        SourceTileSize, SourceTileSize);
                    bool selected = comparisonDef == item;
                    Widgets.DrawBoxSolid(tile, selected
                        ? new Color(0.18f, 0.42f, 0.62f, 0.48f)
                        : new Color(0f, 0f, 0f, 0.18f));
                    if (item.uiIcon != null)
                        Widgets.DrawTextureFitted(tile, item.uiIcon, 1f);
                    else
                        Widgets.Label(tile, "?");
                    if (selected) Widgets.DrawBox(tile, 2);
                    if (Widgets.ButtonInvisible(tile))
                    {
                        comparisonDef = item;
                        comparisonDefPickerOpen = false;
                    }
                    TooltipHandler.TipRegion(tile,
                        (item.label ?? item.defName) + "\nDefName: " + item.defName
                        + "\n출처 모드: " + (item.modContentPack?.Name ?? "Core")
                        + (string.IsNullOrWhiteSpace(item.modContentPack?.PackageId)
                            ? string.Empty : "\nPackageId: " + item.modContentPack.PackageId)
                        + "\n클릭하여 스탯 비교 Def로 선택합니다.");
                }
            }
            Widgets.EndScrollView();

            Rect countRect = new Rect(inner.x, inner.yMax - 19f, inner.width, 18f);
            Widgets.Label(countRect, "검색 결과 " + visible.Count
                + "개 · 선택된 비교 Def " + (comparisonDef == null ? "없음" : comparisonDef.defName));
        }

        private void DrawPresetManager(Rect rect)
        {
            float gap = 8f;
            float categoryWidth = Mathf.Max(155f, rect.width * 0.17f);
            float presetWidth = Mathf.Max(105f, rect.width * 0.115f);
            float listWidth = Mathf.Max(120f, Mathf.Min((categoryWidth + presetWidth) * 0.5f, rect.width * 0.21f));
            Rect list = new Rect(rect.x, rect.y, listWidth, rect.height);
            Rect editor = new Rect(list.xMax + gap, rect.y, rect.xMax - list.xMax - gap, rect.height);
            DrawPresetListPanel(list);
            DrawPresetEditorPanel(editor);
        }

        private void DrawPresetListPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            float y = inner.y;
            if (string.IsNullOrEmpty(selectedCategoryId))
                selectedCategoryId = settings.Categories.FirstOrDefault()?.Id;

            Rect title = new Rect(inner.x, y, inner.width, 24f);
            Widgets.Label(title, "분류 및 프리셋");
            TooltipHandler.TipRegion(title, "분류별로 프리셋을 묶어 관리합니다. 각 분류 행 오른쪽에서 이름 변경과 삭제를 할 수 있습니다.");
            y += 26f;

            const float gap = 4f;
            const float rowHeight = 23f;
            const float searchLabelWidth = 48f;
            Widgets.Label(new Rect(inner.x, y, searchLabelWidth, rowHeight), "검색 :");
            Rect search = new Rect(inner.x + searchLabelWidth, y,
                inner.width - searchLabelWidth, rowHeight);
            presetSearch = Widgets.TextField(search, presetSearch ?? string.Empty);
            TooltipHandler.TipRegion(search, "모든 분류에서 프리셋 이름과 설명을 검색합니다.");
            y += 26f;

            const float categoryLabelWidth = 58f;
            const float addCategoryButtonWidth = 76f;
            Widgets.Label(new Rect(inner.x, y, categoryLabelWidth, rowHeight), "새 분류");
            Rect categoryName = new Rect(inner.x + categoryLabelWidth, y,
                Mathf.Max(50f, inner.width - categoryLabelWidth - addCategoryButtonWidth - gap), rowHeight);
            categoryNameBuffer = Widgets.TextField(categoryName, categoryNameBuffer ?? string.Empty);
            TooltipHandler.TipRegion(categoryName, "추가할 분류의 이름을 입력합니다.");
            Rect addCategory = new Rect(categoryName.xMax + gap, y, addCategoryButtonWidth, rowHeight);
            if (Widgets.ButtonText(addCategory, "분류 추가"))
                AddCategoryFromInput();
            y += 27f;

            float half = (inner.width - gap) * 0.5f;
            if (Widgets.ButtonText(new Rect(inner.x, y, half, 24f), "+ 새 프리셋"))
                CreatePreset();
            if (Widgets.ButtonText(new Rect(inner.x + half + gap, y, half, 24f), "선택 복제"))
                DuplicatePreset();
            y += 28f;

            Rect listRect = new Rect(inner.x, y, inner.width, inner.yMax - y);
            string query = (presetSearch ?? string.Empty).Trim();
            var categoryItems = new Dictionary<string, List<EquipmentDefPreset>>(StringComparer.Ordinal);
            float contentHeight = 0f;
            foreach (EquipmentPresetCategory category in settings.Categories
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
            {
                bool categoryMatches = query.Length > 0
                    && (category.Name ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                List<EquipmentDefPreset> visible = settings.Presets
                    .Where(item => item.CategoryId == category.Id)
                    .Where(item => categoryMatches || query.Length == 0
                        || (item.Name ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                        || (item.Description ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
                if (query.Length > 0 && !categoryMatches && visible.Count == 0) continue;
                categoryItems[category.Id] = visible;
                contentHeight += 29f;
                if (query.Length > 0 || !collapsedPresetCategories.Contains(category.Id))
                    contentHeight += visible.Count * 52f;
            }

            Rect view = new Rect(0f, 0f, listRect.width - 18f,
                Mathf.Max(listRect.height, contentHeight + 4f));
            Widgets.BeginScrollView(listRect, ref presetScroll, view);
            float rowY = 0f;
            foreach (EquipmentPresetCategory category in settings.Categories
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
            {
                if (!categoryItems.TryGetValue(category.Id, out List<EquipmentDefPreset> visible))
                    continue;

                bool collapsed = query.Length == 0 && collapsedPresetCategories.Contains(category.Id);
                int total = settings.Presets.Count(item => item.CategoryId == category.Id);
                Rect header = new Rect(0f, rowY, view.width - 4f, 25f);
                if (category.Id == selectedCategoryId)
                    Widgets.DrawHighlightSelected(header);
                else
                    Widgets.DrawBoxSolid(header, new Color(0.12f, 0.14f, 0.17f, 0.72f));

                const float headerGap = 3f;
                const float renameButtonWidth = 60f;
                const float deleteButtonWidth = 46f;
                const float addPresetButtonWidth = 25f;
                float nameWidth = Mathf.Max(55f, header.width - renameButtonWidth
                    - deleteButtonWidth - addPresetButtonWidth - headerGap * 3f - 8f);
                Rect nameRect = new Rect(header.x + 4f, rowY + 2f, nameWidth, 21f);

                if (string.Equals(editingCategoryId, category.Id, StringComparison.Ordinal))
                {
                    editingCategoryNameBuffer = Widgets.TextField(nameRect,
                        editingCategoryNameBuffer ?? category.Name);
                    Rect saveName = new Rect(nameRect.xMax + headerGap, rowY + 1f,
                        44f, 23f);
                    Rect cancelName = new Rect(saveName.xMax + headerGap, rowY + 1f,
                        44f, 23f);
                    if (Widgets.ButtonText(saveName, "저장"))
                        RenameCategory(category);
                    if (Widgets.ButtonText(cancelName, "취소"))
                    {
                        editingCategoryId = string.Empty;
                        editingCategoryNameBuffer = string.Empty;
                    }
                    TooltipHandler.TipRegion(nameRect, "분류 이름을 수정한 뒤 저장을 누르세요.");
                }
                else
                {
                    if (Widgets.ButtonInvisible(nameRect))
                    {
                        if (collapsed) collapsedPresetCategories.Remove(category.Id);
                        else collapsedPresetCategories.Add(category.Id);
                        selectedCategoryId = category.Id;
                    }
                    Widgets.Label(nameRect,
                        Text.ClampTextWithEllipsis(nameRect,
                            (collapsed ? "▶ " : "▼ ") + category.Name + " (" + total + ")"));

                    Rect renameCategory = new Rect(nameRect.xMax + headerGap, rowY + 1f,
                        renameButtonWidth, 23f);
                    if (Widgets.ButtonText(renameCategory, "이름 변경"))
                    {
                        editingCategoryId = category.Id;
                        editingCategoryNameBuffer = category.Name;
                    }
                    TooltipHandler.TipRegion(renameCategory, "'" + category.Name + "' 분류 이름 변경");

                    Rect deleteCategory = new Rect(renameCategory.xMax + headerGap, rowY + 1f,
                        deleteButtonWidth, 23f);
                    bool canDeleteCategory = settings.Categories.Count > 1;
                    if (!canDeleteCategory) GUI.color = Color.gray;
                    if (Widgets.ButtonText(deleteCategory, "삭제") && canDeleteCategory)
                        DeleteCategory(category);
                    GUI.color = Color.white;
                    TooltipHandler.TipRegion(deleteCategory, canDeleteCategory
                        ? "이 분류를 삭제하고 소속 프리셋은 다른 분류로 이동합니다."
                        : "마지막 분류는 삭제할 수 없습니다.");

                    Rect addPreset = new Rect(deleteCategory.xMax + headerGap, rowY + 1f,
                        addPresetButtonWidth, 23f);
                    if (Widgets.ButtonText(addPreset, "+"))
                    {
                        selectedCategoryId = category.Id;
                        collapsedPresetCategories.Remove(category.Id);
                        CreatePreset();
                    }
                    TooltipHandler.TipRegion(addPreset, category.Name + " 분류에 프리셋 추가");
                }
                rowY += 29f;

                if (!collapsed)
                {
                    foreach (EquipmentDefPreset preset in visible)
                    {
                        Rect row = new Rect(10f, rowY, view.width - 10f, 48f);
                        if (preset.Id == selectedPresetId) Widgets.DrawHighlightSelected(row);
                        else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                        if (Widgets.ButtonInvisible(row))
                        {
                            SaveSelectionForPreset(settings.GetPreset(selectedPresetId));
                            SaveSourceScrollForCurrentCategory();
                            selectedPresetId = preset.Id;
                            selectedCategoryId = preset.CategoryId;
                            statNumericBuffers.Clear();
                            pendingCraftingMaterialDefNames.Clear();
                            craftingCostCountBuffers.Clear();
                            LoadSelectionForPreset(preset);
                            RestoreSourceScrollForCategory(preset.CategoryId);
                        }
                        Widgets.Label(new Rect(row.x + 6f, row.y + 3f,
                            row.width - 12f, 19f), preset.Name);
                        Widgets.Label(new Rect(row.x + 6f, row.y + 22f,
                            row.width - 12f, 19f),
                            TargetLabel(preset.Target) + " · " + preset.Description);
                        rowY += 52f;
                    }
                }
            }
            Widgets.EndScrollView();
        }

        private void AddCategoryFromInput()
        {
            string name = (categoryNameBuffer ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                Messages.Message("새 분류 이름을 입력하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            if (settings.Categories.Any(item =>
                string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                Messages.Message("같은 이름의 분류가 이미 있습니다.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            var category = new EquipmentPresetCategory(name);
            settings.Categories.Add(category);
            selectedCategoryId = category.Id;
            collapsedPresetCategories.Remove(category.Id);
            categoryNameBuffer = string.Empty;
            presetScroll = Vector2.zero;
            mod.WriteSettings();
        }

        private void RenameCategory(EquipmentPresetCategory category)
        {
            if (category == null)
                return;

            string name = (editingCategoryNameBuffer ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                Messages.Message("분류 이름을 입력하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            if (settings.Categories.Any(item => item.Id != category.Id
                && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                Messages.Message("같은 이름의 분류가 이미 있습니다.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            category.Name = name;
            selectedCategoryId = category.Id;
            editingCategoryId = string.Empty;
            editingCategoryNameBuffer = string.Empty;
            mod.WriteSettings();
        }

        private void DrawPresetEditorPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            if (comparisonDefPickerOpen)
            {
                DrawComparisonDefPicker(rect.ContractedBy(8f));
                return;
            }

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
            const float tabGap = 4f;
            const float tabPadding = 5f;
            const float minimumSingleLineTabWidth = 96f;
            float singleLineTabWidth = (inner.width - tabPadding * 2f
                - tabGap * (tabs.Count - 1)) / tabs.Count;
            bool useTwoLineTabs = tabs.Count > 6 && singleLineTabWidth < minimumSingleLineTabWidth;
            int tabsPerRow = useTwoLineTabs ? Mathf.CeilToInt(tabs.Count / 2f) : tabs.Count;
            int tabRows = Mathf.CeilToInt(tabs.Count / (float)tabsPerRow);
            float tabHeight = useTwoLineTabs ? 26f : 28f;
            const float tabRowGap = 3f;
            float tabBarHeight = 6f + tabRows * tabHeight
                + (useTwoLineTabs ? (tabRows - 1) * tabRowGap : 0f);
            Rect tabBar = new Rect(inner.x, inner.y + 30f, inner.width, tabBarHeight);
            Widgets.DrawBoxSolidWithOutline(tabBar, new Color(0.075f, 0.085f, 0.10f, 1f), new Color(0.36f, 0.40f, 0.45f, 1f));
            float tabWidth = (tabBar.width - tabPadding * 2f - tabGap * (tabsPerRow - 1)) / tabsPerRow;
            for (int i = 0; i < tabs.Count; i++)
            {
                PresetEditorTab tabItem = tabs[i];
                int row = useTwoLineTabs ? i / tabsPerRow : 0;
                int column = useTwoLineTabs ? i % tabsPerRow : i;
                Rect tabRect = new Rect(
                    tabBar.x + tabPadding + column * (tabWidth + tabGap),
                    tabBar.y + 3f + row * (tabHeight + tabRowGap),
                    tabWidth, tabHeight);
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
                Color oldColor = GUI.color;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = selected ? Color.white : (hovered ? new Color(0.94f, 0.96f, 0.99f, 1f) : new Color(0.78f, 0.81f, 0.85f, 1f));
                Widgets.Label(tabRect.ContractedBy(2f), PresetEditorTabLabel(tabItem));
                GUI.color = oldColor;
                Text.Anchor = oldAnchor;
            }

            Rect tabActions = new Rect(inner.x, tabBar.yMax + 5f, inner.width, 25f);
            DrawPresetTabActionBar(tabActions, preset, selectedEditorTab);
            float contentY = tabActions.yMax + 5f;
            Rect contentRect = new Rect(inner.x, contentY, inner.width, Mathf.Max(80f, inner.yMax - contentY));
            editorViewportHeight = contentRect.height;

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
                    case PresetEditorTab.RecipeWorktables: DrawRecipeWorktableSettings(preset, width, ref y); break;
                    case PresetEditorTab.Apparel: DrawPresetApparelSettings(preset, width, ref y); break;
                    case PresetEditorTab.BodyParts: DrawBodyPartSettings(preset, width, ref y); break;
                    case PresetEditorTab.ApparelLayers: DrawApparelLayerSettings(preset, width, ref y); break;
                    case PresetEditorTab.Weapon: DrawPresetWeaponSettings(preset, width, ref y); break;
                }
                editorContentHeightByTab[selectedEditorTab] = Mathf.Max(contentRect.height, y + 12f);
                editorScrollByTab[selectedEditorTab] = scrollPosition;
                Widgets.EndScrollView();
            }

        }

        private void DrawPresetCategorySelector(Rect rect, EquipmentDefPreset preset)
        {
            const float categoryLabelWidth = 72f;
            const float categoryGap = 6f;
            float categoryButtonWidth = Mathf.Min(220f, rect.width - categoryLabelWidth - categoryGap);
            if (categoryButtonWidth < 80f) return;

            Widgets.Label(new Rect(rect.x, rect.y, categoryLabelWidth, rect.height), "소속 분류");
            EquipmentPresetCategory currentCategory = settings.GetCategory(preset.CategoryId);
            string currentCategoryName = currentCategory?.Name ?? "분류 없음";
            Rect categoryButton = new Rect(rect.x + categoryLabelWidth + categoryGap, rect.y,
                categoryButtonWidth, rect.height);
            if (Widgets.ButtonText(categoryButton, currentCategoryName + " ▼"))
            {
                List<FloatMenuOption> categoryOptions = settings.Categories
                    .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(category => new FloatMenuOption(category.Name,
                        () => MovePresetToCategory(preset, category)))
                    .ToList();
                Find.WindowStack.Add(new FloatMenu(categoryOptions));
            }

            TooltipHandler.TipRegion(categoryButton,
                "현재 프리셋이 속한 분류입니다. 다른 분류를 선택하면 프리셋을 이동합니다. "
                + "프리셋 설정과 복제 대상은 변경되지 않습니다.");
        }

        private static List<PresetEditorTab> GetAvailablePresetEditorTabs(EquipmentDefPreset preset)
        {
            var tabs = new List<PresetEditorTab>
            {
                PresetEditorTab.General, PresetEditorTab.Stats, PresetEditorTab.ThingCategory,
                PresetEditorTab.TradeTags, PresetEditorTab.CraftingMaterials, PresetEditorTab.CraftingOptions,
                PresetEditorTab.RecipeWorktables
            };
            if (preset.Target != EquipmentPresetTarget.Weapon)
            {
                tabs.Add(PresetEditorTab.Apparel);
                tabs.Add(PresetEditorTab.BodyParts);
                tabs.Add(PresetEditorTab.ApparelLayers);
            }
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
                case PresetEditorTab.RecipeWorktables: return "레시피 제작대";
                case PresetEditorTab.Apparel: return "어필 태그";
                case PresetEditorTab.BodyParts: return "바디 파츠";
                case PresetEditorTab.ApparelLayers: return "어필 레이어";
                case PresetEditorTab.Weapon: return "무기";
                case PresetEditorTab.CloneTargets: return "복제 대상";
                default: return tab.ToString();
            }
        }
        private void DrawPresetTabActionBar(Rect rect, EquipmentDefPreset preset, PresetEditorTab tabType)
        {
            string key = tabType.ToString();
            bool isCommonStatsTab = tabType == PresetEditorTab.Stats;
            string name = isCommonStatsTab
                ? commonStatPresetName
                : (tabPresetNameBuffers.TryGetValue(key, out string storedName) ? storedName : string.Empty);

            const float gap = 4f;
            float buttonWidth = Mathf.Max(48f, (rect.width - 132f - gap * 4f) / 4f);
            float nameWidth = Mathf.Max(70f, rect.width - buttonWidth * 4f - gap * 4f);
            if (nameWidth > 190f)
            {
                buttonWidth = (rect.width - 190f - gap * 4f) / 4f;
                nameWidth = 190f;
            }

            Rect nameRect = new Rect(rect.x, rect.y, nameWidth, rect.height);
            string updatedName = Widgets.TextField(nameRect, name ?? string.Empty);
            if (isCommonStatsTab) commonStatPresetName = updatedName;
            else tabPresetNameBuffers[key] = updatedName;
            TooltipHandler.TipRegion(nameRect, isCommonStatsTab
                ? "공통 스탯 템플릿 이름입니다. 스탯 탭의 전체 복사·붙여넣기·저장·불러오기에 사용합니다."
                : "현재 탭 전체 설정 템플릿 이름입니다.");

            Rect saveRect = new Rect(nameRect.xMax + gap, rect.y, buttonWidth, rect.height);
            if (Widgets.ButtonText(saveRect, "탭 저장"))
            {
                if (isCommonStatsTab) SaveCommonStatPreset(preset);
                else SavePresetTabTemplate(preset, tabType);
            }
            TooltipHandler.TipRegion(saveRect, isCommonStatsTab
                ? "공통 스탯 템플릿을 이름 지정해 저장합니다."
                : "현재 탭 전체 설정을 이름 지정해 저장합니다.");

            Rect loadRect = new Rect(saveRect.xMax + gap, rect.y, buttonWidth, rect.height);
            if (Widgets.ButtonText(loadRect, "탭 불러오기"))
            {
                if (isCommonStatsTab) OpenCommonStatPresetMenu(preset);
                else OpenPresetTabTemplateMenu(preset, tabType);
            }
            TooltipHandler.TipRegion(loadRect, isCommonStatsTab
                ? "저장된 공통 스탯 템플릿 또는 이전 버전의 스탯 탭 템플릿을 불러옵니다."
                : "현재 탭 종류로 저장한 탭 전체 설정을 불러옵니다.");

            Rect copyRect = new Rect(loadRect.xMax + gap, rect.y, buttonWidth, rect.height);
            if (Widgets.ButtonText(copyRect, "탭 복사"))
            {
                if (isCommonStatsTab)
                {
                    CopyCommonStats(preset);
                }
                else
                {
                    if (tabType == PresetEditorTab.CloneTargets) SaveSelectionForPreset(preset);
                    copiedTabPresetSnapshot = ClonePreset(preset);
                    copiedTabPresetType = key;
                    Messages.Message(PresetEditorTabLabel(tabType) + " 탭 설정을 임시 복사했습니다.",
                        MessageTypeDefOf.PositiveEvent, false);
                }
            }
            TooltipHandler.TipRegion(copyRect, isCommonStatsTab
                ? "현재 프리셋의 공통 스탯(Base / Factor / Offset)을 임시 복사합니다."
                : "현재 탭의 모든 설정을 임시 복사합니다.");

            Rect pasteRect = new Rect(copyRect.xMax + gap, rect.y, buttonWidth, rect.height);
            if (Widgets.ButtonText(pasteRect, "탭 붙여넣기"))
            {
                if (isCommonStatsTab)
                {
                    PasteCommonStats(preset);
                }
                else
                {
                    bool canPaste = copiedTabPresetSnapshot != null
                        && string.Equals(copiedTabPresetType, key, StringComparison.Ordinal);
                    if (!canPaste)
                        Messages.Message("같은 종류의 탭을 먼저 복사해야 붙여넣을 수 있습니다.",
                            MessageTypeDefOf.RejectInput, false);
                    else
                    {
                        ApplyPresetTabSnapshot(copiedTabPresetSnapshot, preset, tabType);
                        Messages.Message(PresetEditorTabLabel(tabType) + " 탭 설정을 붙여넣었습니다.",
                            MessageTypeDefOf.PositiveEvent, false);
                    }
                }
            }
            TooltipHandler.TipRegion(pasteRect, isCommonStatsTab
                ? "임시 복사한 공통 스탯을 현재 프리셋에 적용합니다."
                : "같은 종류의 탭에서 복사한 전체 설정을 현재 프리셋에 적용합니다.");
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
                    target.ClearOriginalStats = source.ClearOriginalStats;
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
                    break;
                case PresetEditorTab.RecipeWorktables:
                    target.RecipeUserMode = source.RecipeUserMode;
                    target.RecipeUserDefNames = new List<string>(source.RecipeUserDefNames ?? new List<string>());
                    target.DedicatedEquipmentWorkTableDefaultInitialized = source.DedicatedEquipmentWorkTableDefaultInitialized;
                    break;
                case PresetEditorTab.Apparel:
                    target.ReplaceApparelTags = source.ReplaceApparelTags; target.ApparelTags = new List<string>(source.ApparelTags ?? new List<string>());
                    break;
                case PresetEditorTab.BodyParts:
                    target.ReplaceBodyPartGroups = source.ReplaceBodyPartGroups;
                    target.BodyPartGroupDefNames = new List<string>(source.BodyPartGroupDefNames ?? new List<string>());
                    break;
                case PresetEditorTab.ApparelLayers:
                    target.ReplaceApparelLayers = source.ReplaceApparelLayers;
                    target.ApparelLayerDefNames = new List<string>(source.ApparelLayerDefNames ?? new List<string>());
                    target.ManualApparelLayerDrawOrderOverrides =
                        CloneApparelLayerDrawOrderOverrides(source.ManualApparelLayerDrawOrderOverrides);
                    apparelLayerDrawOrderBuffers.Clear();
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
            Section("Apparel Tags", width, ref y);
            Rect toggle = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(toggle, "Apparel Tags 교체", ref preset.ReplaceApparelTags);
            TooltipHandler.TipRegion(toggle, "켜면 생성 의류의 Apparel Tags를 선택 목록으로 교체합니다. 끄면 원본 태그를 유지합니다.");
            y += 26f;
            DrawStringList("Apparel Tags", preset.ApparelTags, BuildStringTagValues(true),
                ref apparelTagSearch, width, ref y);
        }

        private void DrawBodyPartSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("Covered Body Parts", width, ref y);
            Rect toggle = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(toggle, "Covered Body Parts 교체", ref preset.ReplaceBodyPartGroups);
            TooltipHandler.TipRegion(toggle, "켜면 생성 의류가 가리는 신체 부위 그룹을 선택 목록으로 교체합니다. 끄면 원본 설정을 유지합니다.");
            y += 26f;
            DrawDefList("BodyPartGroupDef", preset.BodyPartGroupDefNames,
                DefDatabase<BodyPartGroupDef>.AllDefsListForReading, ref bodyPartGroupSearch, width, ref y);
        }

        private void DrawApparelLayerSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("Apparel Layers", width, ref y);
            Rect toggle = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(toggle, "Apparel Layers 교체", ref preset.ReplaceApparelLayers);
            TooltipHandler.TipRegion(toggle,
                "켜면 선택한 기존 레이어와 커스텀 레이어로 생성 의류의 레이어 목록을 교체합니다. "
                + "유효한 항목이 하나도 없으면 원본 레이어를 유지합니다.");
            y += 26f;

            DrawCustomApparelLayerCreation(preset, width, ref y);

            List<string> missingNames = (preset.ApparelLayerDefNames ?? new List<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name)
                    && DefDatabase<ApparelLayerDef>.GetNamedSilentFail(name) == null)
                .Distinct(StringComparer.Ordinal).ToList();
            if (missingNames.Count > 0)
            {
                Rect warningRect = new Rect(0f, y, width, 36f);
                Widgets.Label(warningRect, "현재 등록된 ApparelLayerDef가 아닌 이름: "
                    + string.Join(", ", missingNames));
                TooltipHandler.TipRegion(warningRect,
                    "저장된 레이어 이름 중 현재 DefDatabase<ApparelLayerDef>에서 찾을 수 없는 항목입니다. "
                    + "필요한 원본 모드가 활성화되거나 커스텀 레이어가 다시 등록되면 사용할 수 있습니다.");
                y += 38f;
            }

            DrawDefList("기존 ApparelLayerDef 선택", preset.ApparelLayerDefNames,
                DefDatabase<ApparelLayerDef>.AllDefsListForReading, ref apparelLayerSearch, width, ref y);
            DrawManualApparelLayerDrawOrderSettings(preset, width, ref y);
        }

        private void DrawCustomApparelLayerCreation(
            EquipmentDefPreset preset,
            float width,
            ref float y)
        {
            Section("커스텀 레이어 생성 · 모드 공용", width, ref y);
            const float gap = 6f;
            const float labelWidth = 58f;
            const float rowHeight = 24f;
            float halfWidth = (width - gap) * 0.5f;

            Rect defLabel = new Rect(0f, y, labelWidth, rowHeight);
            Widgets.Label(defLabel, "DefName");
            Rect defField = new Rect(defLabel.xMax + gap, y,
                Mathf.Max(100f, halfWidth - labelWidth - gap), rowHeight);
            apparelLayerCustomDefName = Widgets.TextField(defField,
                apparelLayerCustomDefName ?? string.Empty);
            TooltipHandler.TipRegion(defField,
                "게임 전체에서 고유해야 하는 새 ApparelLayerDef의 DefName입니다. 영문자로 시작하는 영문자·숫자·밑줄만 허용합니다.");

            Rect labelNameLabel = new Rect(halfWidth + gap, y, labelWidth, rowHeight);
            Widgets.Label(labelNameLabel, "표시 이름");
            Rect labelNameField = new Rect(labelNameLabel.xMax + gap, y,
                width - labelNameLabel.xMax - gap, rowHeight);
            apparelLayerCustomLabel = Widgets.TextField(labelNameField,
                apparelLayerCustomLabel ?? string.Empty);
            TooltipHandler.TipRegion(labelNameField, "게임 내 목록과 툴팁에 표시할 커스텀 레이어 이름입니다.");
            y += rowHeight + 3f;

            const float priorityLabelWidth = 92f;
            const float priorityFieldWidth = 82f;
            const float buttonWidth = 132f;
            Widgets.Label(new Rect(0f, y, priorityLabelWidth, rowHeight), "기본 우선순위");
            Rect priorityField = new Rect(priorityLabelWidth + gap, y, priorityFieldWidth, rowHeight);
            apparelLayerCustomDrawOrder = Widgets.TextField(priorityField,
                apparelLayerCustomDrawOrder ?? "0");
            TooltipHandler.TipRegion(priorityField,
                "새 ApparelLayerDef의 기본 drawOrder입니다. 생성 후에도 각 프리셋에서 개별 우선순위를 재정의할 수 있습니다.");

            Rect addButton = new Rect(width - buttonWidth, y, buttonWidth, rowHeight);
            if (Widgets.ButtonText(addButton, "+ 커스텀 레이어 추가"))
                CreateCustomApparelLayer(preset);
            TooltipHandler.TipRegion(addButton,
                "새 ApparelLayerDef를 런타임 DefDatabase에 등록하고 현재 프리셋의 선택 목록과 우선순위 설정에 추가합니다.");
            y += rowHeight + 3f;

            Rect noteRect = new Rect(0f, y, width, 30f);
            Widgets.Label(noteRect,
                "커스텀 Def는 모드 설정에 공용 저장되어 모든 프리셋에서 사용할 수 있습니다. "
                + "현재 프리셋의 선택과 우선순위는 별도로 저장됩니다.");
            TooltipHandler.TipRegion(noteRect,
                "런타임 등록된 커스텀 레이어는 게임 재시작 후에도 설정에서 다시 등록됩니다. "
                + "실제 생성 의류에 적용하려면 Apparel Layers 교체를 켜야 합니다.");
            y += 32f;
        }

        private void CreateCustomApparelLayer(EquipmentDefPreset preset)
        {
            if (preset == null)
                return;

            string defName = (apparelLayerCustomDefName ?? string.Empty).Trim();
            string label = (apparelLayerCustomLabel ?? string.Empty).Trim();
            if (!CustomApparelLayerManager.IsValidDefName(defName))
            {
                Messages.Message(
                    "DefName은 영문자로 시작하고 영문자·숫자·밑줄만 사용할 수 있습니다.",
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (label.Length == 0)
            {
                Messages.Message("커스텀 레이어 표시 이름을 입력하세요.",
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (!int.TryParse(apparelLayerCustomDrawOrder,
                NumberStyles.Integer, CultureInfo.InvariantCulture, out int drawOrder))
            {
                Messages.Message("기본 우선순위는 정수로 입력하세요.",
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (settings.CustomApparelLayers.Any(entry => entry != null
                && string.Equals(entry.DefName, defName, StringComparison.Ordinal)))
            {
                Messages.Message("이미 모드 공용 커스텀 레이어에 등록된 DefName입니다: " + defName,
                    MessageTypeDefOf.RejectInput, false);
                return;
            }

            var definition = new EquipmentCustomApparelLayerDefinition
            {
                DefName = defName,
                Label = label,
                DrawOrder = drawOrder
            };
            if (!CustomApparelLayerManager.TryRegister(definition, mod.Content,
                out _, out string error))
            {
                Messages.Message("커스텀 레이어를 등록하지 못했습니다: " + error,
                    MessageTypeDefOf.RejectInput, false);
                return;
            }

            settings.CustomApparelLayers.Add(definition);
            preset.ApparelLayerDefNames ??= new List<string>();
            if (!preset.ApparelLayerDefNames.Contains(defName))
                preset.ApparelLayerDefNames.Add(defName);
            AddManualApparelLayerDrawOrderOverride(preset, defName);
            apparelLayerDrawOrderBuffers.Remove((preset.Id ?? string.Empty) + ":" + defName);
            mod.WriteSettings();

            Messages.Message(
                "커스텀 레이어를 등록하고 현재 프리셋에 추가했습니다: " + label
                + " [" + defName + "]"
                + (preset.ReplaceApparelLayers
                    ? string.Empty
                    : " · 실제 적용하려면 Apparel Layers 교체를 켜세요."),
                MessageTypeDefOf.PositiveEvent, false);

            int nextIndex = 1;
            while (settings.CustomApparelLayers.Any(entry => entry != null
                && string.Equals(entry.DefName, "Lilly_CustomLayer_" + nextIndex,
                    StringComparison.Ordinal)))
                nextIndex++;
            apparelLayerCustomDefName = "Lilly_CustomLayer_" + nextIndex;
            apparelLayerCustomLabel = "커스텀 레이어 " + nextIndex;
            apparelLayerCustomDrawOrder = drawOrder.ToString(CultureInfo.InvariantCulture);
        }

        private static void AddManualApparelLayerDrawOrderOverride(
            EquipmentDefPreset preset,
            string apparelLayerDefName)
        {
            if (preset == null || string.IsNullOrWhiteSpace(apparelLayerDefName))
                return;

            preset.ManualApparelLayerDrawOrderOverrides ??=
                new List<EquipmentApparelLayerDrawOrderOverride>();
            if (preset.ManualApparelLayerDrawOrderOverrides.Any(entry => entry != null
                && string.Equals(entry.ApparelLayerDefName, apparelLayerDefName, StringComparison.Ordinal)))
                return;

            ApparelLayerDef layer = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(apparelLayerDefName);
            if (layer != null)
            {
                preset.ManualApparelLayerDrawOrderOverrides.Add(
                    new EquipmentApparelLayerDrawOrderOverride(apparelLayerDefName, layer.drawOrder));
            }
        }

        private void DrawManualApparelLayerDrawOrderSettings(
            EquipmentDefPreset preset,
            float width,
            ref float y)
        {
            preset.ManualApparelLayerDrawOrderOverrides ??=
                new List<EquipmentApparelLayerDrawOrderOverride>();
            bool addedCustomPriority = false;
            foreach (EquipmentCustomApparelLayerDefinition definition in
                settings.CustomApparelLayers ?? new List<EquipmentCustomApparelLayerDefinition>())
            {
                if (definition == null
                    || !(preset.ApparelLayerDefNames ?? new List<string>())
                        .Contains(definition.DefName)
                    || preset.ManualApparelLayerDrawOrderOverrides.Any(entry => entry != null
                        && string.Equals(entry.ApparelLayerDefName, definition.DefName, StringComparison.Ordinal)))
                    continue;

                ApparelLayerDef customLayer =
                    DefDatabase<ApparelLayerDef>.GetNamedSilentFail(definition.DefName);
                if (customLayer == null || customLayer.modContentPack != mod.Content)
                    continue;

                preset.ManualApparelLayerDrawOrderOverrides.Add(
                    new EquipmentApparelLayerDrawOrderOverride(definition.DefName, customLayer.drawOrder));
                addedCustomPriority = true;
            }
            if (addedCustomPriority)
                mod.WriteSettings();

            List<EquipmentApparelLayerDrawOrderOverride> overrides =
                (preset.ManualApparelLayerDrawOrderOverrides
                    ?? new List<EquipmentApparelLayerDrawOrderOverride>())
                .Where(entry => entry != null
                    && !string.IsNullOrWhiteSpace(entry.ApparelLayerDefName)
                    && (preset.ApparelLayerDefNames ?? new List<string>())
                        .Contains(entry.ApparelLayerDefName))
                .ToList();
            if (overrides.Count == 0)
                return;

            Section("레이어별 보이기 우선순위", width, ref y);
            foreach (EquipmentApparelLayerDrawOrderOverride entry in overrides)
            {
                ApparelLayerDef layer = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(entry.ApparelLayerDefName);
                string label = layer == null
                    ? entry.ApparelLayerDefName
                    : layer.LabelCap.ToString() + " [" + layer.defName + "]";
                int originalDrawOrder = layer?.drawOrder ?? entry.DrawOrder;

                const float rowHeight = 24f;
                const float gap = 5f;
                const float orderFieldWidth = 68f;
                const float resetButtonWidth = 58f;
                const float originalLabelWidth = 84f;
                float labelWidth = Mathf.Max(80f,
                    width - orderFieldWidth - resetButtonWidth - originalLabelWidth - gap * 3f);

                Rect labelRect = new Rect(0f, y, labelWidth, rowHeight);
                Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, label));
                TooltipHandler.TipRegion(labelRect,
                    "이 프리셋에 선택된 레이어입니다. DefName과 전역 drawOrder는 변경하지 않습니다.");

                float x = labelRect.xMax + gap;
                Rect originalRect = new Rect(x, y, originalLabelWidth, rowHeight);
                Widgets.Label(originalRect, "기본값: " + originalDrawOrder);

                x = originalRect.xMax + gap;
                Rect orderRect = new Rect(x, y, orderFieldWidth, rowHeight);
                string bufferKey = (preset.Id ?? string.Empty) + ":" + entry.ApparelLayerDefName;
                if (!apparelLayerDrawOrderBuffers.TryGetValue(bufferKey, out string buffer))
                    buffer = entry.DrawOrder.ToString(CultureInfo.InvariantCulture);
                string changed = Widgets.TextField(orderRect, buffer);
                apparelLayerDrawOrderBuffers[bufferKey] = changed;
                if (int.TryParse(changed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                    entry.DrawOrder = parsed;
                TooltipHandler.TipRegion(orderRect,
                    "이 프리셋으로 생성한 의류의 착용 정렬에 사용할 우선순위입니다. "
                    + "원본 ApparelLayerDef.drawOrder와 다른 모드의 의류에는 영향을 주지 않습니다.");

                x = orderRect.xMax + gap;
                Rect resetRect = new Rect(x, y, resetButtonWidth, rowHeight);
                if (Widgets.ButtonText(resetRect, "원본값"))
                {
                    entry.DrawOrder = originalDrawOrder;
                    apparelLayerDrawOrderBuffers.Remove(bufferKey);
                }
                TooltipHandler.TipRegion(resetRect, "현재 등록된 레이어의 원본 drawOrder 값으로 되돌립니다.");
                y += rowHeight + 2f;
            }

            if (!preset.ReplaceApparelLayers)
            {
                Rect noteRect = new Rect(0f, y, width, 32f);
                Widgets.Label(noteRect, "참고: 'Apparel Layers 교체'를 켠 경우에만 수동 레이어와 우선순위가 생성 의류에 적용됩니다.");
                y += 34f;
            }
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
                    "아래 목록에서 선택한 재료를 필요 수량 1로 추가합니다. 이미 추가된 재료는 중복되지 않습니다.");
                y += 28f;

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
                "원본 recipeMaker가 있으면 해당 제작 작업량에 적용합니다. 원본 레시피가 없더라도 제작대 추가/교체를 선택하면 이 작업량으로 기본 레시피를 생성합니다.");

            Section("Stuff 설정", width, ref y);
            DrawNonNegativeIntOverride("costStuffCount 직접 설정", ref preset.OverrideCostStuffCount,
                ref preset.CostStuffCount, width, ref y,
                "Stuff 재료를 사용하는 장비의 기본 필요 수량입니다. 0으로 설정하면 Stuff 재료 요구 자체를 제거합니다. 난이도별 비용이 있으면 그 값에도 적용합니다.");

            Rect stuffToggle = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(stuffToggle, "stuffCategories 직접 설정", ref preset.OverrideStuffCategories);
            TooltipHandler.TipRegion(stuffToggle, "켜면 원본 StuffCategoryDef 목록 대신 아래에서 선택한 분류만 사용합니다. 목록을 비우면 Stuff 재료를 사용할 수 없습니다.");
            y += 26f;
            if (preset.OverrideStuffCategories)
                DrawDefList("StuffCategoryDef", preset.StuffCategoryDefNames,
                    DefDatabase<StuffCategoryDef>.AllDefsListForReading, ref stuffCategorySearch, width, ref y);
        }

        private void DrawRecipeWorktableSettings(EquipmentDefPreset preset, float width, ref float y)
        {
            Section("레시피 제작대", width, ref y);
            DrawRecipeUserMode(preset, width, ref y);
            if (preset.RecipeUserMode == EquipmentRecipeUserMode.Add
                || preset.RecipeUserMode == EquipmentRecipeUserMode.Replace)
                DrawDefList("사용할 제작대", preset.RecipeUserDefNames,
                    DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def != null && def.IsWorkTable),
                    ref recipeWorkTableSearch, width, ref y);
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

            Rect heading = new Rect(0f, y, width, 22f);
            Widgets.Label(heading, "재료 후보 선택");
            TooltipHandler.TipRegion(heading, "좌측에서 게임 ThingCategory 분류를 선택하고 우측에서 재료를 선택합니다.");
            y += 23f;
            DrawOptionListActionBar("Def|추가할 제작 재료 후보", selectedSet, selected, width, ref y);
            Rect searchRect = new Rect(0f, y, width, 23f);
            craftingMaterialSearch = Widgets.TextField(searchRect, craftingMaterialSearch ?? string.Empty);
            TooltipHandler.TipRegion(searchRect, "재료명, DefName, 출처 모드 또는 PackageId를 검색합니다. 분류명을 검색하면 그 하위 재료도 표시합니다.");
            y += 27f;
            search = (craftingMaterialSearch ?? string.Empty).Trim();

            var rows = new List<CraftingMaterialCategoryRow>();
            foreach (CraftingMaterialCategoryNode root in roots)
                CollectCraftingMaterialCategoryRows(root, search, selectedSet, false, 0, rows);
            var categorized = new HashSet<string>(StringComparer.Ordinal);
            foreach (CraftingMaterialCategoryNode root in roots) CollectCraftingMaterialNames(root, categorized);
            List<ThingDef> loose = available.Where(item => !categorized.Contains(item.defName)
                && MatchesCraftingMaterial(item, search)).ToList();
            if (loose.Count > 0)
                rows.Add(new CraftingMaterialCategoryRow
                {
                    Key = "__UNCATEGORIZED__", Label = "분류 없음", Depth = 0,
                    Count = loose.Count, SelectedCount = loose.Count(item => selectedSet.Contains(item.defName)),
                    Uncategorized = true
                });
            List<string> missing = selectedSet.Where(name => !availableNames.Contains(name))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
            if (missing.Count > 0)
                rows.Add(new CraftingMaterialCategoryRow
                {
                    Key = "__MISSING__", Label = "저장된 항목 (현재 Def 없음)",
                    Depth = 0, Count = missing.Count, SelectedCount = missing.Count, Missing = true
                });

            if (!rows.Any(row => row.Key == selectedCraftingMaterialCategoryDefName))
                selectedCraftingMaterialCategoryDefName = rows.FirstOrDefault()?.Key ?? string.Empty;
            CraftingMaterialCategoryRow activeRow = rows.FirstOrDefault(row => row.Key == selectedCraftingMaterialCategoryDefName);
            CraftingMaterialCategoryNode activeNode = activeRow == null || activeRow.Missing || activeRow.Uncategorized
                ? null : FindCraftingMaterialCategoryNode(roots, selectedCraftingMaterialCategoryDefName);
            List<ThingDef> visibleMaterials = new List<ThingDef>();
            if (activeNode != null)
            {
                CollectCraftingMaterialMatches(activeNode, search, activeRow?.Inherited ?? false, visibleMaterials);
                visibleMaterials = visibleMaterials.GroupBy(item => item.defName, StringComparer.Ordinal)
                    .Select(group => group.First()).OrderBy(item => item.label ?? item.defName, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(item => item.defName, StringComparer.Ordinal).ToList();
            }
            else if (activeRow?.Uncategorized == true) visibleMaterials = loose;

            float paneHeight = RemainingEditorPickerHeight(y);
            const float paneGap = 6f;
            float leftWidth = width / 3f;
            Rect leftPane = new Rect(0f, y, leftWidth, paneHeight);
            Rect rightPane = new Rect(leftPane.xMax + paneGap, y, width - leftWidth - paneGap, paneHeight);
            Widgets.DrawMenuSection(leftPane);
            Widgets.DrawMenuSection(rightPane);
            Widgets.Label(new Rect(leftPane.x + 6f, leftPane.y + 4f, leftPane.width - 12f, 20f), "재료 분류");
            Widgets.Label(new Rect(rightPane.x + 6f, rightPane.y + 4f, rightPane.width - 12f, 20f),
                (activeRow?.Label ?? "재료 목록") + " (" + (activeRow?.Count ?? 0) + ")");

            Rect leftList = new Rect(leftPane.x + 4f, leftPane.y + 27f, leftPane.width - 8f, leftPane.height - 31f);
            Rect leftView = new Rect(0f, 0f, leftList.width - 16f, Mathf.Max(leftList.height, rows.Count * 25f));
            Widgets.BeginScrollView(leftList, ref craftingMaterialCategoryScroll, leftView);
            float leftY = 0f;
            foreach (CraftingMaterialCategoryRow row in rows)
            {
                Rect itemRect = new Rect(0f, leftY, leftView.width, 24f);
                if (row.Key == selectedCraftingMaterialCategoryDefName) Widgets.DrawHighlightSelected(itemRect);
                else if (Mouse.IsOver(itemRect)) Widgets.DrawHighlight(itemRect);
                if (Widgets.ButtonInvisible(itemRect)) selectedCraftingMaterialCategoryDefName = row.Key;
                float indent = Mathf.Min(row.Depth * 12f, leftView.width * 0.35f);
                string rowText = row.Label + " (" + row.Count + ")";
                if (row.SelectedCount > 0 && !row.Missing) rowText += " · 선택 " + row.SelectedCount;
                Widgets.Label(new Rect(5f + indent, itemRect.y + 2f, itemRect.width - 9f - indent, 20f),
                    Text.ClampTextWithEllipsis(itemRect, rowText));
                leftY += 25f;
            }
            Widgets.EndScrollView();

            Rect actions = new Rect(rightPane.x + 6f, rightPane.y + 27f, rightPane.width - 12f, 22f);
            float actionWidth = Mathf.Min(76f, actions.width * 0.30f);
            Rect countRect = new Rect(actions.x, actions.y, actions.width - actionWidth * 2f - 6f, 22f);
            int selectedCount = activeRow?.Missing == true ? missing.Count
                : activeRow?.Uncategorized == true ? loose.Count(item => selectedSet.Contains(item.defName))
                : visibleMaterials.Count(item => selectedSet.Contains(item.defName));
            Widgets.Label(countRect, "선택 " + selectedCount + " / " + (activeRow?.Count ?? 0));
            Rect allRect = new Rect(countRect.xMax + 3f, actions.y, actionWidth, 22f);
            if (Widgets.ButtonText(allRect, "모두 선택"))
            {
                if (activeRow?.Missing == true) foreach (string name in missing) selectedSet.Add(name);
                else foreach (ThingDef item in visibleMaterials) selectedSet.Add(item.defName);
            }
            Rect clearRect = new Rect(allRect.xMax + 3f, actions.y, actionWidth, 22f);
            if (Widgets.ButtonText(clearRect, "해제"))
            {
                if (activeRow?.Missing == true) foreach (string name in missing) selectedSet.Remove(name);
                else foreach (ThingDef item in visibleMaterials) selectedSet.Remove(item.defName);
            }

            Rect rightList = new Rect(rightPane.x + 4f, rightPane.y + 52f, rightPane.width - 8f, rightPane.height - 56f);
            int itemCount = activeRow?.Missing == true ? missing.Count : visibleMaterials.Count;
            Rect rightView = new Rect(0f, 0f, rightList.width - 16f, Mathf.Max(rightList.height, itemCount * 24f));
            Widgets.BeginScrollView(rightList, ref craftingMaterialListScroll, rightView);
            float rightY = 0f;
            if (activeRow?.Missing == true)
            {
                foreach (string name in missing)
                {
                    bool active = selectedSet.Contains(name);
                    Rect itemRect = new Rect(0f, rightY, rightView.width, 23f);
                    DrawCheckboxWithLabel(itemRect, name, ref active);
                    if (active) selectedSet.Add(name); else selectedSet.Remove(name);
                    rightY += 24f;
                }
            }
            else foreach (ThingDef material in visibleMaterials)
            {
                bool active = selectedSet.Contains(material.defName);
                Rect itemRect = new Rect(0f, rightY, rightView.width, 23f);
                DrawCheckboxWithLabel(itemRect, material.LabelCap.ToString(), ref active);
                TooltipHandler.TipRegion(itemRect, "재료: " + material.LabelCap
                    + "\\nDefName: " + material.defName
                    + "\\n출처 모드: " + (material.modContentPack?.Name ?? "Core")
                    + (string.IsNullOrWhiteSpace(material.modContentPack?.PackageId) ? string.Empty : "\\nPackageId: " + material.modContentPack.PackageId));
                if (active) selectedSet.Add(material.defName); else selectedSet.Remove(material.defName);
                rightY += 24f;
            }
            Widgets.EndScrollView();
            y += paneHeight + 7f;
            selected.Clear();
            selected.AddRange(selectedSet.OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
        }

        private sealed class CraftingMaterialCategoryRow
        {
            public string Key;
            public string Label;
            public int Depth;
            public int Count;
            public int SelectedCount;
            public bool Missing;
            public bool Uncategorized;
            public bool Inherited;
        }

        private static void CollectCraftingMaterialCategoryRows(
            CraftingMaterialCategoryNode node, string search, HashSet<string> selected,
            bool inherited, int depth, List<CraftingMaterialCategoryRow> rows)
        {
            if (node == null) return;
            bool includeAll = inherited || MatchesCraftingMaterialCategory(node.Category, search);
            int count = CountCraftingMaterialMatches(node, search, inherited);
            if (count == 0) return;
            int selectedCount = CountSelectedCraftingMaterialMatches(node, search, selected, inherited);
            rows.Add(new CraftingMaterialCategoryRow
            {
                Key = node.Category.defName, Label = node.Category.LabelCap.ToString(),
                Depth = depth, Count = count, SelectedCount = selectedCount, Inherited = inherited
            });
            foreach (CraftingMaterialCategoryNode child in node.Children)
                CollectCraftingMaterialCategoryRows(child, search, selected, includeAll, depth + 1, rows);
        }

        private static void CollectCraftingMaterialMatches(
            CraftingMaterialCategoryNode node, string search, bool inherited, List<ThingDef> results)
        {
            if (node == null) return;
            bool includeAll = inherited || MatchesCraftingMaterialCategory(node.Category, search);
            foreach (ThingDef material in node.Materials)
                if (includeAll || MatchesCraftingMaterial(material, search)) results.Add(material);
            foreach (CraftingMaterialCategoryNode child in node.Children)
                CollectCraftingMaterialMatches(child, search, includeAll, results);
        }

        private static void CollectCraftingMaterialNames(CraftingMaterialCategoryNode node, HashSet<string> names)
        {
            if (node == null) return;
            foreach (ThingDef item in node.Materials) names.Add(item.defName);
            foreach (CraftingMaterialCategoryNode child in node.Children) CollectCraftingMaterialNames(child, names);
        }

        private static CraftingMaterialCategoryNode FindCraftingMaterialCategoryNode(
            IEnumerable<CraftingMaterialCategoryNode> nodes, string key)
        {
            foreach (CraftingMaterialCategoryNode node in nodes ?? Enumerable.Empty<CraftingMaterialCategoryNode>())
            {
                if (node?.Category?.defName == key) return node;
                CraftingMaterialCategoryNode found = FindCraftingMaterialCategoryNode(node?.Children, key);
                if (found != null) return found;
            }
            return null;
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

            Rect clearOriginalStatsRect = new Rect(0f, y, width, 24f);
            DrawCheckboxWithLabel(clearOriginalStatsRect,
                "원본의 모든 스탯 제거 후 지정한 항목만 적용", ref preset.ClearOriginalStats);
            TooltipHandler.TipRegion(clearOriginalStatsRect,
                "켜면 원본의 Base / Factor / Offset을 전체 제거한 뒤 각 항목에서 '값 지정'한 스탯만 적용합니다. "
                + "끄면 각 항목의 '원본 유지 / 값 지정 / 원본 제거' 모드를 개별로 따릅니다. "
                + "참조 중인 StatDef가 누락된 경우 안전을 위해 Base / Offset 전체 초기화는 보류됩니다.");
            y += 27f;

            const float gap = 3f;
            float unit = Mathf.Max(1f, (width - gap * 3f) / 9f);
            float nameWidth = unit * 1.5f;
            float valueWidth = (width - gap * 3f - nameWidth) / 3f;
            Rect baseHeader = new Rect(0f, y, valueWidth, 25f);
            Rect factorHeader = new Rect(valueWidth + gap, y, valueWidth, 25f);
            Rect offsetHeader = new Rect((valueWidth + gap) * 2f, y, valueWidth, 25f);
            Rect nameHeader = new Rect((valueWidth + gap) * 3f, y, nameWidth, 25f);
            Widgets.Label(baseHeader, "Base");
            Widgets.Label(factorHeader, "Factor");
            Widgets.Label(offsetHeader, "Offset");
            Widgets.Label(nameHeader, "Stat 항목명");
            TooltipHandler.TipRegion(baseHeader, "각 StatDef의 원본 유지 / 입력값 지정 / 원본 제거 모드를 가로 라디오 버튼으로 선택합니다.");
            TooltipHandler.TipRegion(factorHeader, "각 StatDef의 Factor 원본 유지 / 입력값 지정 / 원본 제거 모드를 선택합니다.");
            TooltipHandler.TipRegion(offsetHeader, "각 StatDef의 Offset 원본 유지 / 입력값 지정 / 원본 제거 모드를 선택합니다.");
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
            copiedClearOriginalStats = preset.ClearOriginalStats;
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
            preset.ClearOriginalStats = copiedClearOriginalStats;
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
            saved.ClearOriginalStats = preset.ClearOriginalStats;
            mod.WriteSettings();
            Messages.Message("공통 스탯 템플릿을 저장했습니다: " + name, MessageTypeDefOf.PositiveEvent, false);
        }

        private void OpenCommonStatPresetMenu(EquipmentDefPreset preset)
        {
            var options = new List<FloatMenuOption>();
            foreach (EquipmentCommonStatPreset savedPreset in settings.CommonStatPresets
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
            {
                EquipmentCommonStatPreset saved = savedPreset;
                options.Add(new FloatMenuOption(
                    saved.Name + " (Base " + CountEnabledEntries(saved.StatBases)
                    + " / Factor " + CountEnabledEntries(saved.StatFactors)
                    + " / Offset " + CountEnabledEntries(saved.StatOffsets)
                    + (saved.ClearOriginalStats ? " / 원본 스탯 제거" : "") + ")",
                    () =>
                    {
                        preset.StatBases = CloneStats(saved.StatBases);
                        preset.StatFactors = CloneStats(saved.StatFactors);
                        preset.StatOffsets = CloneStats(saved.StatOffsets);
                        preset.ClearOriginalStats = saved.ClearOriginalStats;
                        commonStatPresetName = saved.Name;
                        statNumericBuffers.Clear();
                        mod.WriteSettings();
                    }));
            }

            // Keep named Stats-tab templates created by the previous toolbar available.
            foreach (EquipmentPresetTabPreset savedTemplate in settings.PresetTabPresets
                .Where(item => item != null && item.Snapshot != null
                    && string.Equals(item.TabType, PresetEditorTab.Stats.ToString(), StringComparison.Ordinal))
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
            {
                EquipmentPresetTabPreset legacy = savedTemplate;
                options.Add(new FloatMenuOption("이전 탭 템플릿 · " + legacy.Name, () =>
                {
                    preset.StatBases = CloneStats(legacy.Snapshot.StatBases);
                    preset.StatFactors = CloneStats(legacy.Snapshot.StatFactors);
                    preset.StatOffsets = CloneStats(legacy.Snapshot.StatOffsets);
                    preset.ClearOriginalStats = legacy.Snapshot.ClearOriginalStats;
                    commonStatPresetName = legacy.Name;
                    statNumericBuffers.Clear();
                    mod.WriteSettings();
                }));
            }

            if (options.Count == 0)
            {
                Messages.Message("저장된 공통 스탯 템플릿이 없습니다.", MessageTypeDefOf.RejectInput, false);
                return;
            }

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
                if (FindStatEntry(preset.StatBases, name)?.Mode == EquipmentStatMode.SetValue) group.BaseEnabled++;
                if (FindStatEntry(preset.StatFactors, name)?.Mode == EquipmentStatMode.SetValue) group.FactorEnabled++;
                if (FindStatEntry(preset.StatOffsets, name)?.Mode == EquipmentStatMode.SetValue) group.OffsetEnabled++;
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
            return (entries ?? new List<EquipmentStatOverride>())
                .Count(entry => entry != null && entry.Mode == EquipmentStatMode.SetValue);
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
            const float rowHeight = 30f;
            Rect wholeRow = new Rect(0f, rowY, width, rowHeight);
            float x = 0f;
            DrawPresetStatCell(wholeRow, new Rect(x, rowY, valueWidth, rowHeight), preset.StatBases, name, "Base", 0f, "Base");
            x += valueWidth + gap;
            DrawPresetStatCell(wholeRow, new Rect(x, rowY, valueWidth, rowHeight), preset.StatFactors, name, "Factor", 1f, "Factor");
            x += valueWidth + gap;
            DrawPresetStatCell(wholeRow, new Rect(x, rowY, valueWidth, rowHeight), preset.StatOffsets, name, "Offset", 0f, "Offset");

            StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(name);
            string label = stat?.LabelCap.ToString() ?? name;
            const float removeButtonWidth = 28f;
            Rect labelRect = new Rect(x + valueWidth + gap, rowY,
                Mathf.Max(24f, nameWidth - removeButtonWidth - 3f), rowHeight);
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

            Rect removeRect = new Rect(labelRect.xMax + 2f, rowY + 14f, removeButtonWidth, 22f);
            if (Widgets.ButtonText(removeRect, "X"))
            {
                RemoveStatEntry(preset.StatBases, name);
                RemoveStatEntry(preset.StatFactors, name);
                RemoveStatEntry(preset.StatOffsets, name);
                statNumericBuffers.Remove("Base:" + name);
                statNumericBuffers.Remove("Factor:" + name);
                statNumericBuffers.Remove("Offset:" + name);
                mod.WriteSettings();
                Messages.Message(label + " [" + name + "] 스탯 설정을 초기화했습니다.",
                    MessageTypeDefOf.PositiveEvent, false);
            }
            TooltipHandler.TipRegion(removeRect,
                "이 StatDef의 Base / Factor / Offset 모드와 입력값을 모두 초기화합니다. StatDef 자체를 게임에서 삭제하지는 않습니다.");
            y += rowHeight + 2f;
        }

        private bool TryGetComparisonStatValue(string key, string statDefName, out float value)
        {
            value = 0f;
            if (comparisonDef == null)
                return false;

            StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(statDefName);
            if (stat == null)
                return false;

            List<StatModifier> sourceValues = null;
            switch (key)
            {
                case "Base":
                    sourceValues = comparisonDef.statBases;
                    break;
                case "Factor":
                    sourceValues = comparisonDef.GetModExtension<EquipmentStatFactorsExtension>()?.statFactors;
                    break;
                case "Offset":
                    sourceValues = comparisonDef.equippedStatOffsets;
                    break;
            }

            StatModifier original = sourceValues?.FirstOrDefault(item =>
                item != null && item.stat == stat);
            if (original == null)
                return false;

            value = original.value;
            return true;
        }

        private void DrawPresetStatCell(
            Rect wholeRow, Rect cell, List<EquipmentStatOverride> entries,
            string name, string key, float defaultValue, string title)
        {
            EquipmentStatOverride entry = FindStatEntry(entries, name);
            EquipmentStatMode mode = entry?.Mode ?? EquipmentStatMode.KeepOriginal;
            EquipmentStatMode[] modes =
            {
                EquipmentStatMode.KeepOriginal,
                EquipmentStatMode.SetValue,
                EquipmentStatMode.RemoveOriginal
            };
            string[] labels = { "유지", "지정", "제거" };
            string[] descriptions =
            {
                "원본 장비의 이 StatDef 값을 그대로 유지합니다.",
                "입력한 값으로 원본 값을 교체하거나, 원본 값이 없으면 새로 추가합니다.",
                "원본 장비에서 이 StatDef 값만 제거합니다."
            };

            const float modeAreaRatio = 0.68f;
            float modeAreaWidth = cell.width * modeAreaRatio;
            float optionWidth = modeAreaWidth / 3f;
            for (int i = 0; i < modes.Length; i++)
            {
                EquipmentStatMode optionMode = modes[i];
                Rect optionRect = new Rect(cell.x + optionWidth * i, cell.y + 1f, optionWidth, cell.height - 2f);
                if (DrawCompactStatModeRadio(optionRect, labels[i], mode == optionMode))
                {
                    mode = optionMode;
                    if (entry == null && mode != EquipmentStatMode.KeepOriginal)
                    {
                        entry = new EquipmentStatOverride(name, defaultValue);
                        entries.Add(entry);
                    }
                    if (entry != null)
                    {
                        entry.Mode = mode;
                        entry.Enabled = mode == EquipmentStatMode.SetValue;
                    }
                }
                TooltipHandler.TipRegion(optionRect, descriptions[i] + "\nStatDefName: " + name);
            }

            if (mode == EquipmentStatMode.SetValue && entry == null)
            {
                entry = new EquipmentStatOverride(name, defaultValue)
                {
                    Mode = EquipmentStatMode.SetValue,
                    Enabled = true
                };
                entries.Add(entry);
            }

            string bufferKey = key + ":" + name;
            if (!statNumericBuffers.TryGetValue(bufferKey, out string buffer))
                buffer = (entry?.Value ?? defaultValue).ToString("0.###", CultureInfo.InvariantCulture);

            float valueX = cell.x + modeAreaWidth + 3f;
            float valueAreaWidth = Mathf.Max(0f, cell.xMax - valueX - 2f);
            const float comparisonGap = 3f;
            float inputWidth = Mathf.Max(24f, (valueAreaWidth - comparisonGap) * 0.5f);
            float comparisonWidth = Mathf.Max(0f, valueAreaWidth - inputWidth - comparisonGap);
            Rect valueRect = new Rect(valueX, cell.y + 3f, inputWidth, cell.height - 6f);
            Rect comparisonRect = new Rect(valueRect.xMax + comparisonGap, cell.y + 3f,
                comparisonWidth, cell.height - 6f);

            // Keep the numeric field editable in every mode, but visually dim it
            // whenever the entered value is not currently applied to the clone.
            Color previousGuiColor = GUI.color;
            if (mode != EquipmentStatMode.SetValue)
            {
                const float inactiveTint = 0.48f;
                GUI.color = new Color(
                    previousGuiColor.r * inactiveTint,
                    previousGuiColor.g * inactiveTint,
                    previousGuiColor.b * inactiveTint,
                    previousGuiColor.a);
            }

            GUI.SetNextControlName("LillyEquipmentDefPresetCreator_" + key + "_" + name);
            string changed = Widgets.TextField(valueRect, buffer);
            GUI.color = previousGuiColor;
            statNumericBuffers[bufferKey] = changed;

            if (float.TryParse(changed, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                && !float.IsNaN(parsed) && !float.IsInfinity(parsed))
            {
                if (entry == null && !string.Equals(changed, buffer, StringComparison.Ordinal))
                {
                    entry = new EquipmentStatOverride(name, defaultValue)
                    {
                        Mode = mode,
                        Enabled = mode == EquipmentStatMode.SetValue
                    };
                    entries.Add(entry);
                }

                if (entry != null)
                    entry.Value = parsed;
            }

            TooltipHandler.TipRegion(valueRect,
                mode == EquipmentStatMode.SetValue
                    ? "현재 숫자 값이 복제 결과에 적용됩니다."
                    : "숫자는 언제든 입력할 수 있지만 현재 모드에서는 복제 결과에 적용되지 않습니다. "
                      + "값 지정 모드로 바꾸면 저장된 숫자가 적용됩니다.");

            if (comparisonWidth >= 24f && TryGetComparisonStatValue(key, name, out float comparisonValue))
            {
                Widgets.DrawBoxSolidWithOutline(
                    comparisonRect,
                    new Color(0.11f, 0.13f, 0.16f, 1f),
                    new Color(0.34f, 0.39f, 0.45f, 1f));
                GameFont comparisonOldFont = Text.Font;
                TextAnchor comparisonOldAnchor = Text.Anchor;
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                Rect comparisonLabelRect = comparisonRect.ContractedBy(2f);
                string comparisonText = comparisonValue.ToString("0.###", CultureInfo.InvariantCulture);
                Widgets.Label(comparisonLabelRect,
                    Text.ClampTextWithEllipsis(comparisonLabelRect, comparisonText));
                Text.Anchor = comparisonOldAnchor;
                Text.Font = comparisonOldFont;
                TooltipHandler.TipRegion(comparisonRect,
                    "비교 Def의 원본 " + title + " 값: " + comparisonText
                    + "\n" + comparisonDef.LabelCap + " [" + comparisonDef.defName + "]");
            }

            TooltipHandler.TipRegion(wholeRow,
                title + "\nStatDefName: " + name
                + "\n가로 라디오 버튼으로 원본 유지 / 입력값 지정 / 원본 제거를 선택합니다.");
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

        private static bool DrawCompactStatModeRadio(Rect rect, string label, bool chosen)
        {
            const float radioSize = 24f;
            const float radioGap = 1f;
            Rect radioRect = new Rect(rect.x + 1f, rect.y + (rect.height - radioSize) * 0.5f,
                radioSize, radioSize);
            bool clicked = Widgets.RadioButton(new Vector2(radioRect.x, radioRect.y), chosen);

            float availableLabelWidth = Mathf.Max(0f, rect.width - radioSize - 2f - radioGap);
            float labelWidth = availableLabelWidth * (2f / 3f);
            Rect labelRect = new Rect(rect.x + radioSize + 2f + radioGap, rect.y,
                labelWidth, rect.height);
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            bool oldWrap = Text.WordWrap;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, label));
            if (Widgets.ButtonInvisible(labelRect))
                clicked = true;
            Text.WordWrap = oldWrap;
            Text.Anchor = oldAnchor;
            Text.Font = oldFont;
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
            string label, List<string> selected, IEnumerable<ModGroupedValue> availableValues,
            ref string search, float width, ref float y)
        {
            var selectedSet = new HashSet<string>(selected ?? new List<string>(), StringComparer.Ordinal);
            List<ModGroupedValue> values = (availableValues ?? Enumerable.Empty<ModGroupedValue>())
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.Value))
                .GroupBy(item => item.ModKey + "\\0" + item.Value, StringComparer.Ordinal)
                .Select(group => group.First()).ToList();
            var availableNames = new HashSet<string>(values.Select(item => item.Value), StringComparer.Ordinal);
            foreach (string savedValue in selectedSet)
                if (!availableNames.Contains(savedValue))
                    values.Add(new ModGroupedValue { ModKey = SavedOnlyGroupKey, ModLabel = "저장된 항목 (출처 확인 불가)", Value = savedValue });
            DrawGroupedValuePicker(label, selected, values, ref search, width, ref y, "Tag|" + label, false);
        }

        private void DrawDefList(
            string label, List<string> selected, IEnumerable<Def> all, ref string search,
            float width, ref float y)
        {
            var selectedSet = new HashSet<string>(selected ?? new List<string>(), StringComparer.Ordinal);
            List<ModGroupedValue> values = BuildDefValues(all)
                .GroupBy(item => item.ModKey + "\\0" + item.Value, StringComparer.Ordinal)
                .Select(group => group.First()).ToList();
            var availableNames = new HashSet<string>(values.Select(item => item.Value), StringComparer.Ordinal);
            foreach (string savedValue in selectedSet)
                if (!availableNames.Contains(savedValue))
                    values.Add(new ModGroupedValue
                    {
                        ModKey = SavedOnlyGroupKey, ModLabel = "저장된 항목 (현재 Def 없음)",
                        Value = savedValue, DisplayLabel = savedValue
                    });
            DrawGroupedValuePicker(label, selected, values, ref search, width, ref y, "Def|" + label, true);
        }

        private float RemainingEditorPickerHeight(float y)
        {
            return Mathf.Max(180f, editorViewportHeight - y - 12f);
        }

        private void DrawGroupedValuePicker(
            string label, List<string> selected, List<ModGroupedValue> values,
            ref string search, float width, ref float y, string listType, bool showDefNames)
        {
            var selectedSet = new HashSet<string>(selected ?? new List<string>(), StringComparer.Ordinal);
            Rect heading = new Rect(0f, y, width - 156f, 22f);
            Widgets.Label(heading, label + " (" + selectedSet.Count + " / "
                + values.Select(item => item.Value).Distinct(StringComparer.Ordinal).Count() + ")");
            TooltipHandler.TipRegion(heading, label == "Apparel Tags"
                ? "출처 모드를 왼쪽에서 선택하고 오른쪽에서 태그를 고릅니다. 같은 태그 이름은 선택 상태를 공유합니다."
                : "출처 모드를 왼쪽에서 선택하고 오른쪽에서 항목을 고릅니다.");
            string currentSearch = (search ?? string.Empty).Trim();
            Rect selectAll = new Rect(width - 152f, y, 74f, 22f);
            Rect clearAll = new Rect(width - 74f, y, 74f, 22f);
            if (Widgets.ButtonText(selectAll, "전체 선택"))
                foreach (ModGroupedValue item in values)
                    if (MatchesModGroupedValue(item, currentSearch)) selectedSet.Add(item.Value);
            if (Widgets.ButtonText(clearAll, "선택 해제"))
                foreach (ModGroupedValue item in values)
                    if (MatchesModGroupedValue(item, currentSearch)) selectedSet.Remove(item.Value);
            y += 23f;

            DrawOptionListActionBar(listType, selectedSet, selected, width, ref y);
            Rect searchRect = new Rect(0f, y, width, 23f);
            search = Widgets.TextField(searchRect, search ?? string.Empty);
            TooltipHandler.TipRegion(searchRect, "항목 이름, DefName, 출처 모드 이름 또는 PackageId를 검색합니다. 검색해도 기존 선택은 유지됩니다.");
            y += 27f;

            string query = (search ?? string.Empty).Trim();
            var groups = values.Where(item => MatchesModGroupedValue(item, query))
                .GroupBy(item => item.ModKey, StringComparer.Ordinal)
                .Select(group => new
                {
                    Key = group.Key,
                    Label = group.First().ModLabel,
                    PackageId = group.First().PackageId,
                    Items = group.GroupBy(item => item.Value, StringComparer.Ordinal)
                        .Select(items => items.First())
                        .OrderBy(item => item.DisplayLabel ?? item.Value, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(item => item.Value, StringComparer.Ordinal).ToList()
                })
                .OrderBy(group => group.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal).ToList();

            string activeKey = selectedModGroupByList.TryGetValue(listType, out string oldKey) ? oldKey : string.Empty;
            if (!groups.Any(group => group.Key == activeKey)) activeKey = groups.FirstOrDefault()?.Key ?? string.Empty;
            selectedModGroupByList[listType] = activeKey;
            var activeGroup = groups.FirstOrDefault(group => group.Key == activeKey);

            float paneHeight = RemainingEditorPickerHeight(y);
            const float gap = 6f;
            float leftWidth = width / 3f;
            Rect leftPane = new Rect(0f, y, leftWidth, paneHeight);
            Rect rightPane = new Rect(leftPane.xMax + gap, y, width - leftWidth - gap, paneHeight);
            Widgets.DrawMenuSection(leftPane);
            Widgets.DrawMenuSection(rightPane);
            Widgets.Label(new Rect(leftPane.x + 6f, leftPane.y + 4f, leftPane.width - 12f, 20f), "출처 모드");
            Widgets.Label(new Rect(rightPane.x + 6f, rightPane.y + 4f, rightPane.width - 12f, 20f),
                activeGroup == null ? "항목 목록" : activeGroup.Label + " (" + activeGroup.Items.Count + ")");

            Rect leftList = new Rect(leftPane.x + 4f, leftPane.y + 27f, leftPane.width - 8f, leftPane.height - 31f);
            Rect leftView = new Rect(0f, 0f, leftList.width - 16f, Mathf.Max(leftList.height, groups.Count * 25f));
            Vector2 leftScroll = groupedListLeftScroll.TryGetValue(listType, out Vector2 prevLeft) ? prevLeft : Vector2.zero;
            Widgets.BeginScrollView(leftList, ref leftScroll, leftView);
            float leftY = 0f;
            foreach (var group in groups)
            {
                Rect row = new Rect(0f, leftY, leftView.width, 24f);
                if (group.Key == activeKey) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                if (Widgets.ButtonInvisible(row)) selectedModGroupByList[listType] = group.Key;
                int count = group.Items.Count(item => selectedSet.Contains(item.Value));
                string rowLabel = group.Label + " (" + group.Items.Count + ")"
                    + (count > 0 ? " · 선택 " + count : string.Empty);
                Widgets.Label(new Rect(row.x + 5f, row.y + 2f, row.width - 10f, 20f),
                    Text.ClampTextWithEllipsis(row, rowLabel));
                TooltipHandler.TipRegion(row, "출처 모드: " + group.Label
                    + (string.IsNullOrWhiteSpace(group.PackageId) ? string.Empty : "\\nPackageId: " + group.PackageId));
                leftY += 25f;
            }
            Widgets.EndScrollView();
            groupedListLeftScroll[listType] = leftScroll;

            activeGroup = groups.FirstOrDefault(group => group.Key == activeKey);
            Rect rightHeader = new Rect(rightPane.x + 6f, rightPane.y + 27f, rightPane.width - 12f, 22f);
            if (activeGroup != null)
            {
                float buttonWidth = Mathf.Min(76f, rightHeader.width * 0.29f);
                Rect countLabel = new Rect(rightHeader.x, rightHeader.y,
                    rightHeader.width - buttonWidth * 2f - 6f, 22f);
                Widgets.Label(countLabel, "선택 " + activeGroup.Items.Count(item => selectedSet.Contains(item.Value))
                    + " / " + activeGroup.Items.Count);
                Rect selectGroup = new Rect(countLabel.xMax + 3f, rightHeader.y, buttonWidth, 22f);
                if (Widgets.ButtonText(selectGroup, "모두 선택"))
                    foreach (ModGroupedValue item in activeGroup.Items) selectedSet.Add(item.Value);
                Rect clearGroup = new Rect(selectGroup.xMax + 3f, rightHeader.y, buttonWidth, 22f);
                if (Widgets.ButtonText(clearGroup, "해제"))
                    foreach (ModGroupedValue item in activeGroup.Items) selectedSet.Remove(item.Value);
            }

            Rect rightList = new Rect(rightPane.x + 4f, rightPane.y + 51f, rightPane.width - 8f, rightPane.height - 55f);
            List<ModGroupedValue> items = activeGroup?.Items ?? new List<ModGroupedValue>();
            Rect rightView = new Rect(0f, 0f, rightList.width - 16f, Mathf.Max(rightList.height, items.Count * 24f));
            Vector2 rightScroll = groupedListRightScroll.TryGetValue(listType, out Vector2 prevRight) ? prevRight : Vector2.zero;
            Widgets.BeginScrollView(rightList, ref rightScroll, rightView);
            float rightY = 0f;
            foreach (ModGroupedValue item in items)
            {
                bool active = selectedSet.Contains(item.Value);
                Rect row = new Rect(0f, rightY, rightView.width, 23f);
                string display = showDefNames
                    ? (string.IsNullOrWhiteSpace(item.DisplayLabel) ? item.Value : item.DisplayLabel + " [" + item.Value + "]")
                    : item.Value;
                DrawCheckboxWithLabel(row, display, ref active);
                if (active) selectedSet.Add(item.Value); else selectedSet.Remove(item.Value);
                string tip = "항목: " + (item.DisplayLabel ?? item.Value) + "\\n값: " + item.Value
                    + "\\n출처 모드: " + item.ModLabel
                    + (string.IsNullOrWhiteSpace(item.PackageId) ? string.Empty : "\\nPackageId: " + item.PackageId);
                if (!string.IsNullOrWhiteSpace(item.Detail)) tip += "\\n" + item.Detail;
                TooltipHandler.TipRegion(row, tip);
                rightY += 24f;
            }
            Widgets.EndScrollView();
            groupedListRightScroll[listType] = rightScroll;
            selected.Clear();
            selected.AddRange(selectedSet.OrderBy(value => value, StringComparer.OrdinalIgnoreCase));
            y += paneHeight + 7f;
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
            ref float y,
            Action<string> onAdded = null)
        {
            Widgets.Label(new Rect(0f, y, width, 21f), label);
            y += 22f;

            buffer = Widgets.TextField(new Rect(0f, y, width - 82f, 23f), buffer ?? "");
            if (Widgets.ButtonText(new Rect(width - 77f, y, 77f, 23f), "직접 추가")
                && !string.IsNullOrWhiteSpace(buffer))
            {
                string value = buffer.Trim();
                ApparelLayerDef layer = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(value);
                if (layer == null)
                {
                    Messages.Message("등록된 ApparelLayerDef를 찾을 수 없습니다: " + value
                        + ". 직접 추가는 새 Def를 생성하지 않습니다. 실제 DefName을 입력하세요.",
                        MessageTypeDefOf.RejectInput, false);
                }
                else if (values.Any(existing => string.Equals(existing, value, StringComparison.Ordinal)))
                {
                    Messages.Message("이미 추가된 ApparelLayerDefName입니다: " + value,
                        MessageTypeDefOf.RejectInput, false);
                }
                else
                {
                    values.Add(value);
                    onAdded?.Invoke(value);
                    buffer = "";
                    Messages.Message("ApparelLayerDef를 추가했습니다: " + layer.LabelCap + " [" + layer.defName + "]",
                        MessageTypeDefOf.PositiveEvent, false);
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

            // Keep every saved DefName in the selection set, even when its source mod is
            // currently disabled or the preset target type temporarily filters it out.
            // The source picker only renders installed compatible Defs, but saving the
            // selection must not erase unavailable names.
            foreach (string name in preset.SelectedSourceDefNames)
            {
                if (!string.IsNullOrWhiteSpace(name))
                    selectedSourceNames.Add(name);
            }
            SaveSelectionForPreset(preset);
        }

        private static List<string> FilterSelectionForPreset(IEnumerable<string> names, EquipmentDefPreset targetPreset)
        {
            // Keep missing or currently incompatible names when pasting Clone Targets templates.
            // They become selectable again when the source mod or preset target is restored.
            return (names ?? Enumerable.Empty<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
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
                Widgets.Label(new Rect(inner.x, inner.y + 30f, inner.width, 30f), "프리셋을 먼저 선택하세요.");
                return;
            }

            float y = titleRect.yMax + 3f;
            List<string> unavailableSelectedNames = selectedSourceNames
                .Where(name =>
                {
                    ThingDef source = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                    return source == null || !EquipmentDefGenerator.IsSupportedEquipment(source, preset.Target);
                })
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
            if (unavailableSelectedNames.Count > 0)
            {
                const float removeWidth = 112f;
                Rect unavailableMessage = new Rect(inner.x, y,
                    Mathf.Max(100f, inner.width - removeWidth - 5f), 36f);
                Widgets.Label(unavailableMessage,
                    "현재 확인할 수 없는 원본 " + unavailableSelectedNames.Count
                    + "개를 보존 중입니다. 원본 모드 복구 또는 장비 유형 변경 시 다시 표시됩니다.");
                Rect removeUnavailable = new Rect(unavailableMessage.xMax + 5f, y + 5f,
                    removeWidth, 26f);
                if (Widgets.ButtonText(removeUnavailable, "보존 대상 제거"))
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        "현재 확인할 수 없는 원본 선택 " + unavailableSelectedNames.Count
                        + "개를 이 프리셋에서 제거할까요?\n제거한 DefName은 저장된 복제 대상 목록에서도 삭제됩니다.",
                        () =>
                        {
                            foreach (string defName in unavailableSelectedNames)
                                selectedSourceNames.Remove(defName);
                            SaveSelectionForPreset(preset);
                            mod.WriteSettings();
                        },
                        true,
                        "보존 대상 제거 확인"));
                }
                TooltipHandler.TipRegion(removeUnavailable,
                    "현재 설치되지 않았거나 프리셋 유형과 맞지 않아 목록에 표시되지 않는 선택만 제거합니다.");
                y += 39f;
            }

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

            Rect saveTargetsRect = new Rect(clearRect.xMax + gap, y, buttonWidth, 24f);
            if (Widgets.ButtonText(saveTargetsRect, "선택 저장"))
            {
                SaveSelectionForPreset(preset);
                mod.WriteSettings();
                Messages.Message(preset.Name + " 프리셋의 복제 대상 선택을 저장했습니다. 현재 게임에 반영하려면 모드 옵션의 '실시간 Def 적용'을 누르세요.",
                    MessageTypeDefOf.TaskCompletion, false);
            }
            TooltipHandler.TipRegion(saveTargetsRect,
                "현재 선택 상태를 이 프리셋의 복제 대상으로 저장합니다. 별도 대기 목록은 사용하지 않습니다.");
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

            // Apparel filters apply only to apparel; they must not hide weapons in All Equipment presets.
            if (source?.apparel == null) return true;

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

        private void DeleteCategory(EquipmentPresetCategory category)
        {
            if (category == null)
                return;
            if (settings.Categories.Count <= 1)
            {
                Messages.Message("마지막 분류는 삭제할 수 없습니다.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            EquipmentPresetCategory replacement = settings.Categories
                .Where(item => item.Id != category.Id)
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .First();
            int movedPresetCount = settings.Presets.Count(item => item.CategoryId == category.Id);
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                "'" + category.Name + "' 분류를 삭제할까요?\n"
                + "소속 프리셋 " + movedPresetCount + "개는 '"
                + replacement.Name + "' 분류로 이동합니다. 프리셋 설정과 복제 대상은 유지됩니다.",
                () => DeleteCategoryConfirmed(category, replacement),
                true,
                "분류 삭제 확인"));
        }

        private void DeleteCategoryConfirmed(
            EquipmentPresetCategory category,
            EquipmentPresetCategory replacement)
        {
            if (category == null || replacement == null
                || !settings.Categories.Contains(category)
                || !settings.Categories.Contains(replacement)
                || settings.Categories.Count <= 1)
                return;

            foreach (EquipmentDefPreset preset in settings.Presets.Where(item => item.CategoryId == category.Id))
                preset.CategoryId = replacement.Id;

            settings.Categories.Remove(category);
            collapsedPresetCategories.Remove(category.Id);
            if (selectedCategoryId == category.Id)
                selectedCategoryId = replacement.Id;
            if (editingCategoryId == category.Id)
            {
                editingCategoryId = string.Empty;
                editingCategoryNameBuffer = string.Empty;
            }
            presetScroll = Vector2.zero;
            mod.WriteSettings();
        }

        private void MovePresetToCategory(
            EquipmentDefPreset preset,
            EquipmentPresetCategory category)
        {
            if (preset == null || category == null
                || preset.CategoryId == category.Id
                || !settings.Categories.Contains(category))
                return;

            SaveSelectionForPreset(preset);
            SaveSourceScrollForCurrentCategory();
            preset.CategoryId = category.Id;
            selectedCategoryId = category.Id;
            collapsedPresetCategories.Remove(category.Id);
            presetScroll = Vector2.zero;
            RestoreSourceScrollForCategory(category.Id);
            mod.WriteSettings();
            Messages.Message("'" + preset.Name + "' 프리셋을 '" + category.Name
                + "' 분류로 이동했습니다. 프리셋의 장비 유형과 설정은 유지됩니다.",
                MessageTypeDefOf.PositiveEvent, false);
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
                ClearOriginalStats = p.ClearOriginalStats,
                SelectedSourceDefNames = new List<string>(p.SelectedSourceDefNames ?? new List<string>()),
                ReplaceTradeTags = p.ReplaceTradeTags,
                TradeTags = new List<string>(p.TradeTags),
                ReplaceApparelTags = p.ReplaceApparelTags,
                ApparelTags = new List<string>(p.ApparelTags),
                ReplaceBodyPartGroups = p.ReplaceBodyPartGroups,
                BodyPartGroupDefNames = new List<string>(p.BodyPartGroupDefNames),
                ReplaceApparelLayers = p.ReplaceApparelLayers,
                ApparelLayerDefNames = new List<string>(p.ApparelLayerDefNames),
                ManualApparelLayerDrawOrderOverrides =
                    CloneApparelLayerDrawOrderOverrides(p.ManualApparelLayerDrawOrderOverrides),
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
                    : new EquipmentStatOverride(x.StatDefName, x.Value) { Mode = x.Mode, Enabled = x.Enabled }).ToList();
        }

        private static List<EquipmentApparelLayerDrawOrderOverride> CloneApparelLayerDrawOrderOverrides(
            List<EquipmentApparelLayerDrawOrderOverride> source)
        {
            return (source ?? new List<EquipmentApparelLayerDrawOrderOverride>())
                .Where(entry => entry != null)
                .Select(entry => new EquipmentApparelLayerDrawOrderOverride(
                    entry.ApparelLayerDefName, entry.DrawOrder))
                .ToList();
        }

        private void DeletePreset(EquipmentDefPreset preset)
        {
            if (preset == null) return;
            settings.Presets.Remove(preset);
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
