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
        /// <summary>组织内表决权重（默认 1；由管理器校验非负有限值）。</summary>
        public float votingWeight = 1f;
        public bool isActive = true;
    }

    /// <summary>组织动议表决核算结果（简单多数：赞成票权重大于反对票权重且大于 0 即通过；弃权不计入分母，平票不通过）。</summary>
    [Serializable]
    public class OrganizationVoteResult
    {
        public int organizationId = -1;
        public float supportWeight;
        public float opposeWeight;
        public float abstainWeight;
        public float totalWeight;
        public int supportMembers;
        public int opposeMembers;
        public int abstainMembers;
        public bool passed;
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
