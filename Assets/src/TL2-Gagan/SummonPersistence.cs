using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gagan.Summons
{
    public sealed class PermanentBonusRecord
    {
        public readonly string SuitorId;
        public readonly RelationshipStage Stage;
        public readonly string Reward;
        public string Key => SuitorId + "|" + (int)Stage + "|" + Reward;
        public PermanentBonusRecord(string suitorId, RelationshipStage stage, string reward)
        { SuitorId = suitorId; Stage = stage; Reward = reward; }
    }

    // Memento: immutable snapshot; callers never receive the stored array.
    public sealed class ProfileMemento
    {
        private readonly string[] ids;
        private readonly Dictionary<string, RelationshipSnapshot> relationships;
        private readonly PermanentBonusRecord[] rewards;
        public int PermanentBonus { get; }
        public ProfileMemento(IEnumerable<string> unlocked, int bonus = 0,
            IDictionary<string, RelationshipSnapshot> relationships = null,
            IEnumerable<PermanentBonusRecord> rewards = null)
        {
            ids = new List<string>(unlocked).ToArray();
            PermanentBonus = bonus;
            this.relationships = relationships == null ? new Dictionary<string, RelationshipSnapshot>() :
                new Dictionary<string, RelationshipSnapshot>(relationships);
            this.rewards = rewards == null ? Array.Empty<PermanentBonusRecord>() :
                new List<PermanentBonusRecord>(rewards).ToArray();
        }
        public string[] UnlockedIds => (string[])ids.Clone();
        public Dictionary<string, RelationshipSnapshot> Relationships =>
            new Dictionary<string, RelationshipSnapshot>(relationships);
        public PermanentBonusRecord[] Rewards => (PermanentBonusRecord[])rewards.Clone();
    }

    // Originator owns profile changes and snapshot restoration.
    public sealed class PlayerProfile
    {
        private readonly HashSet<string> unlocked = new HashSet<string>();
        private Dictionary<string, RelationshipSnapshot> relationships = new Dictionary<string, RelationshipSnapshot>();
        private readonly Dictionary<string, PermanentBonusRecord> rewards = new Dictionary<string, PermanentBonusRecord>();
        public int PermanentBonus { get; private set; }
        public bool IsUnlocked(string id) => id != null && unlocked.Contains(id);
        public void Unlock(string id, int bonus)
        {
            if (unlocked.Add(id)) PermanentBonus += Math.Max(0, bonus);
        }
        public void StoreRelationships(Dictionary<string, RelationshipSnapshot> state)
        { relationships = new Dictionary<string, RelationshipSnapshot>(state); }
        public void RecordReward(RelationshipUnlock unlock)
        {
            if (unlock == null || unlock.Reward == null ||
                !unlock.Reward.StartsWith("Permanent bonus:", StringComparison.Ordinal)) return;
            var record = new PermanentBonusRecord(unlock.SuitorId, unlock.Stage, unlock.Reward);
            rewards[record.Key] = record;
        }
        public ProfileMemento Capture() => new ProfileMemento(unlocked, PermanentBonus, relationships, rewards.Values);
        public void Restore(ProfileMemento snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            unlocked.Clear();
            foreach (string id in snapshot.UnlockedIds) unlocked.Add(id);
            PermanentBonus = snapshot.PermanentBonus;
            relationships = snapshot.Relationships;
            rewards.Clear();
            foreach (var reward in snapshot.Rewards) rewards.Add(reward.Key, reward);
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
            public int version = 2;
            public string[] unlockedIds;
            public int permanentBonus;
            public RelationshipData[] relationships;
            public RewardData[] rewards;
        }
        [Serializable] private sealed class RelationshipData
        { public string suitorId; public int affection; public int stage; public int giftsGiven; }
        [Serializable] private sealed class RewardData
        { public string suitorId; public int stage; public string reward; }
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
            if (data == null || (data.version != 1 && data.version != 2) || data.unlockedIds == null ||
                data.permanentBonus < 0)
                throw new InvalidDataException("Invalid summon save. Existing file retained.");
            var seen = new HashSet<string>();
            foreach (string id in data.unlockedIds)
                if (!SummonFacade.IsKnownId(id) || !seen.Add(id))
                    throw new InvalidDataException("Unknown or duplicate summon ID in save.");
            var dates = new Dictionary<string, RelationshipSnapshot>();
            foreach (var date in data.relationships ?? Array.Empty<RelationshipData>())
            {
                if (date == null || string.IsNullOrEmpty(date.suitorId) || dates.ContainsKey(date.suitorId) ||
                    date.affection < 0 || date.giftsGiven < 0 || !Enum.IsDefined(typeof(RelationshipStage), date.stage))
                    throw new InvalidDataException("Invalid relationship snapshot.");
                dates.Add(date.suitorId, new RelationshipSnapshot(date.affection, (RelationshipStage)date.stage, date.giftsGiven));
            }
            var bonuses = new List<PermanentBonusRecord>();
            var bonusKeys = new HashSet<string>();
            foreach (var reward in data.rewards ?? Array.Empty<RewardData>())
            {
                if (reward == null || string.IsNullOrEmpty(reward.suitorId) ||
                    !Enum.IsDefined(typeof(RelationshipStage), reward.stage) || reward.reward == null ||
                    !reward.reward.StartsWith("Permanent bonus:", StringComparison.Ordinal))
                    throw new InvalidDataException("Invalid permanent reward record.");
                var record = new PermanentBonusRecord(reward.suitorId, (RelationshipStage)reward.stage, reward.reward);
                if (!bonusKeys.Add(record.Key)) throw new InvalidDataException("Duplicate permanent reward record.");
                bonuses.Add(record);
            }
            return new ProfileMemento(data.unlockedIds, data.permanentBonus, dates, bonuses);
        }
        internal static string Encode(ProfileMemento snapshot)
        {
            var dates = new List<RelationshipData>();
            var keys = new List<string>(snapshot.Relationships.Keys); keys.Sort(StringComparer.Ordinal);
            var relationships = snapshot.Relationships;
            foreach (string key in keys)
            {
                var state = relationships[key];
                dates.Add(new RelationshipData { suitorId = key, affection = state.Affection,
                    stage = (int)state.Stage, giftsGiven = state.GiftsGiven });
            }
            var bonuses = new List<RewardData>();
            var rewards = snapshot.Rewards;
            Array.Sort(rewards, (a, b) => string.CompareOrdinal(a.Key, b.Key));
            foreach (var reward in rewards) bonuses.Add(new RewardData {
                suitorId = reward.SuitorId, stage = (int)reward.Stage, reward = reward.Reward });
            return JsonUtility.ToJson(new SaveData { unlockedIds = snapshot.UnlockedIds,
                permanentBonus = snapshot.PermanentBonus, relationships = dates.ToArray(), rewards = bonuses.ToArray() }, true);
        }
        public void Save(ProfileMemento snapshot)
        {
            string json = Encode(snapshot);
            Decode(json);
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(directory);
            string temporary = path + ".tmp";
            try
            {
                File.WriteAllText(temporary, json);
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
