using System;
using System.Collections.Generic;
using MyriadCreation.Simulation.State;

namespace MyriadCreation.Simulation.Systems
{
    /// <summary>
    /// 多国组织注册表：支持成员加入/退出、组织解散、按政权查询组织，
    /// 并为事件系统提供组织成员事实与目标枚举。所有键均为通用字符串，不含现实专名。
    /// </summary>
    public class DiplomaticOrganizationManager
    {
        private readonly Dictionary<int, DiplomaticOrganization> _organizations = new Dictionary<int, DiplomaticOrganization>();
        private int _nextOrganizationId = 1;

        public int Count => _organizations.Count;

        public event Action<DiplomaticOrganization> OrganizationCreated;
        public event Action<DiplomaticOrganization> OrganizationDissolved;

        public DiplomaticOrganization CreateOrganization(string kindKey, string nameKey, int founderRealmId,
            int leaderRealmId, int day, int organizationId = 0)
        {
            if (founderRealmId < 0) return null;
            int id = organizationId > 0 ? organizationId : _nextOrganizationId;
            if (_organizations.ContainsKey(id)) return null;
            if (id >= _nextOrganizationId) _nextOrganizationId = id + 1;
            var organization = new DiplomaticOrganization
            {
                organizationId = id,
                kindKey = kindKey ?? string.Empty,
                nameKey = nameKey ?? string.Empty,
                founderRealmId = founderRealmId,
                leaderRealmId = leaderRealmId >= 0 ? leaderRealmId : founderRealmId,
                foundedDay = day,
                isActive = true
            };
            organization.members.Add(new DiplomaticOrganizationMember
            {
                realmId = founderRealmId,
                joinedDay = day,
                roleKey = "member",
                isActive = true
            });
            _organizations[id] = organization;
            OrganizationCreated?.Invoke(organization);
            return organization;
        }

        public bool TryGetOrganization(int organizationId, out DiplomaticOrganization organization)
        {
            return _organizations.TryGetValue(organizationId, out organization);
        }

        public DiplomaticOrganization GetOrganization(int organizationId)
        {
            _organizations.TryGetValue(organizationId, out var value);
            return value;
        }

