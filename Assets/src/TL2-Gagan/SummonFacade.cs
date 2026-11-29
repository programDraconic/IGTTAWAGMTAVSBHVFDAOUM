using System;
using UnityEngine;

namespace Gagan.Summons
{
    public enum UnlockResult { UnlockSucceeded, AlreadyUnlocked, InvalidSummonId, SaveFailed }
    public interface ISummonTarget
    {
        string Id { get; }
        bool IsValid { get; }
        Vector2 Position { get; }
    }
    public readonly struct AttackRequest
    {
        public readonly string SummonId;
        public readonly Vector2 Origin;
        public readonly ISummonTarget Target;
        public AttackRequest(string id, Vector2 origin, ISummonTarget target)
        { SummonId = id; Origin = origin; Target = target; }
    }
    public interface ISummonAttackService { bool TryAttack(AttackRequest request, float time); }
    public interface ISummonRunAttackService : ISummonAttackService { void ResetForRun(); }

    // Facade: teammates need these four operations rather than persistence/model details.
    public sealed class SummonFacade
    {
        private readonly PlayerProfile profile = new PlayerProfile();
        private readonly ISummonSaveRepository saves;
        private readonly ISummonAttackService attacks;
        public Summon ActiveSummon { get; private set; }
        public string LoadError { get; private set; }
        private float elapsed;
        public SummonFacade(ISummonSaveRepository saves, ISummonAttackService attacks = null)
        {
            this.saves = saves ?? throw new ArgumentNullException(nameof(saves));
            this.attacks = attacks;
            try { profile.Restore(saves.Load()); }
            catch (Exception ex) { LoadError = ex.Message; }
        }
        public static bool IsKnownId(string id) =>
            id == "orbiting" || id == "hunting" || id == "totem" || id == "revenge";
        public ProfileMemento CaptureProfile() => profile.Capture();
        public bool IsUnlocked(string id) => profile.IsUnlocked(id);
        public PermanentBonusRecord[] GetPermanentBonuses() => profile.Capture().Rewards;
        public void RestoreDatingProgress(DatingController controller)
        {
            var state = profile.Capture().Relationships;
            if (controller != null && state.Count > 0) controller.RestoreState(state);
        }
        public bool SaveDatingProgress(DatingController controller, RelationshipUnlock reward = null,
            string summonId = null)
        {
            if (controller == null || LoadError != null || (summonId != null && !IsKnownId(summonId))) return false;
            if (reward != null && (string.IsNullOrEmpty(reward.SuitorId) ||
                string.IsNullOrEmpty(reward.Reward) || !Enum.IsDefined(typeof(RelationshipStage), reward.Stage))) return false;
            ProfileMemento before = profile.Capture();
            profile.StoreRelationships(controller.CaptureState());
            profile.RecordReward(reward);
            if (summonId != null) profile.Unlock(summonId, 0);
            ProfileMemento after = profile.Capture();
            if (SaveRepository.Encode(before) == SaveRepository.Encode(after)) return true;
            try { saves.Save(after); return true; }
            catch { profile.Restore(before); return false; }
        }
        public bool ResetProfile()
        {
            var empty = new ProfileMemento(Array.Empty<string>());
            try { saves.Save(empty); }
            catch { return false; }
            profile.Restore(empty); LoadError = null; EndRun(); return true;
        }
        public UnlockResult UnlockSummon(string id)
        {
            if (!IsKnownId(id)) return UnlockResult.InvalidSummonId;
            if (LoadError != null) return UnlockResult.SaveFailed;
            if (profile.IsUnlocked(id)) return UnlockResult.AlreadyUnlocked;
            ProfileMemento before = profile.Capture();
            profile.Unlock(id, 0); // No invented permanent bonus in current definitions.
            try { saves.Save(profile.Capture()); return UnlockResult.UnlockSucceeded; }
            catch { profile.Restore(before); return UnlockResult.SaveFailed; }
        }
        public bool InitializeRun(string selectedId, Vector2 playerPosition)
        {
            EndRun();
            if (!profile.IsUnlocked(selectedId)) return false;
            switch (selectedId)
            {
                case "orbiting": ActiveSummon = new OrbitingSummon(); break;
                case "hunting": ActiveSummon = new HuntingSummon(); break;
                case "totem": ActiveSummon = new TotemSummon(); break;
                case "revenge": ActiveSummon = new RevengeSummon(); break;
                default: return false;
            }
            ActiveSummon.Activate();
            (attacks as ISummonRunAttackService)?.ResetForRun();
            ActiveSummon.UpdateBehavior(new SummonContext(playerPosition));
            elapsed = 0f;
            return true;
        }
        public bool UpdateSummons(Vector2 playerPosition, ISummonTarget target,
            bool revengeTriggered, float deltaTime)
        {
            if (ActiveSummon == null || !ActiveSummon.Active ||
                deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return false;
            elapsed += deltaTime;
            bool valid = target != null && target.IsValid;
            ActiveSummon.UpdateBehavior(new SummonContext(playerPosition,
                valid ? target.Id : null, revengeTriggered, deltaTime,
                valid ? (Vector2?)target.Position : null));
            if (!valid || !target.IsValid || attacks == null) return false;
            if (ActiveSummon.SummonId == "revenge" && !revengeTriggered) return false;
            // Adapter validates target again immediately before consuming ammo/damage.
            return attacks.TryAttack(new AttackRequest(ActiveSummon.SummonId,
                ActiveSummon.Position, target), elapsed);
        }
        public void EndRun()
        {
            ActiveSummon?.Deactivate();
            ActiveSummon = null;
            elapsed = 0f;
        }
    }
}
