using System.Collections.Generic;

namespace MyriadCreation.Simulation.State
{
    public class DiplomaticRelation
    {
        public float relation;
        public bool isAtWar;
    }

    public class CharacterData
    {
        public int characterId;
        public string fullName = string.Empty;
        public int realmId = -1;
        public int currentSettlementAnchorId = -1;
        public int spouseId = -1;
        public bool isAlive = true;
        public MyriadCreation.Content.Definitions.BasicAbilities basicAbilities = new MyriadCreation.Content.Definitions.BasicAbilities();
        public float[] specialtyExperience = new float[6];
        public List<string> unlockedPerks = new List<string>();

        public float GetSpecialtyExperience(MyriadCreation.Content.Definitions.SpecialtyType specialty)
        {
            int index = (int)specialty;
            return specialtyExperience != null && index >= 0 && index < specialtyExperience.Length ? specialtyExperience[index] : 0f;
        }
        public float prowess = 50f;
        public float social = 50f;
        public float military = 50f;
        public float management = 50f;
        public float conspiracy = 50f;
        public float scholarship = 50f;
        public float charm = 50f;
        public float learningMod;
        public float notoriety;
        public float stress;
        public float prestige;
        public float gold;
        public Dictionary<string, float> skills = new Dictionary<string, float>();
        public Dictionary<int, CharacterAcquaintance> acquaintances = new Dictionary<int, CharacterAcquaintance>();
        public Dictionary<int, bool> relations = new Dictionary<int, bool>();

        public void GetEffectiveStats(out float prowess, out float social, out float military,
            out float management, out float conspiracy, out float scholarship, out float charm)
        {
            prowess = this.prowess;
            social = this.social;
            military = this.military;
            management = this.management;
            conspiracy = this.conspiracy;
            scholarship = this.scholarship + learningMod;
            charm = this.charm;
        }

        public float CalculateOverallAbility()
        {
            GetEffectiveStats(out float prowess, out float social, out float military,
                out float management, out float conspiracy, out float scholarship, out _);
            return (prowess + social + military + management + conspiracy + scholarship) / 6f;
        }

        public float CalculateRuleAbility()
        {
            GetEffectiveStats(out _, out float social, out _, out float management,
                out float conspiracy, out float scholarship, out _);
            return management * 0.4f + social * 0.3f + conspiracy * 0.2f + scholarship * 0.1f;
        }

        public float CalculateCommandAbility()
        {
            GetEffectiveStats(out float prowess, out _, out float military, out _,
                out float conspiracy, out float scholarship, out _);
            return military * 0.6f + prowess * 0.2f + conspiracy * 0.1f + scholarship * 0.1f;
        }

        public void ModifyNotoriety(float delta)
        {
            notoriety += delta;
            if (notoriety < 0f) notoriety = 0f;
        }

        public void EnsureAcquaintance(int otherId, int day, string source)
        {
            if (otherId <= 0 || otherId == characterId) return;
            int normalizedDay = day > 0 ? day : 0;
            string normalizedSource = source ?? string.Empty;
            if (acquaintances.TryGetValue(otherId, out CharacterAcquaintance existing))
            {
                existing.meetCount = existing.meetCount > 0 ? existing.meetCount + 1 : 1;
                if (normalizedDay > existing.lastMetDay) existing.lastMetDay = normalizedDay;
                if (existing.firstMetDay <= 0 && normalizedDay > 0) existing.firstMetDay = normalizedDay;
                if (!string.IsNullOrEmpty(normalizedSource)) existing.source = normalizedSource;
                acquaintances[otherId] = existing;
                return;
            }
            acquaintances[otherId] = new CharacterAcquaintance(otherId, normalizedDay, normalizedSource);
        }

        public bool KnowsCharacter(int otherId)
        {
            if (otherId <= 0 || otherId == characterId) return false;
            return acquaintances.ContainsKey(otherId) || relations.ContainsKey(otherId);
        }
    }

    public class AdminDivision
    {
        public int divisionId;
        public int realmId;
        public string titleId = string.Empty;
        public int holderCharacterId = -1;
    }

    public class RealmData
    {
        public int realmId;
        public int monarchId = -1;
        public string primaryTitleKey = string.Empty;
        public Dictionary<int, int> officeHolders = new Dictionary<int, int>();
        public List<AdminDivision> adminDivisions = new List<AdminDivision>();
    }

}

namespace MyriadCreation.Core.Data
{
    public class TileData
    {
        public bool exists = true;
        public int ownerRealmId = -1;
    }
}

namespace MyriadCreation.Simulation.WorldState
{
    public class CharacterManager
    {
        private readonly Dictionary<int, MyriadCreation.Simulation.State.CharacterData> _characters =
            new Dictionary<int, MyriadCreation.Simulation.State.CharacterData>();

        public void Add(MyriadCreation.Simulation.State.CharacterData character)
        {
            _characters[character.characterId] = character;
        }

        public MyriadCreation.Simulation.State.CharacterData GetCharacter(int characterId)
        {
            _characters.TryGetValue(characterId, out var character);
            return character;
        }
    }

    public class GameWorld
    {
        public int randomSeed = 42;
        public int currentDay = 1;
        public CharacterManager Characters = new CharacterManager();
    }
}

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>v44 只测试检定记录映射，不需要真实的 Plan 生命周期与存档依赖。</summary>
    public sealed class Plan
    {
        public string lastCheckId = string.Empty;
        public string lastCheckBand = string.Empty;
        public int lastCheckTotal;
        public int lastCheckTarget;
        public float lastCheckSuccessProbability;
        public string lastContestWinnerId = string.Empty;
        public int lastContestRounds;
        public float lastContestWinProbability;
        public string lastChoiceId = string.Empty;
        public string lastChoiceOptionId = string.Empty;
        public string lastChoiceResultCode = string.Empty;
    }
}