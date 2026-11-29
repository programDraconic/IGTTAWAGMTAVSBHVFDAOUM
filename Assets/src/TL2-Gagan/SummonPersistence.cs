using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gagan.Summons
{
    // Memento: immutable snapshot; callers never receive the stored array.
    public sealed class ProfileMemento
    {
        private readonly string[] ids;
        public int PermanentBonus { get; }
        public ProfileMemento(IEnumerable<string> unlocked, int bonus = 0)
        {
            ids = new List<string>(unlocked).ToArray();
            PermanentBonus = bonus;
        }
        public string[] UnlockedIds => (string[])ids.Clone();
    }

    // Originator owns profile changes and snapshot restoration.
    public sealed class PlayerProfile
    {
        private readonly HashSet<string> unlocked = new HashSet<string>();
        public int PermanentBonus { get; private set; }
        public bool IsUnlocked(string id) => id != null && unlocked.Contains(id);
        public void Unlock(string id, int bonus)
        {
            if (unlocked.Add(id)) PermanentBonus += Math.Max(0, bonus);
        }
        public ProfileMemento Capture() => new ProfileMemento(unlocked, PermanentBonus);
        public void Restore(ProfileMemento snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            unlocked.Clear();
            foreach (string id in snapshot.UnlockedIds) unlocked.Add(id);
            PermanentBonus = snapshot.PermanentBonus;
        }
    }

    public interface ISummonSaveRepository
    {
        ProfileMemento Load();
        void Save(ProfileMemento snapshot);
    }

    // Caretaker stores snapshots, not live PlayerProfile references.
    public sealed class SaveRepository : ISummonSaveRepository
    {
        [Serializable] private sealed class SaveData
        {
            public int version = 1;
            public string[] unlockedIds;
            public int permanentBonus;
        }
        private readonly string path;
        public SaveRepository(string path) { this.path = path; }
        public ProfileMemento Load()
        {
            if (!File.Exists(path)) return new ProfileMemento(Array.Empty<string>());
            return Decode(File.ReadAllText(path));
        }
        internal static ProfileMemento Decode(string json)
        {
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null || data.version != 1 || data.unlockedIds == null ||
                data.permanentBonus < 0)
                throw new InvalidDataException("Invalid summon save. Existing file retained.");
            var seen = new HashSet<string>();
            foreach (string id in data.unlockedIds)
                if (!SummonFacade.IsKnownId(id) || !seen.Add(id))
                    throw new InvalidDataException("Unknown or duplicate summon ID in save.");
            return new ProfileMemento(data.unlockedIds, data.permanentBonus);
        }
        internal static string Encode(ProfileMemento snapshot) => JsonUtility.ToJson(new SaveData {
            unlockedIds = snapshot.UnlockedIds, permanentBonus = snapshot.PermanentBonus
        }, true);
        public void Save(ProfileMemento snapshot)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(directory);
            string temporary = path + ".tmp";
            try
            {
                File.WriteAllText(temporary, Encode(snapshot));
                // Atomic replacement retains the old file if replacement fails.
                if (File.Exists(path))
                {
                    // Save the old data before touching the primary file. Passing
                    // a reused backup path to Mono's Replace can fail on Windows.
                    File.Copy(path, path + ".bak", true);
                    for (int attempt = 0; ; attempt++)
                    {
                        try { File.Replace(temporary, path, null, true); break; }
                        catch (IOException) when (attempt < 3)
                        { System.Threading.Thread.Sleep(10 * (attempt + 1)); }
                    }
                }
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }

    // Unity maps PlayerPrefs to browser IndexedDB in Web builds.
    public sealed class PlayerPrefsSaveRepository : ISummonSaveRepository
    {
        private readonly string key;
        public PlayerPrefsSaveRepository(string key) { this.key = key; }
        public ProfileMemento Load() => PlayerPrefs.HasKey(key)
            ? SaveRepository.Decode(PlayerPrefs.GetString(key))
            : new ProfileMemento(Array.Empty<string>());
        public void Save(ProfileMemento snapshot)
        {
            bool existed = PlayerPrefs.HasKey(key);
            string previous = PlayerPrefs.GetString(key);
            string json = SaveRepository.Encode(snapshot);
            // Check the complete payload before touching the stored value.
            SaveRepository.Decode(json);
            try { PlayerPrefs.SetString(key, json); PlayerPrefs.Save(); }
            catch
            {
                if (existed) PlayerPrefs.SetString(key, previous);
                else PlayerPrefs.DeleteKey(key);
                throw;
            }
        }
    }
}
