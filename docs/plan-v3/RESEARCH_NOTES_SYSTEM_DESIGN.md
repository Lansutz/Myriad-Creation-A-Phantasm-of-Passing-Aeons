# 系统设计资料笔记（2026-12-31）

> 用途：为《Myriad Creation》大宪章与事件/事态设计提供外部依据。本文件只汇总资料与要点，不代替 `DESIGN_CHARTER.md` 的结论。
> 检索范围：大宪章列出的参考游戏（CK3、EU4、Stellaris，以及 Victoria 3 的社会模拟取向）、历史模拟游戏研究、通用游戏设计哲学、系统耦合与涌现叙事研究。

## 1. 历史模拟游戏：真实性 vs 可玩性不是“越高越真”

- **EU4 教学研究**：参与者指出历史准确性/可玩性平衡中的常见问题——历史抽象、错误历史信息、反事实元素；但游戏仍可呈现历史长期趋势与影响。玩家“以最优解通关”（min-maxing、blobbing）会主动牺牲历史真实性。<RichMediaReference>["https://researchers.mq.edu.au/files/180917373/180836498.pdf"]</RichMediaReference>
- **CK3《Historical Emulation》(2025)**：CK3 以封建欧洲核心玩法系统模拟中世纪较成功，但难以表现非封建社会；问题长期存在，说明“以特定社会为基底设计核心系统，会让其他文明更难表现”，即历史表现存在尺度与深度的取舍。<RichMediaReference>["https://eprints.whiterose.ac.uk/id/eprint/237296/1/Historical%20Emulation_%20How%20Strategy%20Games%20Teach%20History.pdf"]</RichMediaReference>
- **“Much Realistic, Such Wow!” 系统综述 (CHI 2022)**：真实性是多维且与沉浸、自然、乐趣等概念纠缠；更多保真度不一定更好，高保真甚至可能因认知过载妨碍学习；应区分“经验/心理保真”与物理/功能保真。<RichMediaReference>["https://dl.acm.org/doi/fullHtml/10.1145/3491102.3501875"]</RichMediaReference>
- **Uppsala 2026 模拟游戏研究**：以“核心经验标记（core experiential markers）”解释模拟游戏如何把真实活动组织成可玩、可信的版本；设计不是在复制现实全部细节，而是选取能传达体验与结构的标记。<RichMediaReference>["https://uu.diva-portal.org/smash/get/diva2:2075864/FULLTEXT01.pdf"]</RichMediaReference>
- **Juul《Half-Real》/规则与虚构**：模拟是对规则的再现，保真度可高可低；低保真模拟本身不是缺陷，质量取决于是否服务于体验。<RichMediaReference>["https://stuff.mit.edu/afs/sipb.mit.edu/user/bert/debug/root/mit/ccpost/Public/cms.300/courseMaterial/topics/topic1/readings/juul_rules_and_fiction/juul_rules_and_fiction.pdf/juul_rules_and_fiction.pdf"]</RichMediaReference>
- **Victoria 3 设计**：把 Pops（人口）作为社会经济模拟的基础，经济/生活条件/政治力量从人口与生产结构涌现，而不是顶层抽象加成。<RichMediaReference>["https://www.paradoxinteractive.com/games/victoria-3/news/dev-diary-57-the-journey-so-far"]</RichMediaReference>

**对 Myriad 的校准**：
1. 大宪章的多路径/反辉格/唯物史观与上述研究一致：不能用封建欧洲专属假设做通用系统，所以事件/事态必须数据驱动、无文明专用分支（原则1/6）。
2. “真实性”落到**因果结构真实**（物质载体、既有环节、时间尺度、失败后果），而不是无差别堆细节；核心指标与阶段应可观察、可解释。
3. 不能用“历史保真”当借口隐藏抽象，也不能用“好玩”当借口做无因果加成的数值弹窗（原则5）。

## 2. 系统耦合与架构解耦：耦合要显性、可诊断

