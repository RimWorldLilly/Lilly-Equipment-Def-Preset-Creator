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
        private enum MainTab { Presets, CloneWork }

        private readonly EquipmentDefPresetCreatorMod mod;
        private readonly EquipmentDefPresetSettings settings;
        private MainTab tab = MainTab.Presets;

        private Vector2 categoryScroll;
        private Vector2 presetScroll;
        private Vector2 editorScroll;
        private Vector2 sourceScroll;
        private Vector2 bindingScroll;

        private string selectedCategoryId;
        private string selectedPresetId;
        private string selectedPresetForCloneId;
        private string categoryNameBuffer = "";
        private string categoryRenameBuffer = "";
        private string presetSearch = "";
        private string sourceSearch = "";
        private string tradeTagSearch = "";
        private string apparelTagSearch = "";
        private string bodyPartGroupSearch = "";
        private string apparelLayerSearch = "";
        private string apparelLayerManualInput = "";
        private readonly HashSet<string> selectedSourceNames = new HashSet<string>(StringComparer.Ordinal);

        public EquipmentDefCreatorWindow(EquipmentDefPresetCreatorMod mod)
        {
            this.mod = mod;
            settings = mod.Settings;
            settings.EnsureDefaults();
            selectedCategoryId = settings.Categories.FirstOrDefault()?.Id;
            categoryRenameBuffer = settings.Categories.FirstOrDefault()?.Name ?? "";
            selectedPresetId = settings.Presets.FirstOrDefault()?.Id;
            selectedPresetForCloneId = selectedPresetId;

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

            if (tab == MainTab.Presets)
                DrawPresetManager(main);
            else
                DrawCloneWork(main);
        }

        public override void PreClose()
        {
            base.PreClose();
            mod.WriteSettings();
        }

        private void DrawHeader(Rect rect)
        {
            Widgets.Label(new Rect(rect.x, rect.y, rect.width * 0.55f, 30f),
                "Lilly 장비 Def 프리셋 제작기");
            float w = 130f;
            float x = rect.xMax - w * 2f - 8f;
            if (Widgets.ButtonText(new Rect(x, rect.y, w, 28f), "프리셋 관리"))
                tab = MainTab.Presets;
            if (Widgets.ButtonText(new Rect(x + w + 8f, rect.y, w, 28f), "복제 작업"))
                tab = MainTab.CloneWork;
        }

        private void DrawPresetManager(Rect rect)
        {
            float gap = 8f;
            float categoryWidth = Mathf.Max(155f, rect.width * 0.17f);
            float presetWidth = Mathf.Max(210f, rect.width * 0.23f);
            Rect categories = new Rect(rect.x, rect.y, categoryWidth, rect.height);
            Rect presets = new Rect(categories.xMax + gap, rect.y, presetWidth, rect.height);
            Rect editor = new Rect(presets.xMax + gap, rect.y, rect.xMax - presets.xMax - gap, rect.height);

            DrawCategoryPanel(categories);
            DrawPresetListPanel(presets);
            DrawPresetEditorPanel(editor);
        }

        private void DrawCategoryPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 25f), "분류");
            float y = inner.y + 27f;
            categoryNameBuffer = Widgets.TextField(new Rect(inner.x, y, inner.width, 24f), categoryNameBuffer);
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
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 25f), "프리셋 목록");
            float y = inner.y + 27f;
            presetSearch = Widgets.TextField(new Rect(inner.x, y, inner.width, 24f), presetSearch);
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
                    selectedPresetId = preset.Id;
                    selectedPresetForCloneId = preset.Id;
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
            Widgets.Label(new Rect(inner.x, inner.y, inner.width - 90f, 25f), "프리셋 편집: " + preset.Name);
            if (Widgets.ButtonText(new Rect(inner.xMax - 80f, inner.y, 80f, 24f), "저장"))
                mod.WriteSettings();

            Rect scroll = new Rect(inner.x, inner.y + 30f, inner.width, inner.height - 66f);
            Rect view = new Rect(0f, 0f, scroll.width - 18f, 6000f);
            Widgets.BeginScrollView(scroll, ref editorScroll, view);
            float y = 0f;
            float width = view.width;

            DrawTarget(preset, width, ref y);
            DrawTextRow("프리셋 이름", ref preset.Name, width, ref y);
            DrawTextRow("설명", ref preset.Description, width, ref y);
            DrawTextRow("생성 DefName 접두사", ref preset.DefNamePrefix, width, ref y);
            DrawTextRow("Label 접미사", ref preset.LabelSuffix, width, ref y);

            Widgets.CheckboxLabeled(new Rect(0f, y, width, 24f),
                "원본 설명 대신 직접 작성한 설명 사용", ref preset.OverrideDescription);
            y += 27f;
            if (preset.OverrideDescription)
                DrawTextRow("새 설명", ref preset.CustomDescription, width, ref y);

            Widgets.CheckboxLabeled(new Rect(0f, y, width, 24f),
                "최대 중첩 수 직접 설정", ref preset.OverrideStackLimit);
            y += 26f;
            if (preset.OverrideStackLimit)
                DrawIntRow("최대 중첩 수", ref preset.StackLimit, width, ref y);

            Section("공통 스탯", width, ref y);
            DrawStatList("Stat Bases", preset.StatBases, width, ref y);
            DrawStatList("Stat Factors", preset.StatFactors, width, ref y);
            DrawStatList("Stat Offsets", preset.StatOffsets, width, ref y);

            Widgets.CheckboxLabeled(new Rect(0f, y, width, 24f),
                "Trade Tags를 아래 목록으로 교체", ref preset.ReplaceTradeTags);
            y += 26f;
            DrawStringList("Trade Tags", preset.TradeTags,
                DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(def => def.tradeTags != null)
                    .SelectMany(def => def.tradeTags),
                ref tradeTagSearch, width, ref y);

            if (preset.Target != EquipmentPresetTarget.Weapon)
            {
                Section("의류 전용 설정", width, ref y);
                Widgets.CheckboxLabeled(new Rect(0f, y, width, 24f),
                    "Apparel Tags 교체", ref preset.ReplaceApparelTags);
                y += 26f;
                DrawStringList("Apparel Tags", preset.ApparelTags,
                    DefDatabase<ThingDef>.AllDefsListForReading
                        .Where(def => def.apparel?.tags != null)
                        .SelectMany(def => def.apparel.tags),
                    ref apparelTagSearch, width, ref y);

                Widgets.CheckboxLabeled(new Rect(0f, y, width, 24f),
                    "Covered Body Parts 교체", ref preset.ReplaceBodyPartGroups);
                y += 26f;
                DrawDefList("BodyPartGroupDef", preset.BodyPartGroupDefNames,
                    DefDatabase<BodyPartGroupDef>.AllDefsListForReading.Select(d => d.defName),
                    ref bodyPartGroupSearch, width, ref y);

                Widgets.CheckboxLabeled(new Rect(0f, y, width, 24f),
                    "Apparel Layers 교체", ref preset.ReplaceApparelLayers);
                y += 26f;
                DrawDefList("ApparelLayerDef", preset.ApparelLayerDefNames,
                    DefDatabase<ApparelLayerDef>.AllDefsListForReading.Select(d => d.defName),
                    ref apparelLayerSearch, width, ref y);
                DrawManualDefNameEntry("ApparelLayerDefName 직접 추가", preset.ApparelLayerDefNames,
                    ref apparelLayerManualInput, width, ref y);
            }

            if (preset.Target != EquipmentPresetTarget.Apparel)
            {
                Section("무기 전용 설정", width, ref y);
                DrawFloatOverride("근접 Tool 공격력", ref preset.OverrideMeleePower, ref preset.MeleePower, width, ref y);
                DrawFloatOverride("근접 Tool 방어 관통", ref preset.OverrideMeleeArmorPenetration,
                    ref preset.MeleeArmorPenetration, width, ref y);
                DrawFloatOverride("근접 Tool 재사용 대기", ref preset.OverrideMeleeCooldown,
                    ref preset.MeleeCooldown, width, ref y);
                DrawFloatOverride("원거리 사거리", ref preset.OverrideRangedRange,
                    ref preset.RangedRange, width, ref y);
                DrawIntOverride("점사 횟수", ref preset.OverrideBurstShotCount,
                    ref preset.BurstShotCount, width, ref y);
                DrawFloatOverride("원거리 준비 시간", ref preset.OverrideRangedWarmup,
                    ref preset.RangedWarmup, width, ref y);
                DrawFloatOverride("원거리 재사용 대기", ref preset.OverrideRangedCooldown,
                    ref preset.RangedCooldown, width, ref y);
            }

            Widgets.EndScrollView();

            float footerY = inner.yMax - 29f;
            if (Widgets.ButtonText(new Rect(inner.x, footerY, 100f, 24f), "프리셋 삭제"))
                DeletePreset(preset);
            if (Widgets.ButtonText(new Rect(inner.xMax - 90f, footerY, 90f, 24f), "저장"))
                mod.WriteSettings();
        }

        private void DrawTextRow(string label, ref string value, float width, ref float y)
        {
            Widgets.Label(new Rect(0f, y, 145f, 23f), label);
            value = Widgets.TextField(new Rect(150f, y, Mathf.Max(60f, width - 150f), 23f), value ?? "");
            y += 28f;
        }

        private void DrawTarget(EquipmentDefPreset preset, float width, ref float y)
        {
            Widgets.Label(new Rect(0f, y, 145f, 23f), "적용 장비 유형");
            float x = 150f;
            foreach (EquipmentPresetTarget target in Enum.GetValues(typeof(EquipmentPresetTarget)))
            {
                float w = target == EquipmentPresetTarget.AnyEquipment ? 105f : 78f;
                if (Widgets.RadioButtonLabeled(new Rect(x, y, w, 23f), TargetLabel(target), preset.Target == target))
                    preset.Target = target;
                x += w + 3f;
            }
            y += 28f;
        }

        private void DrawIntRow(string label, ref int value, float width, ref float y)
        {
            Widgets.Label(new Rect(0f, y, 145f, 23f), label);
            string input = Widgets.TextField(new Rect(150f, y, 100f, 23f),
                value.ToString(CultureInfo.InvariantCulture));
            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                value = Math.Max(1, parsed);
            y += 28f;
        }

        private void Section(string label, float width, ref float y)
        {
            Widgets.DrawLineHorizontal(0f, y + 3f, width);
            y += 7f;
            Widgets.Label(new Rect(0f, y, width, 24f), label);
            y += 26f;
        }

        private void DrawStatList(string label, List<EquipmentStatOverride> entries, float width, ref float y)
        {
            Widgets.Label(new Rect(0f, y, width - 95f, 22f), label + " (" + entries.Count + ")");
            if (Widgets.ButtonText(new Rect(width - 90f, y, 90f, 22f), "+ StatDef"))
                OpenStatMenu(entries, label == "Stat Factors" ? 1f : 0f);
            y += 24f;

            foreach (EquipmentStatOverride entry in entries.ToList())
            {
                Rect row = new Rect(0f, y, width, 24f);
                bool enabled = entry.Enabled;
                Widgets.Checkbox(new Vector2(row.x + 2f, row.y + 3f), ref enabled);
                entry.Enabled = enabled;
                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName);
                Widgets.Label(new Rect(row.x + 25f, row.y, Mathf.Max(70f, width - 175f), 22f),
                    stat?.LabelCap ?? entry.StatDefName ?? "(missing StatDef)");
                string value = Widgets.TextField(new Rect(width - 140f, row.y, 92f, 22f),
                    entry.Value.ToString("0.###", CultureInfo.InvariantCulture));
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                    entry.Value = parsed;
                if (Widgets.ButtonText(new Rect(width - 42f, row.y, 40f, 22f), "X"))
                    entries.Remove(entry);
                y += 26f;
            }
        }

        private void OpenStatMenu(List<EquipmentStatOverride> entries, float defaultValue)
        {
            var existing = new HashSet<string>(entries.Where(x => x != null)
                .Select(x => x.StatDefName), StringComparer.Ordinal);

            List<StatDef> availableStats = DefDatabase<StatDef>.AllDefsListForReading
                .Where(x => x != null && !existing.Contains(x.defName))
                .ToList();

            if (availableStats.Count == 0)
            {
                Messages.Message("추가할 StatDef가 없습니다.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            var categories = availableStats
                .GroupBy(stat => stat.category)
                .OrderBy(group => group.Key?.displayOrder ?? int.MaxValue)
                .ThenBy(group => group.Key == null
                    ? "분류 없음"
                    : group.Key.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ToList();

            List<FloatMenuOption> categoryOptions = categories
                .Select(group =>
                {
                    string categoryName = group.Key == null
                        ? "분류 없음"
                        : group.Key.LabelCap.ToString();
                    List<StatDef> stats = group
                        .OrderBy(stat => stat.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                        .ThenBy(stat => stat.defName, StringComparer.Ordinal)
                        .ToList();

                    return new FloatMenuOption(
                        categoryName + " (" + stats.Count + ")",
                        () => OpenStatCategoryMenu(categoryName, stats, entries, defaultValue));
                })
                .ToList();

            Find.WindowStack.Add(new FloatMenu(categoryOptions, "Stat 카탈로그"));
        }

        private void OpenStatCategoryMenu(
            string categoryName,
            List<StatDef> stats,
            List<EquipmentStatOverride> entries,
            float defaultValue)
        {
            List<FloatMenuOption> options = stats
                .Select(stat => new FloatMenuOption(
                    stat.LabelCap + " (" + stat.defName + ")",
                    () => entries.Add(new EquipmentStatOverride(stat.defName, defaultValue))))
                .ToList();

            if (options.Count > 0)
                Find.WindowStack.Add(new FloatMenu(options, categoryName));
        }

        private void DrawStringList(
            string label,
            List<string> selected,
            IEnumerable<string> availableValues,
            ref string search,
            float width,
            ref float y)
        {
            var selectedSet = new HashSet<string>(selected ?? new List<string>(), StringComparer.Ordinal);
            List<string> values = (availableValues ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Concat(selectedSet)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToList();

            Widgets.Label(new Rect(0f, y, width, 21f),
                label + " (" + selected.Count + " / " + values.Count + ")");
            y += 22f;
            search = Widgets.TextField(new Rect(0f, y, width, 23f), search ?? "");
            y += 25f;

            foreach (string value in values.Where(value =>
                string.IsNullOrWhiteSpace(search)
                || value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                bool isSelected = selectedSet.Contains(value);
                Widgets.CheckboxLabeled(new Rect(0f, y, width, 22f), value, ref isSelected);
                if (isSelected) selectedSet.Add(value);
                else selectedSet.Remove(value);
                y += 23f;
            }

            selected.Clear();
            selected.AddRange(values.Where(selectedSet.Contains));
            y += 5f;
        }

        private void DrawDefList(
            string label,
            List<string> selected,
            IEnumerable<string> all,
            ref string search,
            float width,
            ref float y)
        {
            var selectedSet = new HashSet<string>(selected ?? new List<string>(), StringComparer.Ordinal);
            List<string> values = (all ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Concat(selectedSet)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToList();

            Widgets.Label(new Rect(0f, y, width, 22f),
                label + " (" + selected.Count + " / " + values.Count + ")");
            y += 23f;
            search = Widgets.TextField(new Rect(0f, y, width, 23f), search ?? "");
            y += 25f;

            foreach (string name in values.Where(name =>
                string.IsNullOrWhiteSpace(search)
                || name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                bool isSelected = selectedSet.Contains(name);
                Widgets.CheckboxLabeled(new Rect(0f, y, width, 22f), name, ref isSelected);
                if (isSelected) selectedSet.Add(name);
                else selectedSet.Remove(name);
                y += 23f;
            }

            selected.Clear();
            selected.AddRange(values.Where(selectedSet.Contains));
            y += 5f;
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

        private void DrawFloatOverride(string label, ref bool enabled, ref float value, float width, ref float y)
        {
            Widgets.CheckboxLabeled(new Rect(0f, y, width * 0.58f, 23f), label, ref enabled);
            string input = Widgets.TextField(new Rect(width * 0.61f, y, width * 0.37f, 23f),
                value.ToString("0.###", CultureInfo.InvariantCulture));
            if (float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                value = parsed;
            y += 26f;
        }

        private void DrawIntOverride(string label, ref bool enabled, ref int value, float width, ref float y)
        {
            Widgets.CheckboxLabeled(new Rect(0f, y, width * 0.58f, 23f), label, ref enabled);
            string input = Widgets.TextField(new Rect(width * 0.61f, y, width * 0.37f, 23f),
                value.ToString(CultureInfo.InvariantCulture));
            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                value = Math.Max(1, parsed);
            y += 26f;
        }

        private void DrawCloneWork(Rect rect)
        {
            float gap = 8f;
            float leftWidth = Mathf.Max(220f, rect.width * 0.27f);
            Rect left = new Rect(rect.x, rect.y, leftWidth, rect.height);
            Rect right = new Rect(left.xMax + gap, rect.y, rect.xMax - left.xMax - gap, rect.height);
            DrawPresetSelector(left);
            DrawSourceAndBindings(right);
        }

        private void DrawPresetSelector(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 26f), "① 적용할 프리셋");
            EquipmentDefPreset selected = settings.GetPreset(selectedPresetForCloneId);
            if (Widgets.ButtonText(new Rect(inner.x, inner.y + 28f, inner.width, 29f),
                selected == null ? "프리셋 선택" : selected.Name + " ▼"))
                OpenPresetMenu();

            if (selected == null)
            {
                Widgets.Label(new Rect(inner.x, inner.y + 65f, inner.width, 45f),
                    "먼저 프리셋 관리에서 프리셋을 만드세요.");
                return;
            }

            Widgets.Label(new Rect(inner.x, inner.y + 66f, inner.width, 64f),
                "분류: " + (settings.GetCategory(selected.CategoryId)?.Name ?? "없음")
                + "\n유형: " + TargetLabel(selected.Target)
                + "\n접두사: " + selected.DefNamePrefix);
            if (Widgets.ButtonText(new Rect(inner.x, inner.y + 136f, inner.width, 28f), "프리셋 편집"))
            {
                tab = MainTab.Presets;
                selectedPresetId = selected.Id;
            }
        }

        private void OpenPresetMenu()
        {
            List<FloatMenuOption> options = settings.Presets
                .OrderBy(p => settings.GetCategory(p.CategoryId)?.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .Select(p => new FloatMenuOption(
                    (settings.GetCategory(p.CategoryId)?.Name ?? "분류 없음") + " / " + p.Name,
                    () =>
                    {
                        selectedPresetForCloneId = p.Id;
                        selectedSourceNames.Clear();
                    })).ToList();

            if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
        }

        private void DrawSourceAndBindings(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f), "② 원본 장비 선택");
            EquipmentDefPreset preset = settings.GetPreset(selectedPresetForCloneId);
            if (preset == null)
            {
                Widgets.Label(new Rect(inner.x, inner.y + 30f, inner.width, 30f), "사용할 프리셋을 선택하세요.");
                return;
            }

            float y = inner.y + 27f;
            sourceSearch = Widgets.TextField(new Rect(inner.x, y, inner.width, 24f), sourceSearch);
            y += 28f;

            float w = (inner.width - 10f) / 3f;
            if (Widgets.ButtonText(new Rect(inner.x, y, w, 24f), "모두 선택"))
                foreach (ThingDef source in GetVisibleSources(preset)) selectedSourceNames.Add(source.defName);
            if (Widgets.ButtonText(new Rect(inner.x + w + 5f, y, w, 24f), "선택 해제"))
                selectedSourceNames.Clear();
            if (Widgets.ButtonText(new Rect(inner.x + (w + 5f) * 2f, y, w, 24f), "대기 목록 추가"))
                AddSelectedBindings(preset);
            y += 29f;

            float sourceHeight = Mathf.Max(140f, inner.height * 0.48f);
            Rect sourceRect = new Rect(inner.x, y, inner.width, sourceHeight);
            DrawSourceList(sourceRect, preset);
            y += sourceHeight + 5f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 22f),
                "③ 복제 대기 목록 (" + settings.CloneBindings.Count + ")");
            y += 23f;

            Rect bindingsRect = new Rect(inner.x, y, inner.width, inner.yMax - y - 45f);
            DrawBindingList(bindingsRect);

            Rect saveRect = new Rect(inner.x, inner.yMax - 36f, inner.width, 30f);
            if (Widgets.ButtonText(saveRect, "복제 설정 저장 · 다음 게임 시작 시 Def 생성"))
            {
                mod.WriteSettings();
                Messages.Message("복제 대기 목록을 저장했습니다. 게임 재시작 후 Def가 등록됩니다.",
                    MessageTypeDefOf.TaskCompletion, false);
            }
        }

        private List<ThingDef> GetVisibleSources(EquipmentDefPreset preset)
        {
            return DefDatabase<ThingDef>.AllDefsListForReading
                .Where(x => EquipmentDefGenerator.IsSupportedEquipment(x, preset.Target))
                .Where(x => string.IsNullOrWhiteSpace(sourceSearch)
                    || (x.label ?? "").IndexOf(sourceSearch, StringComparison.OrdinalIgnoreCase) >= 0
                    || x.defName.IndexOf(sourceSearch, StringComparison.OrdinalIgnoreCase) >= 0
                    || (x.modContentPack?.Name ?? "").IndexOf(sourceSearch, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(x => x.label ?? x.defName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.defName, StringComparer.Ordinal).ToList();
        }

        private void DrawSourceList(Rect rect, EquipmentDefPreset preset)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(5f);
            List<ThingDef> visible = GetVisibleSources(preset);
            float viewHeight = Mathf.Max(inner.height, visible.Count * 31f);
            Widgets.BeginScrollView(inner, ref sourceScroll,
                new Rect(0f, 0f, inner.width - 18f, viewHeight));

            float rowY = 0f;
            foreach (ThingDef source in visible)
            {
                Rect row = new Rect(0f, rowY, inner.width - 18f, 28f);
                bool selected = selectedSourceNames.Contains(source.defName);
                if (selected) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);

                if (Widgets.ButtonInvisible(row))
                {
                    if (selected) selectedSourceNames.Remove(source.defName);
                    else selectedSourceNames.Add(source.defName);
                }
                Widgets.Label(new Rect(row.x + 5f, row.y + 3f, 28f, 22f),
                    source.IsApparel ? "의" : "무");
                Widgets.Label(new Rect(row.x + 35f, row.y + 3f, row.width - 40f, 22f),
                    (source.label ?? source.defName) + " [" + source.defName + "]");
                rowY += 31f;
            }
            Widgets.EndScrollView();

            Widgets.Label(new Rect(rect.x + 8f, rect.yMax - 21f, rect.width - 16f, 18f),
                "검색 결과 " + visible.Count + "개 · 선택 " + selectedSourceNames.Count + "개");
        }

        private void DrawBindingList(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(5f);
            float viewHeight = Mathf.Max(inner.height, settings.CloneBindings.Count * 30f);
            Widgets.BeginScrollView(inner, ref bindingScroll,
                new Rect(0f, 0f, inner.width - 18f, viewHeight));

            float y = 0f;
            foreach (EquipmentCloneBinding binding in settings.CloneBindings.ToList())
            {
                EquipmentDefPreset preset = settings.GetPreset(binding.PresetId);
                ThingDef source = DefDatabase<ThingDef>.GetNamedSilentFail(binding.SourceDefName);
                Rect row = new Rect(0f, y, inner.width - 18f, 27f);
                string cloneName = preset == null || source == null
                    ? "(확인 필요)" : EquipmentDefGenerator.BuildDefName(preset, source);
                Widgets.Label(new Rect(row.x + 4f, row.y + 3f, row.width - 40f, 21f),
                    (preset?.Name ?? "프리셋 없음") + " ← " + binding.SourceDefName + " → " + cloneName);
                if (Widgets.ButtonText(new Rect(row.xMax - 32f, row.y, 30f, 24f), "X"))
                    settings.CloneBindings.Remove(binding);
                y += 30f;
            }
            Widgets.EndScrollView();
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

            mod.WriteSettings();
            selectedSourceNames.Clear();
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
            if (selectedPresetForCloneId != null
                && settings.GetPreset(selectedPresetForCloneId) == null)
                selectedPresetForCloneId = selectedPresetId;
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
            settings.Presets.Add(preset);
            selectedPresetId = preset.Id;
            selectedPresetForCloneId = preset.Id;
            mod.WriteSettings();
        }

        private void DuplicatePreset()
        {
            EquipmentDefPreset source = settings.GetPreset(selectedPresetId);
            if (source == null)
                return;

            EquipmentDefPreset copy = ClonePreset(source);
            copy.Id = Guid.NewGuid().ToString("N");
            copy.Name = source.Name + " Copy";
            settings.Presets.Add(copy);
            selectedPresetId = copy.Id;
            selectedPresetForCloneId = copy.Id;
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
                StatBases = CloneStats(p.StatBases),
                StatFactors = CloneStats(p.StatFactors),
                StatOffsets = CloneStats(p.StatOffsets),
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
            selectedPresetForCloneId = selectedPresetId;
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
