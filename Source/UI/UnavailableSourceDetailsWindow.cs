using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using Lilly.EquipmentDefPresetCreator.Generation;
using UnityEngine;
using Verse;

namespace Lilly.EquipmentDefPresetCreator.UI
{
    public sealed class UnavailableSourceDetailsWindow : Window
    {
        private readonly string detailsText;
        private readonly int itemCount;
        private Vector2 scrollPosition;

        public UnavailableSourceDetailsWindow(
            IReadOnlyList<EquipmentDefGenerator.UnavailableSourceDetail> entries)
        {
            List<EquipmentDefGenerator.UnavailableSourceDetail> items =
                (entries ?? new List<EquipmentDefGenerator.UnavailableSourceDetail>())
                .Where(entry => entry != null)
                .ToList();

            itemCount = items.Count;
            detailsText = BuildDetailsText(items);
            optionalTitle = "LillyEquipmentDefPresetCreator.UnavailableSourceDetailsTitle".Translate();
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            draggable = true;
            resizeable = true;
            doCloseX = true;
            doCloseButton = false;
            preventCameraMotion = true;
        }

        public override Vector2 InitialSize =>
            new Vector2(
                Mathf.Min(720f, global::Verse.UI.screenWidth - 80f),
                Mathf.Min(560f, global::Verse.UI.screenHeight - 80f));

        public override void DoWindowContents(Rect inRect)
        {
            const float headerHeight = 30f;
            const float buttonWidth = 116f;
            const float gap = 6f;

            Rect headerRect = new Rect(inRect.x, inRect.y,
                Mathf.Max(80f, inRect.width - buttonWidth - gap), headerHeight);
            Widgets.Label(headerRect,
                "LillyEquipmentDefPresetCreator.UnavailableSourceDetailsHeader".Translate(itemCount));

            Rect copyButtonRect = new Rect(inRect.xMax - buttonWidth, inRect.y,
                buttonWidth, headerHeight);
            if (Widgets.ButtonText(copyButtonRect,
                "LillyEquipmentDefPresetCreator.UnavailableSourceCopyButton".Translate()))
            {
                GUIUtility.systemCopyBuffer = detailsText;
                Messages.Message(
                    "LillyEquipmentDefPresetCreator.UnavailableSourceCopied".Translate(),
                    MessageTypeDefOf.PositiveEvent, false);
            }

            Rect scrollRect = new Rect(inRect.x, inRect.y + headerHeight + gap,
                inRect.width, Mathf.Max(0f, inRect.height - headerHeight - gap));
            float textWidth = Mathf.Max(100f, scrollRect.width - 18f);
            float contentHeight = Mathf.Max(
                scrollRect.height,
                Text.CalcHeight(detailsText, textWidth) + 12f);
            Rect viewRect = new Rect(0f, 0f, textWidth, contentHeight);

            Widgets.BeginScrollView(scrollRect, ref scrollPosition, viewRect);
            Widgets.TextArea(
                new Rect(0f, 0f, viewRect.width, viewRect.height),
                detailsText, true);
            Widgets.EndScrollView();
        }

        private static string BuildDetailsText(
            IReadOnlyList<EquipmentDefGenerator.UnavailableSourceDetail> items)
        {
            if (items == null || items.Count == 0)
                return string.Empty;

            var builder = new StringBuilder();
            builder.AppendLine("처리 보류 항목: " + items.Count + "개");
            builder.AppendLine();

            for (int i = 0; i < items.Count; i++)
            {
                EquipmentDefGenerator.UnavailableSourceDetail item = items[i];
                builder.Append(i + 1).AppendLine(".");
                builder.Append("원본 DefName: ")
                    .AppendLine(item.SourceDefName ?? string.Empty);
                builder.Append("예상 복제 DefName: ")
                    .AppendLine(item.ExpectedCloneDefName ?? string.Empty);
                builder.Append("프리셋: ")
                    .AppendLine(item.PresetName ?? string.Empty);
                builder.Append("보류 사유: ")
                    .AppendLine(item.Reason ?? string.Empty);
                builder.AppendLine();
            }

            return builder.ToString();
        }
    }
}