        public bool AddMember(int organizationId, int realmId, int day, string roleKey = "member")
        {
            if (realmId < 0 || !_organizations.TryGetValue(organizationId, out var organization)
                || organization == null || !organization.isActive) return false;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.realmId == realmId)
                {
                    member.isActive = true;
                    if (!string.IsNullOrEmpty(roleKey)) member.roleKey = roleKey;
                    return true;
                }
            }
            organization.members.Add(new DiplomaticOrganizationMember
            {
                realmId = realmId,
                joinedDay = day,
                roleKey = roleKey ?? "member",
                isActive = true
            });
            return true;
        }

        public bool RemoveMember(int organizationId, int realmId)
        {
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null) return false;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.realmId == realmId && member.isActive)
                {
                    member.isActive = false;
                    return true;
                }
            }
            return false;
        }

        public bool DissolveOrganization(int organizationId)
        {
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return false;
            organization.isActive = false;
            OrganizationDissolved?.Invoke(organization);
            return true;
        }

        public bool IsMember(int organizationId, int realmId)
        {
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return false;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.isActive && member.realmId == realmId) return true;
            }
            return false;
        }

        public List<DiplomaticOrganization> GetOrganizationsOfRealm(int realmId, bool includeInactive = false)
        {
            var result = new List<DiplomaticOrganization>();
            foreach (var pair in _organizations)
            {
                var organization = pair.Value;
                if (organization == null) continue;
                if (!organization.isActive && !includeInactive) continue;
                if (IsMemberIn(organization, realmId)) result.Add(organization);
            }
            result.Sort((a, b) => a.organizationId.CompareTo(b.organizationId));
            return result;
        }

        public HashSet<int> GetOrganizationIdsOfRealm(int realmId)
        {
            var result = new HashSet<int>();
            foreach (var organization in GetOrganizationsOfRealm(realmId)) result.Add(organization.organizationId);
            return result;
        }

        public bool HasSharedOrganization(int realmA, int realmB)
        {
            if (realmA < 0 || realmB < 0 || realmA == realmB) return false;
            foreach (var pair in _organizations)
            {
                var organization = pair.Value;
                if (organization == null || !organization.isActive) continue;
                if (IsMemberIn(organization, realmA) && IsMemberIn(organization, realmB)) return true;
            }
            return false;
        }

        public List<int> GetSharedOrganizationIds(int realmA, int realmB)
        {
            var result = new List<int>();
            if (realmA < 0 || realmB < 0 || realmA == realmB) return result;
            foreach (var pair in _organizations)
            {
                var organization = pair.Value;
                if (organization == null || !organization.isActive) continue;
                if (IsMemberIn(organization, realmA) && IsMemberIn(organization, realmB))
                {
                    result.Add(organization.organizationId);
                }
            }
            result.Sort();
            return result;
        }

        public bool SetMemberRole(int organizationId, int realmId, string roleKey)
        {
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return false;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.isActive && member.realmId == realmId)
                {
                    member.roleKey = roleKey ?? string.Empty;
                    return true;
                }
            }
            return false;
        }

        public string GetMemberRole(int organizationId, int realmId)
        {
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return string.Empty;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.isActive && member.realmId == realmId)
                    return member.roleKey ?? string.Empty;
            }
            return string.Empty;
        }

        public List<int> GetMemberRealmIdsByRole(int organizationId, string roleKey)
        {
            var result = new List<int>();
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return result;
            string key = (roleKey ?? string.Empty).Trim();
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member == null || !member.isActive || member.realmId < 0) continue;
                string memberRole = (member.roleKey ?? string.Empty).Trim();
                if (!string.Equals(memberRole, key, StringComparison.OrdinalIgnoreCase)) continue;
                if (!result.Contains(member.realmId)) result.Add(member.realmId);
            }
            result.Sort();
            return result;
        }

        public bool SetMemberVotingWeight(int organizationId, int realmId, float weight)
        {
            if (float.IsNaN(weight) || float.IsInfinity(weight) || weight < 0f) return false;
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return false;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.isActive && member.realmId == realmId)
                {
                    member.votingWeight = weight;
                    return true;
                }
            }
            return false;
        }

        public float GetMemberVotingWeight(int organizationId, int realmId)
        {
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return 0f;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.isActive && member.realmId == realmId) return member.votingWeight;
            }
            return 0f;
        }

        public float GetTotalVotingWeight(int organizationId)
        {
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return 0f;
            float total = 0f;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.isActive && member.votingWeight > 0f && !float.IsNaN(member.votingWeight)
                    && !float.IsInfinity(member.votingWeight)) total += member.votingWeight;
            }
            return total;
        }

        public OrganizationVoteResult TallyMotion(int organizationId, HashSet<int> supportRealmIds,
            HashSet<int> opposeRealmIds)
        {
            var result = new OrganizationVoteResult { organizationId = organizationId };
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return result;
            HashSet<int> counted = new HashSet<int>();
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member == null || !member.isActive || member.realmId < 0 || !counted.Add(member.realmId)) continue;
                float weight = member.votingWeight > 0f && !float.IsNaN(member.votingWeight)
                    && !float.IsInfinity(member.votingWeight) ? member.votingWeight : 0f;
                result.totalWeight += weight;
                if (supportRealmIds != null && supportRealmIds.Contains(member.realmId))
                {
                    result.supportWeight += weight;
                    result.supportMembers++;
                }
                else if (opposeRealmIds != null && opposeRealmIds.Contains(member.realmId))
                {
                    result.opposeWeight += weight;
                    result.opposeMembers++;
                }
                else
                {
                    result.abstainWeight += weight;
                    result.abstainMembers++;
                }
            }
            result.passed = result.supportWeight > 0f && result.supportWeight > result.opposeWeight;
            return result;
        }

        public bool SetLeaderRealm(int organizationId, int newLeaderRealmId)
        {
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive || newLeaderRealmId < 0) return false;
            if (!IsMemberIn(organization, newLeaderRealmId)) return false;
            organization.leaderRealmId = newLeaderRealmId;
            return true;
        }

        public int GetLeaderRealm(int organizationId)
        {
            return _organizations.TryGetValue(organizationId, out var organization) && organization != null && organization.isActive
                ? organization.leaderRealmId : -1;
        }

        public List<int> GetMemberRealmIds(int organizationId)
        {
            var result = new List<int>();
            if (!_organizations.TryGetValue(organizationId, out var organization) || organization == null
                || !organization.isActive) return result;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.isActive && member.realmId >= 0 && !result.Contains(member.realmId))
                {
                    result.Add(member.realmId);
                }
            }
            result.Sort();
            return result;
        }

        public List<DiplomaticOrganization> Capture()
        {
            var result = new List<DiplomaticOrganization>();
            foreach (var pair in _organizations)
            {
                var source = pair.Value;
                if (source == null) continue;
                result.Add(Clone(source));
            }
            result.Sort((a, b) => a.organizationId.CompareTo(b.organizationId));
            return result;
        }

        public void Restore(List<DiplomaticOrganization> organizations)
        {
            Clear();
            if (organizations == null) return;
            int maxId = 0;
            for (int i = 0; i < organizations.Count; i++)
            {
                var source = organizations[i];
                if (source == null || source.organizationId <= 0 || _organizations.ContainsKey(source.organizationId)) continue;
                _organizations[source.organizationId] = Clone(source);
                if (source.organizationId > maxId) maxId = source.organizationId;
            }
            _nextOrganizationId = maxId + 1;
        }

        public void Clear()
        {
            _organizations.Clear();
            _nextOrganizationId = 1;
        }

        private static bool IsMemberIn(DiplomaticOrganization organization, int realmId)
        {
            if (organization == null || organization.members == null) return false;
            for (int i = 0; i < organization.members.Count; i++)
            {
                var member = organization.members[i];
                if (member != null && member.isActive && member.realmId == realmId) return true;
            }
            return false;
        }

        private static DiplomaticOrganization Clone(DiplomaticOrganization source)
        {
            var copy = new DiplomaticOrganization
            {
                organizationId = source.organizationId,
                kindKey = source.kindKey ?? string.Empty,
                nameKey = source.nameKey ?? string.Empty,
                founderRealmId = source.founderRealmId,
                leaderRealmId = source.leaderRealmId,
                foundedDay = source.foundedDay,
                isActive = source.isActive,
                members = new List<DiplomaticOrganizationMember>()
            };
            if (source.members != null)
            {
                for (int i = 0; i < source.members.Count; i++)
                {
                    var member = source.members[i];
                    if (member == null) continue;
                    copy.members.Add(new DiplomaticOrganizationMember
                    {
                        realmId = member.realmId,
                        joinedDay = member.joinedDay,
                        roleKey = member.roleKey ?? string.Empty,
                        votingWeight = member.votingWeight,
                        isActive = member.isActive
                    });
                }
            }
            return copy;
        }
    }
}
