using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lilly.EquipmentDefPresetCreator.Settings;
using Verse;

namespace Lilly.EquipmentDefPresetCreator
{
    public static class EquipmentSettingsBackupManager
    {
        private static string BackupDirectory =>
            Path.Combine(GenFilePaths.ConfigFolderPath, "LillyEquipmentDefPresetCreator");

        public static List<string> GetBackupNames()
        {
            if (!Directory.Exists(BackupDirectory))
                return new List<string>();

            return Directory.GetFiles(BackupDirectory, "*.xml")
                .Select(path => Path.GetFileNameWithoutExtension(path))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static string Save(EquipmentDefPresetSettings settings, string requestedName)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            string name = SanitizeName(requestedName);
            Directory.CreateDirectory(BackupDirectory);
            string path = Path.Combine(BackupDirectory, name + ".xml");

            Scribe.saver.InitSaving(path, "SettingsBlock");
            try
            {
                EquipmentDefPresetSettings serializedSettings = settings;
                Scribe_Deep.Look(ref serializedSettings, "ModSettings", Array.Empty<object>());
            }
            finally
            {
                Scribe.saver.FinalizeSaving();
            }

            return name;
        }

        public static EquipmentDefPresetSettings Load(string name)
        {
            string safeName = SanitizeName(name);
            string path = Path.Combine(BackupDirectory, safeName + ".xml");
            if (!File.Exists(path))
                throw new FileNotFoundException("설정 백업 파일을 찾을 수 없습니다.", path);

            EquipmentDefPresetSettings loaded = null;
            Scribe.loader.InitLoading(path);
            try
            {
                Scribe_Deep.Look(ref loaded, "ModSettings", Array.Empty<object>());
            }
            finally
            {
                Scribe.loader.FinalizeLoading();
            }

            if (loaded == null)
                throw new InvalidDataException("설정 백업 파일에서 모드 설정을 읽지 못했습니다.");

            loaded.EnsureDefaults();
            return loaded;
        }

        private static string SanitizeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("설정 파일 이름이 비어 있습니다.", nameof(value));

            string sanitized = GenText.SanitizeFilename(value.Trim());
            if (string.IsNullOrWhiteSpace(sanitized) || sanitized == "." || sanitized == "..")
                throw new ArgumentException("사용할 수 없는 설정 파일 이름입니다.", nameof(value));

            return sanitized;
        }
    }
}
