using System;
using System.IO;
using UnityEngine;
using WarOfChampions.Core.Army;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-12: Liest und schreibt den Spielstand als kleine JSON-Datei auf dem Gerät.
    /// Sicher gegen Abstürze: Vor jedem Schreiben wird der letzte Stand als Sicherung behalten.
    /// Beim Laden wird eine kaputte, leere, zu große oder fremde Datei übersprungen, dann die Sicherung
    /// versucht. Geht beides nicht, kommt null zurück (das Spiel nimmt dann die Startarmee). Nie eine Ausnahme.
    /// </summary>
    public sealed class SaveStore
    {
        public const long MaxFileBytes = 1024 * 1024;
        public const string FileName = "spielstand.json";

        private readonly string directory;

        public SaveStore(string directory)
        {
            this.directory = directory;
        }

        public string MainPath => Path.Combine(directory, FileName);
        public string BackupPath => MainPath + ".bak";
        private string TempPath => MainPath + ".tmp";

        /// <summary>Woher der zuletzt geladene Stand kam (für Tests und Hinweise).</summary>
        public enum Source { None, Main, Backup }

        public bool Save(SaveData data)
        {
            if (data == null) return false;
            try
            {
                Directory.CreateDirectory(directory);
                var json = JsonUtility.ToJson(data);
                File.WriteAllText(TempPath, json);
                // Erst prüfen, dass die neue Datei lesbar ist, dann den alten Stand als Sicherung behalten.
                if (TryRead(TempPath) == null) return false;
                if (File.Exists(MainPath) && TryRead(MainPath) != null) File.Copy(MainPath, BackupPath, true);
                File.Copy(TempPath, MainPath, true);
                File.Delete(TempPath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveStore] Speichern fehlgeschlagen: {e.Message}");
                return false;
            }
        }

        public SaveData Load(out Source source)
        {
            var data = TryRead(MainPath);
            if (data != null) { source = Source.Main; return data; }
            data = TryRead(BackupPath);
            if (data != null)
            {
                Debug.LogWarning("[SaveStore] Spielstand war kaputt, Sicherung geladen.");
                source = Source.Backup;
                return data;
            }
            source = Source.None;
            return null;
        }

        private static SaveData TryRead(string path)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists || info.Length == 0 || info.Length > MaxFileBytes) return null;
                var json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json) || json.TrimStart()[0] != '{') return null;
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.units == null || data.version < 1 || data.version > SaveData.CurrentVersion) return null;
                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