- **MDA 框架（Hunicke 等，2004）**：Mechanics（规则/数据结构）→ Dynamics（运行期相互作用）→ Aesthetics（玩家情感回应）；系统行为是游戏内容本身，设计需要在层次间来回翻译。<RichMediaReference>["https://www.cs.northwestern.edu/~hunicke/MDA.pdf"]</RichMediaReference>
- **The Paradigm of Game System Building (2021)**：游戏制作是构建制造意义的动态系统；由静态对象分析框架转向动态系统行为分析。<RichMediaReference>["http://www.shturl.cc/d733e4e4fafd529a528ba035bd345b61"]</RichMediaReference>
- **Commutator Analysis for Game Design (Uppsala, 2026)**：用矩阵交换子定量分析游戏动作/参数的结构耦合，识别耦合位置、强度、方向，并可用热力图发现系统失衡、热点与策略盲点；说明耦合本身需要被**诊断与度量**，而非只追求“多耦合”。<RichMediaReference>["https://uu.diva-portal.org/smash/get/diva2:2078704/FULLTEXT01.pdf"]</RichMediaReference>
- **Systemic Design: Adopting a Mechanic and Emergent Uses (SMU)**：系统化设计影响玩家心智模型，通过规则—反馈—行为循环促成机制被采纳与涌现玩法。<RichMediaReference>["https://scholar.smu.edu:443/cgi/viewcontent.cgi?article=1042&context=guildhall_leveldesign_etds"]</RichMediaReference>

**对 Myriad 的校准**：
1. 大宪章原则8“因果耦合、架构解耦”与 MDA/系统构建一致：跨系统因果必须真实传导，但代码依赖只能通过接口/命令/查询与组合根连接。
2. 耦合不是越多越好，应可解释、可审计：事态的进度变化应能分解为“谁在推、推了多少、因为什么”，避免黑箱总修正值。
3. 用静态架构校验（A2）+ 核心验证器断言耦合点，作为轻量“结构诊断”。

## 3. 涌现叙事与事件调度的最前沿方向

- **Stories from the Bottom Up (FDG 2025)**：以事件规则支持可组合的“故事筛选模式（story sifting patterns）”，从底层事件/状态变化构建高层故事，避免手工编写复杂分枝；并测试规模稳定性。<RichMediaReference>["https://dl.acm.org/doi/10.1145/3723498.3723809"]</RichMediaReference>
- **No Script Storytelling（Keio, 2025）**：Generative Storylet 以质量、显著性（salience）、条件三原则实时组装故事片段；作者从控制结果转为设计可能性结构。<RichMediaReference>["https://koara.lib.keio.ac.jp/xoonips/modules/xoonips/download.php/KO40001001-00002025-1189.pdf?file_id=193106"]</RichMediaReference>
- **Player-Driven Emergence in LLM-Driven Game Narrative (IEEE CoG 2024 / arXiv)**：LLM 可带来玩家驱动的涌现叙事节点，但非确定性行为可能导致重复模式，需要玩家参与与设计约束。<RichMediaReference>["https://arxiv.org/html/2404.17027v3"]</RichMediaReference>
- **Vox Deorum (arXiv 2512.18564, 2025-12)**：4X/大战略 AI 的混合架构——LLM 负责高层战略规划、传统算法负责战术执行与可 steer 的决策。<RichMediaReference>["https://arxiv.org/html/2512.18564v1"]</RichMediaReference>
- **Small is beautiful (2025) / RAND 战略模拟**：兵棋/战略模拟依赖透明、可理解的规则逻辑；黑箱神经网络 AI 妨碍玩家与分析者学习；模拟器应有透明逻辑与可解释性。<RichMediaReference>["https://journals.sagepub.com/doi/10.1177/15485129221096478"]</RichMediaReference><RichMediaReference>["https://www.rand.org/content/dam/rand/pubs/papers/2008/P7120.pdf"]</RichMediaReference>

**对 Myriad 的校准**：
1. 事件系统应走“**结构化事件/事态转变 → 显著性调度 → 编年史/故事筛选**”路线，而不是一次生成大量脚本化分枝；`SituationTransition` 已是结构化记录。
2. 事件弹出必须与政权处境相关（避免 CK3 式脱节弹窗）；持续事态的进度与阶段提供“正在发生什么”的上下文。
3. 运行时保持确定性与可解释规则；LLM 只可用于离线内容辅助/Mod 工具，不进入确定性模拟核心。
4. 未来可在事件历史上叠加“故事筛选器/显著性评分”，但不改变底层模拟真源（原则8/9）。

## 4. 参考游戏的具体设计经验

