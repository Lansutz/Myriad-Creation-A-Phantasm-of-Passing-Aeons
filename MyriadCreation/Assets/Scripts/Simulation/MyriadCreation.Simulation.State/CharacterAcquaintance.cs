using System;

namespace MyriadCreation.Simulation.State
{
    /// <summary>
    /// 个人之间的“认识”事实（D217）：只记录见过面、如何认识、第一次/最后一次见面与次数。
    /// 它不携带好感/信任/恐惧，也不等于正式关系或纽带：关系可以破裂，纽带可以解除，但“此人见过彼人”仍可作为记忆保留。
    /// </summary>
    [Serializable]
    public struct CharacterAcquaintance
    {
        public int otherCharacterId;
        public int firstMetDay;
        public int lastMetDay;
        public int meetCount;
        public string source;

        public CharacterAcquaintance(int otherCharacterId, int day, string source)
        {
            this.otherCharacterId = otherCharacterId;
            firstMetDay = day > 0 ? day : 0;
            lastMetDay = day > 0 ? day : 0;
            meetCount = 1;
            this.source = source ?? string.Empty;
        }
    }
}