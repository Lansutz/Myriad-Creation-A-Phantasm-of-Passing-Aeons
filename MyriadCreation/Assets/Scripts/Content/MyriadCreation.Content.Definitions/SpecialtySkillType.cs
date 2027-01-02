namespace MyriadCreation.Content.Definitions
{
    /// <summary>
    /// D257：六项专精（<see cref="SpecialtyType"/>）之下挂接的技能树/子专长层（共 19 棵）。
    /// 专精仍是 0–100 的派生数值主层（存档与旧 JSON 数字不重排）；技能树是专精内的领域划分，
    /// 供 TRPG 选项/条件以 specialtySkill token 指定“用哪一棵树的领域做事”，数值沿用其父专精派生值，
    /// 不给每棵树另造一套平铺数值；具体节点仍由 SpecialtyPerkDef 解锁动词/战术。
    /// </summary>
    public enum SpecialtySkillType
    {
        // 社交（Social）
        ForeignAffairs = 0,
        Interpersonal = 1,
        Family = 2,
        // 阴谋（Conspiracy）
        Plotting = 3,
        Intimidation = 4,
        Manipulation = 5,
        Incitement = 6,
        // 军事（Military）
        Command = 7,
        Strategy = 8,
        Logistics = 9,
        // 管理（Management）
        Finance = 10,
        Construction = 11,
        Administration = 12,
        // 学识（Scholarship）
        Medicine = 13,
        Craft = 14,
        Philosophy = 15,
        Literature = 16,
        // 勇武（Prowess）
        Combat = 17,
        Survival = 18
    }

    public static class SpecialtySkillTypeExtensions
    {
        public static readonly SpecialtySkillType[] All = new SpecialtySkillType[19]
        {
            SpecialtySkillType.ForeignAffairs, SpecialtySkillType.Interpersonal, SpecialtySkillType.Family,
            SpecialtySkillType.Plotting, SpecialtySkillType.Intimidation, SpecialtySkillType.Manipulation, SpecialtySkillType.Incitement,
            SpecialtySkillType.Command, SpecialtySkillType.Strategy, SpecialtySkillType.Logistics,
            SpecialtySkillType.Finance, SpecialtySkillType.Construction, SpecialtySkillType.Administration,
            SpecialtySkillType.Medicine, SpecialtySkillType.Craft, SpecialtySkillType.Philosophy, SpecialtySkillType.Literature,
            SpecialtySkillType.Combat, SpecialtySkillType.Survival
        };

        public static SpecialtyType GetSpecialty(this SpecialtySkillType type)
        {
            switch (type)
            {
                case SpecialtySkillType.ForeignAffairs:
                case SpecialtySkillType.Interpersonal:
                case SpecialtySkillType.Family:
                    return SpecialtyType.Social;
                case SpecialtySkillType.Plotting:
                case SpecialtySkillType.Intimidation:
                case SpecialtySkillType.Manipulation:
                case SpecialtySkillType.Incitement:
                    return SpecialtyType.Conspiracy;
                case SpecialtySkillType.Command:
                case SpecialtySkillType.Strategy:
                case SpecialtySkillType.Logistics:
                    return SpecialtyType.Military;
                case SpecialtySkillType.Finance:
                case SpecialtySkillType.Construction:
                case SpecialtySkillType.Administration:
                    return SpecialtyType.Management;
                case SpecialtySkillType.Medicine:
                case SpecialtySkillType.Craft:
                case SpecialtySkillType.Philosophy:
                case SpecialtySkillType.Literature:
                    return SpecialtyType.Scholarship;
                case SpecialtySkillType.Combat:
                case SpecialtySkillType.Survival:
                    return SpecialtyType.Prowess;
                default:
                    return SpecialtyType.Social;
            }
        }

        public static string GetToken(this SpecialtySkillType type)
        {
            switch (type)
            {
                case SpecialtySkillType.ForeignAffairs: return "foreign_affairs";
                case SpecialtySkillType.Interpersonal: return "interpersonal";
                case SpecialtySkillType.Family: return "family";
                case SpecialtySkillType.Plotting: return "plotting";
                case SpecialtySkillType.Intimidation: return "intimidation";
                case SpecialtySkillType.Manipulation: return "manipulation";
                case SpecialtySkillType.Incitement: return "incitement";
                case SpecialtySkillType.Command: return "command";
                case SpecialtySkillType.Strategy: return "strategy";
                case SpecialtySkillType.Logistics: return "logistics";
                case SpecialtySkillType.Finance: return "finance";
                case SpecialtySkillType.Construction: return "construction";
                case SpecialtySkillType.Administration: return "administration";
                case SpecialtySkillType.Medicine: return "medicine";
                case SpecialtySkillType.Craft: return "craft";
                case SpecialtySkillType.Philosophy: return "philosophy";
                case SpecialtySkillType.Literature: return "literature";
                case SpecialtySkillType.Combat: return "combat";
                case SpecialtySkillType.Survival: return "survival";
                default: return "";
            }
        }

        public static string GetDisplayName(this SpecialtySkillType type)
        {
            switch (type)
            {
                case SpecialtySkillType.ForeignAffairs: return "外务";
                case SpecialtySkillType.Interpersonal: return "人际";
                case SpecialtySkillType.Family: return "家庭";
                case SpecialtySkillType.Plotting: return "密谋";
                case SpecialtySkillType.Intimidation: return "威吓";
                case SpecialtySkillType.Manipulation: return "操纵";
                case SpecialtySkillType.Incitement: return "煽动";
                case SpecialtySkillType.Command: return "统御";
                case SpecialtySkillType.Strategy: return "军略";
                case SpecialtySkillType.Logistics: return "后勤";
                case SpecialtySkillType.Finance: return "财政";
                case SpecialtySkillType.Construction: return "建设";
                case SpecialtySkillType.Administration: return "行政";
                case SpecialtySkillType.Medicine: return "医学";
                case SpecialtySkillType.Craft: return "技艺";
                case SpecialtySkillType.Philosophy: return "义理";
                case SpecialtySkillType.Literature: return "文学";
                case SpecialtySkillType.Combat: return "战斗";
                case SpecialtySkillType.Survival: return "生存";
                default: return type.ToString();
            }
        }

        public static string GetDescription(this SpecialtySkillType type)
        {
            switch (type)
            {
                case SpecialtySkillType.ForeignAffairs: return "国家或势力之间的正式关系";
                case SpecialtySkillType.Interpersonal: return "个人之间的非正式关系";
                case SpecialtySkillType.Family: return "家族或宗族内部事务";
                case SpecialtySkillType.Plotting: return "秘密策划并执行针对具体目标的敌对行动";
                case SpecialtySkillType.Intimidation: return "通过制造恐惧迫使具体的人服从";
                case SpecialtySkillType.Manipulation: return "隐蔽影响具体的人";
                case SpecialtySkillType.Incitement: return "鼓动群体产生行动意愿或情绪";
                case SpecialtySkillType.Command: return "对军队的直接带领和管理";
                case SpecialtySkillType.Strategy: return "对战争和战役的规划与决策";
                case SpecialtySkillType.Logistics: return "为军队提供物资和人员保障";
                case SpecialtySkillType.Finance: return "管理金钱和资源";
                case SpecialtySkillType.Construction: return "基础设施和领地的开发与建造";
                case SpecialtySkillType.Administration: return "法律和官僚体系的运作";
                case SpecialtySkillType.Medicine: return "人体健康和疾病的知识与实践";
                case SpecialtySkillType.Craft: return "物质世界的建造和制造知识";
                case SpecialtySkillType.Philosophy: return "权力合法性的叙事和论证";
                case SpecialtySkillType.Literature: return "书面表达和记录";
                case SpecialtySkillType.Combat: return "正面对抗中的个人战斗能力";
                case SpecialtySkillType.Survival: return "野外环境中的生存和行动能力";
                default: return "";
            }
        }

        public static bool TryParse(string value, out SpecialtySkillType skill)
        {
            skill = SpecialtySkillType.ForeignAffairs;
            if (string.IsNullOrWhiteSpace(value)) return false;
            string v = value.Trim().ToLowerInvariant();
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].GetToken() == v)
                {
                    skill = All[i];
                    return true;
                }
            }
            return false;
        }

        public static int CountForSpecialty(SpecialtyType specialty)
        {
            int count = 0;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].GetSpecialty() == specialty) count++;
            }
            return count;
        }
    }
}
