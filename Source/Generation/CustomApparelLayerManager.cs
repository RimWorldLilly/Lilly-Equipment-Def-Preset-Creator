using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.EquipmentDefPresetCreator.Settings;
using Verse;

namespace Lilly.EquipmentDefPresetCreator.Generation
{
    /// <summary>
    /// Registers settings-backed custom ApparelLayerDefs without changing existing defs.
    /// </summary>
    public static class CustomApparelLayerManager
    {
        private static readonly Dictionary<string, ApparelLayerDef> RegisteredLayers =
            new Dictionary<string, ApparelLayerDef>(StringComparer.Ordinal);

        public static bool IsValidDefName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            char first = value[0];
            if (!((first >= 'A' && first <= 'Z') || (first >= 'a' && first <= 'z')))
                return false;

            for (int i = 1; i < value.Length; i++)
            {
                char character = value[i];
                if (!((character >= 'A' && character <= 'Z')
                    || (character >= 'a' && character <= 'z')
                    || (character >= '0' && character <= '9')
                    || character == '_'))
                    return false;
            }

            return true;
        }

        public static int RegisterAll(
            IEnumerable<EquipmentCustomApparelLayerDefinition> definitions,
            ModContentPack content)
        {
            if (definitions == null || content == null)
                return 0;

            int registered = 0;
            foreach (EquipmentCustomApparelLayerDefinition definition in definitions)
            {
                if (TryRegister(definition, content, out _, out string error))
                {
                    registered++;
                }
                else
                {
                    Log.Warning("[Lilly Equipment Def Preset Creator] 커스텀 ApparelLayerDef 등록을 건너뜁니다: "
                        + (definition?.DefName ?? "(null)") + " / " + error);
                }
            }
            return registered;
        }

        public static bool TryRegister(
            EquipmentCustomApparelLayerDefinition definition,
            ModContentPack content,
            out ApparelLayerDef layer,
            out string error)
        {
            layer = null;
            error = string.Empty;

            if (definition == null)
            {
                error = "설정이 비어 있습니다.";
                return false;
            }
            definition.EnsureDefaults();

            if (!IsValidDefName(definition.DefName))
            {
                error = "DefName은 영문자로 시작하고 영문자·숫자·밑줄만 사용할 수 있습니다.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(definition.Label))
            {
                error = "표시 이름이 비어 있습니다.";
                return false;
            }
            if (content == null)
            {
                error = "모드 ContentPack을 확인할 수 없습니다.";
                return false;
            }

            ApparelLayerDef existing = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(definition.DefName);
            if (existing != null)
            {
                if (RegisteredLayers.TryGetValue(definition.DefName, out ApparelLayerDef registered)
                    && ReferenceEquals(existing, registered))
                {
                    existing.label = definition.Label;
                    existing.drawOrder = definition.DrawOrder;
                    existing.ClearCachedData();
                    layer = existing;
                    return true;
                }

                error = "같은 DefName을 사용하는 기존 레이어가 이미 등록되어 있습니다. 기존 Def는 덮어쓰지 않습니다.";
                return false;
            }

            var created = new ApparelLayerDef
            {
                defName = definition.DefName,
                label = definition.Label,
                drawOrder = definition.DrawOrder,
                modContentPack = content,
                generated = true
            };
            created.ResolveDefNameHash();
            created.shortHash = CreateUniqueShortHash(created.defName);
            DefDatabase<ApparelLayerDef>.Add(created);
            DefDatabase<ApparelLayerDef>.InitializeShortHashDictionary();

            RegisteredLayers.Add(created.defName, created);
            layer = created;
            EquipmentDefPresetCreatorMod.LogGeneralMessage("[Lilly Equipment Def Preset Creator] 커스텀 ApparelLayerDef 등록: "
                + created.defName + " / " + created.label + " / drawOrder=" + created.drawOrder);
            return true;
        }

        private static ushort CreateUniqueShortHash(string defName)
        {
            var usedHashes = new HashSet<ushort>(
                DefDatabase<ApparelLayerDef>.AllDefsListForReading
                    .Where(definition => definition != null && definition.shortHash != 0)
                    .Select(definition => definition.shortHash));

            uint stableHash = unchecked((uint)GenText.StableStringHash(defName));
            ushort hash = (ushort)(stableHash % 65535u);
            for (int attempts = 0; attempts < 65535; attempts++)
            {
                if (hash != 0 && !usedHashes.Contains(hash))
                    return hash;

                hash++;
                if (hash == 0)
                    hash = 1;
            }

            throw new InvalidOperationException("ApparelLayerDef shortHash를 할당할 수 없습니다: " + defName);
        }
    }
}
