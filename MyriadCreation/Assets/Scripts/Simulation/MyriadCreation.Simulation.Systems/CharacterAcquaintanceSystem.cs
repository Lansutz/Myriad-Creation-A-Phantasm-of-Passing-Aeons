using System.Collections.Generic;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.WorldState;

namespace MyriadCreation.Simulation.Systems
{
    /// <summary>
    /// 个人“认识的人”注册与见面写入（D217）。与 CharacterRelation / CharacterBond 明确分开：
    /// 关系/纽带是绑定结构，认识只是“此人见过彼人”的双向记忆，不自动产生好感或义务。
    /// </summary>
    public static class CharacterAcquaintanceSystem
    {
        public static bool Meet(CharacterData a, CharacterData b, int day, string source)
        {
            if (a == null || b == null || a.characterId == b.characterId)
            {
                return false;
            }
            if (!a.isAlive || !b.isAlive)
            {
                return false;
            }
            a.EnsureAcquaintance(b.characterId, day, source);
            b.EnsureAcquaintance(a.characterId, day, source);
            return true;
        }

        public static bool Meet(CharacterManager manager, int characterAId, int characterBId, int day, string source)
        {
            if (manager == null || characterAId == characterBId)
            {
                return false;
            }
            CharacterData a = manager.GetCharacter(characterAId);
            CharacterData b = manager.GetCharacter(characterBId);
            return Meet(a, b, day, source);
        }

        public static bool Knows(CharacterData observer, int otherCharacterId)
        {
            return observer != null && observer.KnowsCharacter(otherCharacterId);
        }

        public static bool Knows(CharacterManager manager, int observerCharacterId, int otherCharacterId)
        {
            if (manager == null || observerCharacterId == otherCharacterId)
            {
                return false;
            }
            return Knows(manager.GetCharacter(observerCharacterId), otherCharacterId);
        }

        /// <summary>
        /// 让一国之主与其配偶、在任官职持有者、行政区划持有者互相“认识”。
        /// 这里只写个人认识，不把记入政权人物知识；政权知识仍须由具体头衔/官职挂接（RealmCharacterKnowledge）。
        /// </summary>
        public static int MeetCourt(CharacterManager manager, RealmData realm, int day, string source = "court")
        {
            if (manager == null || realm == null)
            {
                return 0;
            }
            CharacterData ruler = manager.GetCharacter(realm.monarchId);
            if (ruler == null || !ruler.isAlive)
            {
                return 0;
            }
            int met = 0;
            if (realm.monarchId >= 0 && ruler.spouseId > 0 && Meet(manager, realm.monarchId, ruler.spouseId, day, source))
            {
                met++;
            }
            if (realm.officeHolders != null)
            {
                foreach (KeyValuePair<int, int> holder in realm.officeHolders)
                {
                    if (holder.Value > 0 && Meet(manager, realm.monarchId, holder.Value, day, source))
                    {
                        met++;
                    }
                }
            }
            if (realm.adminDivisions != null)
            {
                for (int i = 0; i < realm.adminDivisions.Count; i++)
                {
                    AdminDivision division = realm.adminDivisions[i];
                    if (division != null && division.holderCharacterId > 0
                        && Meet(manager, realm.monarchId, division.holderCharacterId, day, source))
                    {
                        met++;
                    }
                }
            }
            return met;
        }
    }
}