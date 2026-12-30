using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.State
{
    /// <summary>多国组织（议会/同盟组织等）中的成员政权记录。</summary>
    [Serializable]
    public class DiplomaticOrganizationMember
    {
        public int realmId = -1;
        public int joinedDay = -1;
        /// <summary>组织内角色键（由调用方约定，例如 member/chair/observer），通用系统不限定词表。</summary>
        public string roleKey = "";
        public bool isActive = true;
    }

    /// <summary>独立于双边外交关系的多国组织模型；不附带任何现实专名，kindKey/nameKey 由内容层或调用方提供。</summary>
    [Serializable]
    public class DiplomaticOrganization
    {
        public int organizationId;
        public string kindKey = "";
        public string nameKey = "";
        public int founderRealmId = -1;
        public int leaderRealmId = -1;
        public int foundedDay = -1;
        public bool isActive = true;
        public List<DiplomaticOrganizationMember> members = new List<DiplomaticOrganizationMember>();
    }
}
