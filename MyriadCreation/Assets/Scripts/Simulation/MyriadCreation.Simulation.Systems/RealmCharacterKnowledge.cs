using System.Collections.Generic;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.WorldState;

namespace MyriadCreation.Simulation.Systems
{
    /// <summary>
    /// 政权人物知识的“头衔挂接”策略（D217）。
    /// 政权不是靠“王宫里有人就全知道”来维护人物名单，而是只把君主、配偶、在任官职与行政区划头衔持有者挂接到政权知识；
    /// 普通宫廷侍从/地方显贵只存在于个人认识（CharacterAcquaintance）中，除非通过官职/头衔、传闻、事件或外交通道得知。
    /// </summary>
    public static class RealmCharacterKnowledge
    {
        public const string SourceMonarch = "title:monarch";
        public const string SourceConsort = "title:consort";
        public const string SourceOffice = "title:office";
        public const string SourceAdmin = "title:admin";

        public static string PrimaryTitleKey(RealmData realm)
        {
            if (realm == null) return string.Empty;
            return string.IsNullOrEmpty(realm.primaryTitleKey)
                ? "realm_" + realm.realmId + "_primary"
                : realm.primaryTitleKey;
        }

        public static string OfficeTitleKey(RealmData realm, int slot)
        {
            return "realm_" + (realm != null ? realm.realmId : -1) + "_office_" + slot;
        }

        public static string AdminTitleKey(RealmData realm, AdminDivision division)
        {
            if (division == null) return string.Empty;
            if (!string.IsNullOrEmpty(division.titleId)) return division.titleId;
            return "realm_" + (realm != null ? realm.realmId : -1) + "_division_" + division.divisionId;
        }

        public static bool LinkMonarch(RealmData realm, CharacterData character, int day)
        {
            if (realm == null || character == null) return false;
            CharacterKnowledgeRegistry.Learn(realm.realmId, character, day, SourceMonarch, PrimaryTitleKey(realm));
            return true;
        }

        public static bool LinkConsort(RealmData realm, CharacterData character, int day)
        {
            if (realm == null || character == null) return false;
            string consortTitle = "realm_" + realm.realmId + "_consort";
            CharacterKnowledgeRegistry.Learn(realm.realmId, character, day, SourceConsort, consortTitle);
            return true;
        }

        public static bool LinkOffice(RealmData realm, CharacterData character, int slot, int day)
        {
            if (realm == null || character == null) return false;
            CharacterKnowledgeRegistry.Learn(realm.realmId, character, day, SourceOffice, OfficeTitleKey(realm, slot));
            return true;
        }

        public static bool LinkAdminDivision(RealmData realm, AdminDivision division, CharacterData character, int day)
        {
            if (realm == null || division == null || character == null) return false;
            CharacterKnowledgeRegistry.Learn(realm.realmId, character, day, SourceAdmin, AdminTitleKey(realm, division));
            return true;
        }

        /// <summary>
        /// 从政权的当前结构重建“应挂接”的条目：君主、君主配偶、在任官职、行政区划持有者。
        /// 只增补/刷新这些头衔挂接项，不会删除传闻/事件/外交等其它渠道已获得的政权知识。
        /// </summary>
        public static int SyncRealm(RealmData realm, CharacterManager characters, int day)
        {
            if (realm == null || characters == null) return 0;
            int linked = 0;
            CharacterData monarch = characters.GetCharacter(realm.monarchId);
            if (monarch != null && monarch.isAlive)
            {
                if (LinkMonarch(realm, monarch, day)) linked++;
                CharacterData consort = monarch.spouseId > 0 ? characters.GetCharacter(monarch.spouseId) : null;
                if (consort != null && consort.isAlive && LinkConsort(realm, consort, day)) linked++;
            }
            if (realm.officeHolders != null)
            {
                foreach (KeyValuePair<int, int> holder in realm.officeHolders)
                {
                    CharacterData character = characters.GetCharacter(holder.Value);
                    if (character != null && character.isAlive && LinkOffice(realm, character, holder.Key, day)) linked++;
                }
            }
            if (realm.adminDivisions != null)
            {
                for (int i = 0; i < realm.adminDivisions.Count; i++)
                {
                    AdminDivision division = realm.adminDivisions[i];
                    if (division == null || division.holderCharacterId <= 0) continue;
                    CharacterData character = characters.GetCharacter(division.holderCharacterId);
                    if (character != null && character.isAlive && LinkAdminDivision(realm, division, character, day)) linked++;
                }
            }
            return linked;
        }

        public static int SyncAll(Dictionary<int, RealmData> realms, CharacterManager characters, int day)
        {
            if (realms == null || characters == null) return 0;
            int linked = 0;
            foreach (RealmData realm in realms.Values)
            {
                linked += SyncRealm(realm, characters, day);
            }
            return linked;
        }
    }
}