- **CK3**：以角色/家族为核心，事件与性格特征构成叙事；但玩家反馈指出大量机制围绕事件、事件常与玩家行动脱节、结果琐碎、易刷屏。<RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/lets-talk-about-event-and-activity-spam.1624305/"]</RichMediaReference>
- **Stellaris Situation**：持续进度条、阶段触发事件、应对方式（Approach）、两端结算，支持从中间开始的双向条。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/stellaris-dev-diary-245-we-have-a-situation.1514701/page-2"]</RichMediaReference>
- **EU4 Disaster**：明确的开始/推进/结束条件，条件不满足时进度回落/停滞。<RichMediaReference>["https://productionwiki-eu4.paradoxwikis.com/Disasters"]</RichMediaReference>
- **Civ7 Emergent Narrative**：条件+效果的叙事事件与标签回指过去选择。<RichMediaReference>["https://civilization.2k.com/es-MX/civ-vii/game-guide/dev-diary/emergent-narrative/"]</RichMediaReference>
- **Blades in the Dark**：进度钟用于长期项目/障碍；时钟描述障碍而非手段；可双向拉扯；单个动作通常不能填满时钟。<RichMediaReference>["https://bladesinthedark.com/progress-clocks/"]</RichMediaReference>

## 5. 直接落到 D240/D241 的设计约束

1. **真实性**：进度钟的数值只作“可观察状态/压力测量”，阶段事件必须指向具体内容与因果说明；不把“+稳定度/-关系”当唯一结果。
2. **可玩性/可读性**：进度、漂移、阶段与触发原因必须可被玩家解释；后续 UI 显示“推动因素清单”，不是隐藏数学。
3. **低耦合高内聚**：`EventSituationDirector` 纯规则、世界层只做编排；`SituationCatalog` 数据驱动、Mod 可覆盖；新增文明/事态不改 C# 分支。
4. **涌现与显著性**：阶段事件由阈值触发（有因），避免随机刷屏；世界层把阶段转变结构化入队，未来可接编年史故事筛选。
5. **确定性**：核心无随机；LLM/生成式工具不进入运行时真源。

## 6. D243 补充资料：应对方式、取舍与可解释反馈（2026-12-31）

- **Stellaris Situation（Dev Diary #245）**：玩家通过 Approach 回应事态；Approach 通常有持续效果（如“每月消耗 X Unity 换取更快进度”）；tooltip 列出所有贡献因素；支持从中间开始的双向进度条。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/stellaris-dev-diary-245-we-have-a-situation.1514701/page-9"]</RichMediaReference>
- **意义明确的决策（Guybrush Studios, 2026）**：决策需要真实取舍，否则只是核对清单；选项必须清晰可读（可预期奖励/风险/后果链），反馈要在选择前、后果发展中、结果后三个时刻解释；不要用大量货币/升级堆出很少的真实选择。<RichMediaReference>["https://guybrush.studio/blog/how-we-design-meaningful-decisions-in-strategy-games"]</RichMediaReference>
- **选择过载与取舍（2026）**：有意义的选择通常需要放弃某物；没有清晰信息、取舍与反馈，选择会变成焦虑或查 Wiki；好的设计给清晰信息、可见取舍、渐进复杂度和诚实后果。<RichMediaReference>["https://simplyputpsych.co.uk/gaming-psych/why-too-much-choice-makes-games-feel-like-work"]</RichMediaReference>
- **故事筛选与显著性**：FDG 2025 增量故事筛选器在运行中维护部分匹配池，从大量模拟事件中筛选故事模式；SELEcT THE UNEXPECTED（Kreminski 2022）以统计意外性挑选更有故事性的匹配。<RichMediaReference>["https://dl.acm.org/doi/pdf/10.1145/3723498.3723809"]</RichMediaReference><RichMediaReference>["https://mkremins.github.io/publications/StU_ICIDS2022.pdf"]</RichMediaReference>
- **可解释模拟界面**：透明盒模拟器通过因果结构图与结构化反馈让学习者看到决策的原因与结果，而非黑箱；WhatIf（UIST 2026）将 LLM 决策理由与确定性空间引擎分离，保持可检查性与性能。<RichMediaReference>["http://www.shturl.cc/3cbb50b29512cfab6426099a9c0557c94"]</RichMediaReference><RichMediaReference>["https://dl.acm.org/doi/10.1145/3830398.3830720"]</RichMediaReference>

**对 D243 的约束**：
1. 应对方式必须真实取舍：有漂移收益也有持续物质成本（先接现有 `RealmData.treasury`，不造新抽象货币）。
2. 进度漂移必须可分解（基础漂移 + 应对方式），禁止只展示一个黑箱总变化。
3. 事态解决/失败写入编年史，保留结构化事件以便后续故事筛选/显著性排序。
4. 运行时确定性不变；LLM 不参与核心。
