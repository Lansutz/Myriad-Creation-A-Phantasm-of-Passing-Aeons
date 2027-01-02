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

## 7. RPG 重点参考：CK3、D&D/TRPG、Baldur's Gate 3（2026-12-31，按用户定位补充）

> 用户校准（2026-12-31 二次）：Myriad 是大战略策略 + 世界模拟 + 上帝模拟 + 模拟经营 + RPG 的复合体；**不是把项目窄化成“历史模拟 + RPG”**。RPG 参考只是当前角色检定/事件层较重的一条线；完整参考路由见 `DESIGN_CHARTER.md §0.7`——先盘点自身模块与代码，再决定查哪类参考。本节记录 RPG 线（CK3/D&D/BG3）的证据，供事件/角色/检定模块使用，不覆盖大战略、世界模拟、上帝模拟、模拟经营线。

### 7.1 Baldur's Gate 3

- **做得好的**：对话中的技能检定以标签显示（如 `[Animal Handling]`），玩家知道这是哪类检定；掷骰时展示可使用的修正值与成功概率；环境探索检定（Survival/Wilderness/Perception）用醒目但不过度的提示模拟“GM 暗掷”；战斗掷骰近乎隐形。<RichMediaReference>["https://www.gamehistory.com/design/what-works-and-doesn-t-work-about-baldur-s-gate-3-s-use-of-d-d-systems"]</RichMediaReference>
- **反应性与后果**：游戏追踪大量选择并在关键节点结算（如 Shadowheart/Nightsong 取决于此前互动）；高反应性让玩家感到“此前做过什么”而非只问“现在选什么”。<RichMediaReference>["https://escholarship.org/content/qt51j6g3d1/qt51j6g3d1.pdf?v=lg"]</RichMediaReference>
- **不直接给结果图标/数值**：对话只标注所需检定技能，不显示结果好坏，迫使玩家依据对 NPC 性格/价值观的理解做扮演选择；这是沉浸与扮演的优点，但也可能增加后果不可预期性。<RichMediaReference>["https://escholarship.org/content/qt51j6g3d1/qt51j6g3d1.pdf"]</RichMediaReference>
- **被诟病/需注意**：部分选择可能意外阻断剧情线；主线“虚假紧迫感”；EA 期“red check”+低容错导致频繁读档；部分剧情/恋爱节奏仓促。<RichMediaReference>["http://www.shturl.cc/073fde9a76fc038de0cc486bca8890a9"]</RichMediaReference><RichMediaReference>["https://nga.178.com/read.php?tid=23733878"]</RichMediaReference>
- **对 Myriad**：保留“选项标注检定类型/属性/难度/概率预览与修正因素”，保留失败仍有后续（不把失败做成死胡同）；不照搬“隐藏一切后果导致规划任意感”，也不把 RPG 变成纯对话树。

### 7.2 D&D 5e / TRPG 规则

- **检定触发**：D&D 2024 建议只在“既有成功可能也有失败可能，且失败有有意义后果”时才要求 d20 检定；DC 典型档位 5/10/15/20/25/30。<RichMediaReference>["https://roll20.net/compendium/dnd5e/Rules:Resolving%20Outcomes?expansion=33359"]</RichMediaReference>
- **被动检定**：反复尝试或 DM 暗判时用 10 + 修正（优势 +5/劣势 -5），避免反复掷骰与读档；团体检定按半数成员成功算整体成功。<RichMediaReference>["https://www.dndbeyond.com/sources/basic-rules/using-ability-scores"]</RichMediaReference><RichMediaReference>["https://www.5esrd.com/tools-resources/system-reference-document-5-1-1/ability-scores/"]</RichMediaReference>
- **被诟病/争议**：bounded accuracy 在技能检定上 DC 指导与等级/修正不匹配，专家可能被杂兵级随机性“抢戏”；5e 技能系统被批评过度依赖 DM 临场裁定、缺乏结构化深度。<RichMediaReference>["https://thealexandrian.net/wordpress/48414/roleplaying-games/1dd-the-5e-skill-system-is-bad"]</RichMediaReference><RichMediaReference>["https://www.dndlounge.com/bounded-accuracy-5e/"]</RichMediaReference>
- **对 Myriad**：已有 `TabletopCheckRules`（默认 1d20、属性/技能修正、大成功/部分成功区间）与预览；应继续保持“只在有意义的失败后果时检定”、明确难度/修正来源、失败有部分成功/后续；不照搬 5e 的 DM 临场裁定，保持规则确定性与可审计；被动/团体检定可作为后续扩展（避免重复读档）。

### 7.3 Crusader Kings 3

- **做得好的**：性格特质影响事件/选项与压力（违背性格获得压力），同/反特质影响好感与互动；特质可继承、儿童期可塑；事件与角色关系网络构成涌现叙事。<RichMediaReference>["https://productionwiki-ck3.paradoxwikis.com/Leveled_traits"]</RichMediaReference>
- **被诟病/需注意**：事件与玩家正在做的事脱节、刷屏、结果琐碎；大量机制围绕弹窗而非持续过程（Paradox 论坛讨论）；性格特质一旦成年往往终身固定、缺乏随经历渐进变化，被玩家批评为错失角色成长空间。<RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/lets-talk-about-event-and-activity-spam.1624305/"]</RichMediaReference><RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/the-problem-with-personality-traits-and-their-acquisition.1542189/"]</RichMediaReference>
- **对 Myriad**：保留“特质影响选项可用性/检定/关系与压力”，保留角色关系网与事件反应性；用持续事态/显著性调度/过程优先替代纯弹窗；特质变化要以经历/条件为因果，不做“随机洗点”或纯惩罚标签。

### 7.4 本轮校准结论

1. **参考不设固定全局优先级**：先按任务涉及的现有模块（如 `Simulation.Planning`、`Simulation.Events`、`Simulation.WorldState`、`Simulation.Economy`、`Simulation.Diplomacy`、`Simulation.Warfare`、`Simulation.Settlement`、`Simulation.Faith`、`Simulation.Culture`、`Simulation.Laws`、`Simulation.Innovation`、`Simulation.Units`、`Simulation.AI` 等）判断它属于大战略策略/世界模拟/上帝模拟/模拟经营/RPG 的哪几条线，再选对应参考游戏与学术文献；RPG 线只负责角色、检定、特质、关系、事件选项等模块。
2. 我们已有的 TRPG 选项层（D216/D216b、D225–D226）已经具备“难度/修正/结果档概率/逐目标”基础，不应重复造轮子；RPG 线的后续重点是把**检定展示、被动/团体检定、失败后续、特质反应性**接到现有事件/事态/关系系统；但其他线（大战略/聚落经营/世界演化）各自有独立缺口，不能用 RPG 线替代。
3. 对批评的态度：CK3 事件刷屏、BG3 red check 读档、D&D bounded accuracy 争议、EU4/Stellaris 抽象数值与后期滚雪球、Victoria 3 微观管理疲劳，都只作为设计风险清单，不当作“百分百否定”；结合 Myriad 的“大战略策略 + 世界模拟 + 上帝模拟 + 模拟经营 + RPG”复合定位与确定性、可解释、过程优先逐条取舍。

## 8. CK3 社区原文件 Git 仓库的用法与边界（2026-12-31）

> 用户授权：本项目大量架构灵感来自 CK3，做较大修改时可以查阅玩家自发整理的 CK3 原文件 Git 项目；但**我们目前依然不照搬 CK3 的系统**，只借鉴实现模式与结构。

### 8.1 可用参考仓库（仅作结构/模式查阅，不复制内容）

- `IhateTrains/IRCK3`（社区大修 mod 仓库）：`common/on_action/00_custom_on_actions.txt` 展示了 on_action 的 `trigger` / `effect` / `random_events` 权重分派、变量条件、跨 scope 操作等写法。<RichMediaReference>["https://github.com/IhateTrains/IRCK3/blob/master/IRCK3/common/on_action/00_custom_on_actions.txt"]</RichMediaReference>
- `OldEnt/crusader-kings-3-triggers-modifiers-effects-event-scopes-targets-on-actions-code-revisions-list`：按游戏版本整理的 triggers/effects/scopes/targets 参考清单，可查事件与脚本可用操作、scope 约束、`order_by`/`position`/`limit`/迭代器等。<RichMediaReference>["https://github.com/OldEnt/crusader-kings-3-triggers-modifiers-effects-event-scopes-targets-on-actions-code-revisions-list/blob/master/1.5.0_effects.log"]</RichMediaReference>
- `jesec/ck3-modding-wiki`：Event modding / Scripting / Triggers 页面，说明事件触发（on_actions/story cycles/decisions/interactions）、命名空间、叶子作用域、脚本化触发器/效果及带参数 `$TARGET$` 的复用写法。<RichMediaReference>["https://github.com/jesec/ck3-modding-wiki/wiki/Event_modding"]</RichMediaReference><RichMediaReference>["https://github.com/jesec/ck3-modding-wiki/wiki/Scripting/5cffc306144c15fd827a540f8f9a6da00c27a240"]</RichMediaReference>
- `my-mods/awesome-ck3`：社区脚本教程，梳理事件块（trigger、immediate、options、after、ai_chance、hidden events）及 common/ 目录（on_action、script values、scripted triggers/effects）。<RichMediaReference>["https://github.com/my-mods/awesome-ck3/wiki/scripting"]</RichMediaReference><RichMediaReference>["https://github.com/my-mods/awesome-ck3/wiki/scripting_2_common"]</RichMediaReference>

> 读法：这些仓库是 CK3 原文件/脚本与社区文档，可用来**反推 CK3 整个游戏的机制设计**——不只是脚本语法或代码组织，而是触发源→条件→事件/决议/互动/活动作用域→选项与效果→AI 评分/权重/冷却→后续链路如何组成完整规则体系，以及特质/压力/关系/头衔/派系/资源等子系统如何相互驱动；反推结果要落到对 Myriad 现有模块的“保留/改造/拒绝”判断上。

### 8.2 可借鉴的结构要点

1. **事件触发分离**：事件本身不自动触发，由 `on_action`、故事周期、决议、互动等分派；on_action 可分支到子 on_action，避免把触发条件散落在事件文件里。
2. **事件结构**：`namespace` + 事件 ID；事件级 `trigger` 决定是否进入；`immediate` 在打开时执行取 scope/初始化；`option` 有 `trigger` 决定是否显示、`ai_chance` 决定 AI 选择、`after` 在选项后结算；存在不展示给玩家的 `hidden events` 做维护。
3. **脚本复用**：scripted triggers/effects 可带参数（`$TARGET$` 文本替换），把重复条件与效果抽成命名片段；我们用自身 C#/JSON 的 condition/effect 定义复用，不引入 CK3 的文本替换式宏。
4. **迭代与排序**：`every/any/random/ordered` + `limit` + `order_by/position` 表达逐目标结算与排序选取；需注意嵌套全图迭代的性能风险（wiki 明示 `every_living_character × every_province` 会造成卡顿）。
5. **权重随机**：`random_events = { weight = eventId }` 与 `mtth` 类写法可作为事件调度与权重抽取参考；我们使用确定性 RNG 与显著性/冷却/去重，避免 CK3 事件刷屏问题。

### 8.3 使用边界（硬约束）

- **不照搬系统**：只借鉴结构思路（触发分离、条件/效果分离、逐目标迭代、事件块组织、AI 评分等），不把 CK3 的脚本语义、数值体系、事件文案、本地化、美术资源或平衡参数直接搬入 Myriad。
- **不复制代码/文本**：仓库内容仅作为阅读参考；如确需引用具体片段，必须核对许可证、保留署名并写明来源；默认不复制。
- **记录来源**：在对应设计文档注明参考仓库、文件路径与查阅日期；避免把社区 mod 的兼容性补丁当作原版规则事实。
- **保持自身架构**：最终落到 Myriad 的 `Simulation.*` 模块边界、数据驱动 schema、确定性/可解释/性能约束与大宪章原则上，不因参考 CK3 而放松事件节奏、反抽象数值或去辉格要求。

### 8.4 从 CK3 代码能读到什么设计（2026-12-31）

- **能读到的（数据驱动设计层）**：事件/决议/角色互动/故事周期的结构与触发链；`on_action` 分派树（触发条件→效果→事件/子 action）；`trigger`/`limit`/迭代器/`order_by` 表达的目标筛选与逐目标结算；scripted triggers/effects 的复用与参数化；`ai_chance`/`random_events`/`mtth` 的 AI 与权重调度；特质、修正、关系、资源与变量如何被脚本当作条件与效果读写。这些正对应 Myriad 的事件、持续事态、选项检定与 AI 评分设计。
- **读不到的（引擎硬编码/运行时）**：C++ 核心循环、性能优化实现、完整 AI 效用网络、数值平衡意图与未公开的 3D/UI 管线；社区仓库是 mod 与原版脚本摘录，不等同于完整引擎实现，且版本差异可能引入 mod 兼容补丁。
- **用法**：做事件/事态/互动/决议/AI 选项等模块时，把 CK3 社区仓库当“可执行的设计样本”阅读，提取结构模式与边界条件，再用 Myriad 的 C#/JSON schema、确定性 RNG、显著性调度与性能约束重新实现；不把脚本语法或数值体系搬进来。

## 9. 事件候选显著性、重复控制与故事体选择（D244 资料补充，2026-12-31）

### 9.1 参考要点

- **故事体（storylet）内容选择架构**：Kreminski《Sketching a Map of the Storylets Design Space》把内容选择分为玩家自选、简单随机、加权随机、salience-based selection（按当前状态与故事体标签匹配度选择）、路径搜索与 drama manager 等；加权随机是“按状态计算权重”，salience 则比较当前状态与故事体理想状态。可借鉴“可用条件先过滤，再按状态评分/权重选择”，并保留解释性。<RichMediaReference>["https://mkremins.github.io/publications/Storylets_SketchingAMap.pdf"]</RichMediaReference>
- **Yarn Spinner 的 Saliency 入门**：saliency 决定“此刻哪个故事体最相关”，常见做法是条件过滤 + 质量/标签/引导式 saliency；其本质是动态排序而非作者写死序列。<RichMediaReference>["https://docs.yarnspinner.dev/next/yarn-spinner-for-unity/unity-samples/storylets-and-saliency-a-primer"]</RichMediaReference>
- **CK3 官方对事件频率的讨论（Dev Diary #147）**：游戏总监承认容易触发的通用事件会在同一角色/历代角色上高频重复，提出的缓解包括提高冷却、对部分事件按角色随机屏蔽（但不适于所有事件，例如必须可用的生活方式事件）、以及为通知/消息提供分级设置，减少刷屏；同时官方也警告这会减少部分事件池内容量。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/dev-diary-147-some-words-from-our-game-director.1673686/page-15"]</RichMediaReference><RichMediaReference>["https://store.steampowered.com/news/posts/?feed=steam_community_announcements&appids=1158310&enddate=1715155602"]</RichMediaReference>

### 9.2 对 D244 的约束

1. 先保留现有 `EventDirector` 的硬过滤（条件/冷却/一次标记/待决去重）与确定性 RNG；显著性只作用于通过过滤后的候选的加权轮盘，不改变历史因果。
2. 不采用“按角色随机永久屏蔽事件”的黑箱做法；改用可见的“同分类历史/待决重复衰减”，设 60% 上限与正权重下限 1，保证稀有事件不会被压死。
3. 输出逐候选评分明细（基础权重、近窗口计数、待决计数、衰减、有效权重、解释），供验证器/未来 UI/调试审计；不靠隐藏通知来掩盖重复。
4. 后续可扩展方向：目录/Mod 配置显著性策略、角色特质/关系/当前事态加权的 Indexter 式事件索引显著性（见 `myriad-system-design-research-standard` 中 Indexter 相关检索）、事件消息分级设置。

### 9.3 D245 配置化补充

- CK3 Event modding 文档显示事件定义本身可带 `cooldown`、`weight_multiplier`，由 `on_action` 的 `random_events` 权重抽取；权重与冷却分散在事件/脚本值中，Mod 复用同名文件覆盖。<RichMediaReference>["https://ck3.paradoxwikis.com/index.php?curid=1235&diff=40134&oldid=40133&title=Event_modding"]</RichMediaReference><RichMediaReference>["https://ck3.paradoxwikis.com/index.php?curid=1235&diff=40165&oldid=40154&title=Event_modding"]</RichMediaReference>
- 对 Myriad 的取舍：保留“数据驱动、Mod 同名覆盖”的方向，但不照搬分散的脚本权重表达式；把全局显著性策略集中在 `Events.json` 根节点 `saliencePolicy`，并给事件可选 `salienceGroup` 表达跨分类同主题抗重复池（未设则回落 `category`），由纯规则 `EventCandidateSelector` 统一解释与验证。

## 10. RPG 检定后果透明化（D246 资料落点）

- 沿用 §7.1 BG3 的证据：对话/开锁检定展示大骰面与可用修正、环境检定只给提示；玩家可以知道“需要哪项检定”，但部分版本不直接展示后果好坏，批评者指出 red check 读档焦虑与隐蔽后果导致规划任意感。<RichMediaReference>["https://www.gamehistory.com/design/what-works-and-doesn-t-work-about-baldur-s-gate-3-s-use-of-d-d-systems"]</RichMediaReference>
- 沿用 §7.2 D&D 5e/2024 的证据：只在失败有意义时要求检定，DC 典型档位明确，被动检定用 10+修正、团体检定按半数成员成功；批评集中在 bounded accuracy 与技能 DC 指导脱节、过度依赖 DM 临场裁定。<RichMediaReference>["https://www.dndbeyond.com/sources/basic-rules/using-ability-scores"]</RichMediaReference><RichMediaReference>["https://www.thealexandrian.net/wordpress/48414/roleplaying-games/1dd-the-5e-skill-system-is-bad"]</RichMediaReference>
- 对 Myriad 的取舍：不照搬“隐藏后果制造紧张”，也不把一切变成纯数值最优解；在 `TabletopChoicePreview` 暴露各结果档的分支摘要/效果载荷，复用实际结算的 `FindBranch` 规则，做到“概率与后果同源、可解释、可审计”，同时保留角色判断与扮演空间（摘要不是完整剧情脚本）。

## 11. 优势/劣势骰（D247 资料落点）

- D&D 5e/2024 规则：优势/劣势时多掷一颗 d20，优势取高、劣势取低；多个优势不叠加；优势与劣势并存时抵消为普通检定。<RichMediaReference>["https://www.dndbeyond.com/sources/basic-rules/using-ability-scores"]</RichMediaReference><RichMediaReference>["https://www.dndbeyond.com/sources/dnd/free-rules/playing-the-game"]</RichMediaReference>
- 对 Myriad 的取舍：保留“掷两次取高/取低、不叠加单个状态”的清晰规则，但泛化到现有 `NdM+K` 骰点表达式（两次总和取高/低后加一次 bonus），用精确分布计算而非近似；作为选项的显式状态（`TabletopChoiceOption.rollMode/targetRollMode`）而非隐藏修正，保证预览、概率与结算同源。优势/劣势的自动来源与抵消（例如多个来源同时存在）留待后续接角色特质/情境系统，不在 D247 偷渡 DM 式临场裁定。

## 12. 持续事态 Approach 取舍预览（D248 资料落点）

- 沿用 §6 的 Stellaris Situation 证据：玩家通过 Approach 回应事态，Approach 有持续成本与效果，tooltip 列出全部贡献因素，进度条支持从中间开始的双向拉扯。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/stellaris-dev-diary-245-we-have-a-situation.1514701/page-9"]</RichMediaReference>
- 对 Myriad 的取舍：把“成本/漂移/预计到达两端天数/是否可负担/是否当前/是否活跃”做成确定性数据契约 `SituationApproachPreview`，所有字段与 `Tick` 扣款和 `SetApproach` 规则同源；不采用隐藏修正或临场裁定。复杂多来源贡献与未来阶段事件影响暂不估算，避免给出虚假精确预测。

## 13. 事件通知分级（D249 资料落点）

- 沿用 §9 记录的 CK3 Dev Diary #147（游戏总监谈事件频率、消息分级与玩家可控的打断设置）：玩家诟病的不是“有事件”，而是低价值事件以同等注意力成本刷屏。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/148-dev-diary-147-some-words-from-our-game-director.1673686/page-15"]</RichMediaReference>
- 对 Myriad 的取舍：通知分级（`ambient/standard/urgent`）只是呈现元数据，不进入权重、冷却或结算；未配置默认 `standard`（不静默、也不过度打断）；`ambient` 在临近过期 ≤2 天升级为 `standard`，避免折叠后悄悄过期；`urgent` 永不降级。不照搬 CK3 的玩家全局设置开关，也不在本批新增 UI 控件。

## 14. 被动检定与团体检定（D250 资料落点）

- D&amp;D 基本规则：被动检定不掷骰，等于 10 + 全部修正（优势 +5、劣势 -5）；团体检定由队内每人各掷一次，至少半数成员成功即团体成功。<RichMediaReference>["https://www.dndbeyond.com/sources/dnd/free-rules/playing-the-game"]</RichMediaReference>
- 对 BG3 的批评（研究笔记 §7）：高技能角色一人代过全队、低魅力同伴在队内检定中被绕过，削弱队伍构成取舍。Myriad 取舍：团体检定逐人真实掷骰并公开每人结果与阈值，弱势成员照常计数，不用“领袖代过”；同时记录 `successes/neededSuccesses`，允许调用方做部分后果，不二元清零；被动检定复用同一套档位规则与修正体系，保证与世界层可见的主动检定同一语言。

## 15. 多来源优势/劣势抵消（D251 资料落点）

- D&amp;D 5.2.1 SRD 优势/劣势规则：多次优势不叠加；只要同时存在优势与劣势来源，不论各有几条，均互相抵消为普通掷骰。<RichMediaReference>["https://upload.wikimedia.org/wikipedia/commons/e/e2/Dungeons_%26_Dragons_System_Reference_Document_v5.2.1_%282025%29.pdf"]</RichMediaReference>
- 对 Myriad 的取舍：保留“不叠加 + 任一反向来源即抵消”的规则以保护 d20 概率曲线不被叠穿；但实现上显式统计“是否出现优势来源/劣势来源”，不采用逐条二元折叠（非结合律，三来源会算错）；每条来源保留 `sourceId` 以便 UI/日志解释“哪些因素互相抵消”。D247 已有单条 `rollMode` 与优势/劣势骰分布保持不变。

## 16. 选项层优劣势来源接线（D252 落点）

- 沿用 §15 的 D&amp;D 优势/劣势规则证据：多来源不叠加、互抵；本批把 D251 的合并规则接入 `TabletopChoiceOption` 与 `EventOptionDefinition`，让事件选项可声明附加来源，预览与结算共用 `BuildPreview` 的同一份解析结论。
- 设计取舍：`diceOverride` 自带的模式不再被当作“额外来源”参与抵消（保持 D247 兼容）；当显式来源合并为 Normal 时，覆盖并重建分布，避免残留模式造成“预览说普通、概率仍按优势算”。JSON 侧用 `List<int>` 0/1/2 规避 Unity JsonUtility 枚举列表差异，非法值在事件定义校验时拒绝。

## 17. 角色状态来源（低健康/高压力）与优劣势（D253 落点）

- D&amp;D 5e 力竭（Exhaustion）1 级即“属性检定劣势”，把“身体/精神消耗”转成检定劣势而非只减固定数值，是单向惩罚的成熟先例。<RichMediaReference>["https://www.dndbeyond.com/sources/basic-rules/appendix-a-conditions"]</RichMediaReference>
- （D254 校准：该处“七维”为旧 `TabletopAttribute` 枚举称谓，最新属性体系为 12 项基本能力四组，见 §18；基本能力重载已按四组映射。）
- 对 Myriad 的取舍：不照搬“全体属性检定统一劣势”，按旧枚举语义拆成两类——低健康（≤30）只影响身体性检定（Prowess/Command），高压力（≥60）只影响心智/社交性检定（Social/Charm/Management/Conspiracy/Scholarship）；Overall/Rule 等综合检定不自动追加，避免已平均后的双重惩罚。阈值显式可配置；本批只产出劣势来源，不自动给优势；来源 id 固定（`condition_low_health`/`condition_high_stress`），可被 D251 多来源合并与 UI 审计。

## 18. 属性体系校准：12 项基本能力为最新检定属性层（D254）

- 现状盘点：M3 已将角色属性细化为 `BasicAbilities` 的 12 项基本能力（力量/协调/耐力/记忆/逻辑/灵感/辩才/洞察/魅力/观察/直觉/反应），四组合成值 Physique/Mind/Diplomacy/Perception；6 项专长（Prowess/Military/Management/Social/Conspiracy/Scholarship）由 `SpecialtyDerivation` 按 `100×√(basicNorm×trainingNorm)` 派生。D253 文档里“七维”的表述沿用旧 `TabletopAttribute` 枚举，已滞后。
- 对 Myriad 的取舍：不重排旧 `TabletopAttribute`（0..9 数值已被 Events.json 与既有规划引用，重排会破坏存档/内容兼容）；新增 `TabletopBasicAbility`（12 项，顺序同 BasicAbilities）与 `TabletopAbilityGroup`（四组），作为 TRPG 属性检定的最新主属性层；专长派生值作为 0–100 技能值经 `rules.SkillModifier` 并入，与“基本能力×训练”的现有人才成长公式一致，不另开数值。状态来源同步细化：低健康影响 Physique 组，高压力影响 Mind+Diplomacy 组，Perception 组不自动追加。

## 19. 属性体系全面迁移：旧枚举仅作兼容映射（D255）

- 承接 §18：新检定主属性统一为 12 项基本能力（或四组均值/全 12 项均值），6 项专长派生值作为 0–100 技能修正；JSON 发布字段为 `basicAttribute`（12 项名或 `overall`）、`abilityGroup`（physique/mind/diplomacy/perception）、`specialtySkill`（6 专长名）。
- 旧 `TabletopAttribute` 仅作兼容：选项未写新字段时按映射解析——Prowess→力量+武艺专长；Social→辩才+社交专长；Military→逻辑+军事专长；Management→逻辑+管理专长；Conspiracy→洞察+阴谋专长；Scholarship→记忆+学术专长；Charm→魅力（无专长）；Overall→全 12 项均值；Rule→逻辑+管理专长（旧治理加权近似）；Command→逻辑+军事专长（旧统御加权近似）。
- 回退策略：快照携带 `hasBasicAbilityValues`；旧调用方/验证器只填旧属性数组时仍走旧画像路径，保证兼容；世界层事件事实与规划快照均填充 12 项基本能力 + 6 项专长有效值，新路径默认生效。
- Events.json 22 个选项全部补写 `basicAttribute`/`specialtySkill`（保留旧 `attribute` 供旧 Mod 兼容）；事件定义校验拒绝非法名称。


## 20. 属性迁移收尾与专长细化接入（D256）

- 承接 §18–§19 与 P11.1 专长细化：专长不是单一数值，而是 `SpecialtyDerivation` 派生有效值 + `specialtyExperience[6]` 真实实践累计 + `SpecialtyPerkDef` 专精节点（满足“专长值 + 实践”后解锁动词/战术，不做平铺 +X%，避免 perk 通胀）。P11 参考文献已记录于该文档（Bourdieu 实践感、Lave & Wenger 实践共同体、Ericsson 刻意练习边界）。
- 对 Myriad 的取舍：TRPG 快照/事件事实/规划快照完整携带专长有效值、实践累计、已解锁节点；选项门槛与事件条件增 `SpecialtyPracticeAtLeast/Below` 与 `PerkUnlocked`（读 `perkId`），仍保持“节点解锁动作/规则分支”语义；旧 `AttributeAtLeast` 数值原为 0–100 派生值，新快照映射后优先比较专长值，新内容用显式的 `BasicAttributeAtLeast/AbilityGroupAtLeast/SpecialtyAtLeast`；规划 `PlanCheckSystem` 新重载以基本能力 + 专长 + 通用技能构建画像，研究（Memory+Scholarship）与密谋（Insight+Conspiracy）不再硬编码旧枚举。

## 21. 专长技能树层（D257 资料落点）

- 设计来源：用户 2026-09-13 的六专精技能树设计记录（任务记忆 `mem://task/55278780286326786` 等）：技能树挂在专精之下，军事拆为统御/军略/后勤、社交拆为外务/人际/家庭、阴谋拆为密谋/威吓/操纵/煽动、管理拆为财政/建设/行政、学识拆为医学/技艺/义理/文学、勇武拆为战斗/生存（共 19 棵，用户称“十八棵”但清单实际为 19 个）；用户后续明确反对杜撰“剑术/枪术/刀术”等招式细节，树名与职责保留，具体节点不编造。
- 批判性参考：CK3 生活方式专精树（同一生活方式下多方向 + 节点解锁动作/战术，被诟病节点平铺百分比与事件内容脱节）、D&D 子技能/技能点（细拆导致点数通胀与边界争议）、BG3 分支检定（隐蔽分支/读档焦虑）。Myriad 取舍：树只作领域标识，检定/门槛/实践沿用父专长单一数值（树 token 读父专长），避免 19 套平行数值与加点通胀；节点仅在所属树扫描解锁且保持“解锁动词/战术”而非平铺加成；树字段进入事件条件/选项门槛/preview 而不只停留在 UI；宣战等政权行动不进个人技能树。
- 已有 D256 专长细化文献（Bourdieu 实践感、Lave & Wenger 实践共同体、Ericsson 刻意练习边界）继续适用：实践累计仍按父专精 6 项统一记录，不为树层拆散。

## 22. 兵种系统重设计（D258 资料落点）

### 22.1 CK3 Men-at-Arms 与玩家批评

- CK3 Wiki 的 MAA 条目：每个 MAA 团有 `Damage/Toughness/Pursuit/Screen` 四值、`Counters` 克制与有利/不利地形；克制按数量比例降低被克制方伤害（1:1 约 -45%，2:1 最高 -90%，某些克制效率 ×2 或 ×0.5）；地形修正为恒定值而非百分比；驻扎建筑可给 MAA 加值。<RichMediaReference>["https://ck3.paradoxwikis.com/index.php?diff=cur&oldid=15759&title=Army"]</RichMediaReference>
- 玩家批评集中在三点：① 单一 MAA 堆叠可以稀释克制（敌方克制兵力占被克制方比例小）并同时放大自己的克制，导致“最优解是不要混编”；② 征召兵过弱、AI 不会按同一套构筑，被玩家几百 MAA 打穿数倍征召兵；③ 驻扎/建筑/荣誉的乘区叠乘造成后期数值膨胀与角色扮演压制。<RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/the-problem-with-war-a-small-critique-of-combat-in-crusader-kings-3.1514680/"]</RichMediaReference><RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/improving-combat-balance.1698049/"]</RichMediaReference><RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/what-is-the-current-or-intended-balance-between-levies-and-men-at-arms.1704385/"]</RichMediaReference><RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/men-at-arms-without-levies.1692462/page-2"]</RichMediaReference><RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/should-the-game-just-get-rid-of-levies.1838340/page-3"]</RichMediaReference>
- 对 Myriad 的取舍：保留“角色克制 + 地形情境 + 单位差异”，但不照搬按 regiment 数量的克制比例与建筑叠乘；改为按**人力权重覆盖率**折算 + 45% 封顶 + 混编协同（见 §22.7）。玩家反馈的“单兵种最优”恰是必须用规则防止的反例，而不是要复制的设定。

### 22.2 EU4 陆战：多阶段与情境修正

- EU4 Wiki：陆军单位以 Fire/Shock/Morale 的攻防 pips 参与战斗，战斗按阶段结算；地形给进攻方掷骰惩罚与移动/补给影响；战斗宽度限制同时接战单位，骑兵/炮兵有侧翼范围，预备队逐日补位。玩家资料把“多阶段、宽度、地形、侧翼、预备”视为冷兵器到火器时代共有的结构层。<RichMediaReference>["https://eu4.paradoxwikis.com/River"]</RichMediaReference><RichMediaReference>["https://eu4.paradoxwikis.com/Troops"]</RichMediaReference><RichMediaReference>["https://eu4.paradoxwikis.com/Army"]</RichMediaReference>
- 对 Myriad 的取舍：D258 只借“同一兵种在不同阶段/地形下的表现不同”和“不要让单一数值代表全部战力”的结构；**不**引入以军事科技等级线性提升 pips 的辉格式成长链（违反反辉格原则），也暂不引入全战棋式战斗宽度/方格阵型（留给后续战场层）。

### 22.3 Civ6 反骑与“克制职业被反噬”的教训

- CivFanatics 讨论：反骑兵单位（矛/长枪）虽对骑兵有克制，但对通用近战明显吃亏、成本并不低，且骑兵可绕过防区，导致反骑兵在实战中长期偏弱；玩家同时指出固定“职业克制”不应取代单位职责/地形/成本的多维取舍。<RichMediaReference>["https://forums.civfanatics.com/threads/is-anti-cav-underrated.663493/"]</RichMediaReference><RichMediaReference>["https://forums.civfanatics.com/threads/is-anti-cav-underrated.663493/page-2"]</RichMediaReference><RichMediaReference>["https://forums.civfanatics.com/threads/combat-and-promotions-in-civ-v-vs-civ-vi.661496/"]</RichMediaReference>
- 对 Myriad 的取舍：克制只做**伤害压低**（最高 45%）而非免疫或禁用；被克制单位仍是完整战斗力，仍可通过装甲/地形/数量/其它角色翻盘；同时用成本、人力、地形、克制覆盖与混编协同共同构成取舍，不让“反克制”成为唯一胜负按钮。

### 22.4 游戏平衡理论：有意义的选择与反主导策略

- Schreiber & Romero《Game Balance》相关梳理与游戏平衡综述：资源存在机会成本与“影子成本”，平衡应提供多个可行选项，避免支配策略；纯数值平衡不足以保证多样性；克制循环/反制可以提供 counter-play，但不能以“某元素完全无效”为代价；全局胜率不是唯一平衡指标。<RichMediaReference>["https://paradigmplus.itiud.org/volume1/number1/becker/"]</RichMediaReference><RichMediaReference>["https://vbn.aau.dk/ws/files/534400349/Game_Balance_Ceponis_Bragi.pdf"]</RichMediaReference><RichMediaReference>["https://dl.acm.org/doi/full/10.1145/3675807"]</RichMediaReference>
- 对 Myriad 的取舍：D258 将“可行选项”具体化为：14 个既有兵种全部有角色、克制/被克制、至少一项地形倾向与明确成本；任何兵种不得有 `damageFactor=0` 的无用状态；混编协同与克制覆盖率共同奖励多样编成，但不强制（仍保留单兵种作为有代价的极端解）。

### 22.5 军事学术：兵力使用方式与合成兵种

- Stephen Biddle 的 Modern System 研究（Military Power，2004；后续检验与 2026 综述）：战斗效能并不只由人数/技术/单件装备决定，而由 force employment——掩护、分散、小单位机动、压制、合成兵种协同及纵深预备——中介；技术是力量倍增器而非自治决定因素。<RichMediaReference>["https://www.tandfonline.com/doi/full/10.1080/14702436.2026.2672089"]</RichMediaReference>
- 用于 Myriad 的边界：Biddle 的经验样本是 20 世纪战争，不可直接套用到冷兵器/中世纪；只借“组织方式/合成兵种/地形利用能改变同等数量级的战力对比”这一可迁移原则，落到本批的 `combinedArmsBonus`、角色克制与地形修正，不引入现代技术或线性进步链。

### 22.6 随机性、确定性与可复现平衡探针

- 桌面游戏随机性研究（Seeding for Success / Measuring Randomness in Tabletop Games）：随机性过高会让技巧被噪声淹没，过低则减少变化；评价平衡需要固定种子的可复现实验/大量重复采样，种子本身会改变胜率分布。<RichMediaReference>["https://arxiv.org/pdf/2503.02686?"]</RichMediaReference><RichMediaReference>["https://tabletopgames.ai/assets/pdf/Goodman2024RandomAnalysis.pdf"]</RichMediaReference>
- 对 Myriad 的取舍：战斗内一切随机改为 `DeterministicRandom.Value01(seed, day, armyIdA, armyIdB, salt)` 派生，禁止 `UnityEngine.Random`；保留小幅初始波动（±10%/+20% 区间）与溃退概率，但同种子同输入必然复现，便于 verifier 与平衡探针。设计上不把随机当平衡手段，数值与克制关系本身即决定大部分结果。

### 22.7 对 D258 的约束（证据→设计）

1. 保留 14 个 `unitId` 与既有基础值（存档/内容兼容），新增的是数据字段（`tacticalRole/countersRole/counterStrength/armor/armorPenetration/shock/brace/cargoCapacity/terrainModifiers`）与消费逻辑，不推倒重来。
2. 克制按人力权重覆盖率折算，封顶 45%；不是 CK3 式 2:1 -90% 的硬压制，避免 Civ6 式“反制单位之外全无用”与 CK3 式单兵种堆叠。
3. 混编协同只对权重 ≥8% 的陆战角色计数，每多一个 +3%，封顶 +12%；纯海军不计，防止陪衬兵种骗加成。
4. 地形用显式 JSON 列表落地（修复旧 `terrainModifiers` 恒空），修正为乘法且限定 0.25–2.0；`cargoCapacity` 进 DTO 并随海军条目恢复（修复 800 货船变 0 的加载丢失）。
5. 伤亡按 `defense + armor` 的脆弱度差异化分配，总单位损失守恒；装甲/破甲为连续减免，破甲可抵消装甲，减免上限 60%。
6. 征兵补部署域门禁（海军仅沿海、陆军不可在水域、不混编海军与陆军进同一 Army 队列），不改变海军独立 `Navy` 架构的既有边界。
7. 验收采用纯核心 verifier（无需 Unity）覆盖数据加载、地形、装甲、克制/封顶、混编、差异化伤亡、确定性；真实 Unity/PlayMode 仍未验收（D213 收口）。

## 23. D259 兵种—文化传统/族群气质/革新联动资料落点（2027-01-02）

### 23.1 CK3：革新、传统与兵种的制度关系

- CK3 Wiki 与官方开发日志：文化革新（Innovation）是“文化掌握某项能力”的载体，可解锁特定 Men-at-Arms 或提供军事加成；文化传统（Tradition）则给文化附加风味与玩法修正，部分传统直接允许招募传统兵种/提供驻地兵种加成；文化传统上限与成本受时代、Ethos 影响。<RichMediaReference>["https://productionwiki-ck3.paradoxwikis.com/Men-at-Arms_(innovation)"]</RichMediaReference><RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/ckiii-dev-diary-27-cultures-cultural-innovations.1391886/page-18"]</RichMediaReference><RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/ck3-dev-diary-64-cultures-are-forever.1479565/page-3"]</RichMediaReference>
- 开发日志 #128（1.9 Lance）明确：Stables/Smiths/Hillside Grazing/Warrior Lodges 等建筑给驻防 MAA 加成；Horse Pastures 由“马主”传统解锁；Wootz Steel 革新给特定重装兵种加成。这说明 CK3 的“传统/革新/建筑/兵种”是显式数据链，而非单兵种数值表。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/dev-diary-128-ck3-1-9-0-lance-update.1583293/page-2"]</RichMediaReference>
- 2026-03 的平衡开发贴：官方明确把“可被建筑无限堆叠的 MAA 数量加成”（Strength in Numbers、Frugal Armorers、Seafarers）改掉，换成“不能轻易无限叠加的直白加成”（直接给征召兵加成、把 MAA 上限放回传统自身等）。玩家批评的传统“数值堆叠”与官方修正说明：文化传统给兵种加成必须**有上限、不可无脑叠乘**。<RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/dev-corner-a-small-talk-about-balancing.1912508/"]</RichMediaReference><RichMediaReference>["https://forum.paradoxplaza.com/forum/threads/why-change-the-strength-in-numbers-culture-tenet.1919621/"]</RichMediaReference>
- 对 Myriad 的取舍：承认“文化→兵种”连边有必要，但不照搬“某传统独占某兵种”的硬锁。Myriad 的 14 个既有兵种是通用战术角色（线列/重装/精锐步兵、弓弩、轻骑/冲击骑、战车、战舰、运输船），已由 `requiredInnovations` 与革新 `unlockRefs` 把关；若再叠传统硬锁，会让缺传统的文化永远无法组建基础兵种，与“大战略+世界模拟”需要所有文化都能进行基本战争相冲突。故 D259 用**有封顶的乘区**把已有传统/气质 `effects` 接到兵种上（战力 +35% 封顶、伤亡 0.5–1.5、速度 +25% 封顶），并保留传统固化时的专属/升级来源约束来修正数据侧的“传统乱刷”问题。

### 23.2 Myriad 自身数据审计（`docs/plan-v3/audit/E-culture-faith.md`）

- 审计已指出：`Traditions.json` 13 条的传统 `effects` 共 27 条**零消费者**；`exclusiveToCultureIds` 读取方 `CanCultureHold` **零调用**；`EthosDef.effects` 8 条**零消费者**；族群 `traditionIds`/`ethosId` **零读取**。D259 直接将这条链的消费端补上：`GameWorld.ResolveUnitCultureProfile` 汇总“文化自身 traditionIds + 族群 traditionIds + 文化/族群 ethosId”的 effects，`UnitCultureProfile` 处理为兵种乘区，`CombatManager`/`Army`/`ArmySchedule` 消费。
- 审计还发现 `trad_war_bands.requiredInnovations=[300]` 引用**不存在的革新 300**；本批修正为同属军事制度的 `995 军队编制`（与 `trad_valley_elite`/`trad_conqueror_legacy` 的升级链一致）。另外 10 个既有兵种在 `Innovations.json` 中没有 `unlockRefs(kind=2)`，本批补齐到各自 `requiredInnovations` 对应革新（如 111→304、203→1006、300→402、303→1008），不改变原有解锁逻辑，只让“兵种-革新”双向可查。

### 23.3 对 D259 的约束（证据→设计）

1. 不新增平行文化军力数值：只消费已有 `effects` 键 `levy/cavalry/navy/defense/warfare/combat_loss/mobility`；`trade/fertility/unity/loyalty/aggression` 等键继续留给经济、宗教、社会系统，不硬塞给兵种。
2. 映射按战术角色而非 `tier`：`levy`→线列/重装步兵，`cavalry`→轻骑/冲击骑，`navy`→战舰/运输船，`warfare`→全体，`defense`→陆战伤亡，`combat_loss`→全体伤亡，`mobility`→全军行军速度；不按时代给“后期兵自动更强”的辉格加成。
3. 所有乘区封顶并钳制（`0..+35%`、`0.5..1.5`、`0..+25%`），`warfare` 负值不会让兵种低于 1，`defense` 不影响海军，`combat_loss` 对陆海都生效；同键累加，键名大小写无关。
4. 传统固化必须检查 `CanCultureHold`、`upgradesFrom` 与互斥（含族群传统），并用 `ContentLookupAdapter.Default` 避免重复添加族群已有传统；这不改变已有初始文化的传统，只收紧“新固化”路径。
5. 验证方式：v87 纯核心验证器直接读取真实 `Units.json/Traditions.json/Ethos.json/Innovations.json/EthnicGroups.json`，断言映射、封顶、伤亡缩放、14 兵种全部被革新 `unlockRefs` 覆盖、所有传统/兵种革新引用存在、族群传统/气质引用有效、源码接线；EditMode 增 `UnitCultureLinkageTests`；全量回归与 A2 见日志。

## 24. D260 兵种分类学重设计资料落点：兵科、战术职能、装备与兵员质量分轴（2027-01-02）

### 24.1 军事组织与历史兵种分类：按“职能/装备/机动”分型，而非把“精锐”当兵种

- 美军“combat arms（战斗兵种）”按主要任务区分步兵、装甲/骑兵、野战炮兵等兵种（branch/arm）；兵种（arm）与勤务（service）是不同层级，兵种内部再按装备/战术任务分型。<RichMediaReference>["http://www.shturl.cc/5668b000345313f728fb129e2cbdc965","https://lingua.lnu.edu.ua/wp-content/uploads/2020/03/mlitary-english.pdf"]</RichMediaReference>
- 历史学通常把步兵按装备、防护与战术用途分为重步兵（密集阵线、披甲、冲击/守线）、轻步兵/散兵（机动、投射、袭扰、掩护）与投射步兵等；骑兵按机动/冲击/骑射等区分；战车是独立机动平台。<RichMediaReference>["http://www.shturl.cc/5ec9cf99915bc606e9ec40b89f639586","https://api.pageplace.de/preview/DT0400.9781472825728_A34293173/preview-9781472825728_A34293173.pdf","http://www.shturl.cc/7d040b9e927b5837d04567739bed57bf"]</RichMediaReference>
- 但这套历史分类经常把“训练/质量”混进类型名：例如桌面战棋《Ancient Battles Deluxe》把 Light Infantry 描述成“常无人训练、装备差的乌合之众”，把 Heavy Infantry 描述成“训练良好的职业步兵”，又把“Knights”列为 extra-heavy cavalry。<RichMediaReference>["https://www.relativerange.com/_files/ugd/7c7ebf_ebe9e524889c4874b4221d87add59fe7.pdf"]</RichMediaReference> 这说明“轻/重/骑士=训练好坏”的旧惯例会把装备、职能、兵员素质搅成同一轴。Myriad 不能原样照搬这种混合分类，而应把人、装备、用途拆开。

### 24.2 “精锐/禁卫/特种”是编制层的选拔、训练、凝聚与政治地位，不是兵科

- 军事社会学与战史研究把“elite（精锐）”解释为选拔、训练、凝聚、适应性与身份的结果，而不是一种新的武器职能：琼斯（Mark L. Jones, 2026）对英国第 2 独立伞兵旅的研究指出，其“精锐”来自严格志愿选拔、远高于常规部队的训练时间、个体独立作战能力与适应性；该旅仍是步兵/空降步兵，而不是“伞兵”与“精锐”并列的新兵种。<RichMediaReference>["https://journals.sagepub.com/doi/10.1177/09683445251321657"]</RichMediaReference>
- 历史上禁卫/精锐部队都附着在既有兵科上：奥斯曼禁卫军（Janissaries）是“elite infantry units / household troops”，以选拔（devşirme）、纪律与薪饷形成凝聚，其兵科仍是步兵；罗马禁卫军（Praetorian Guard）是皇帝的护卫/家兵编制；新加坡 Guards 是接受直升机/突击附加训练的步兵；英国 Household Cavalry 是执行装甲侦察/仪仗的骑兵团，被称为 elite cavalry unit——它们的“精锐”是身份、选拔与额外训练，不是兵种类型。<RichMediaReference>["http://www.shturl.cc/5723b3c6b0d12a642e441fc81bbd56ef","https://www.historytoday.com/archive/praetorian-guard","https://www.army.gov.sg/our-forces/formations/guards/","https://www.army.mod.uk/who-we-are/corps-regiments-and-units/royal-armoured-corps/household-cavalry-regiment/"]</RichMediaReference>
- 军事效能研究同样把“人员技能/动机”与“装备质量”拆开：Risa Brooks 把军事效能拆成 integration、responsiveness、skill（人员动机与基本能力）与 quality（武器装备水准）四项；小单位凝聚研究强调稳定编制、领导与信任对战斗表现的作用；Cancian (2022) 对伊拉克库尔德部队的研究表明训练（Biddle 式 modern-system 小单位机动/利用地形）能独立改变战场参与与效能。<RichMediaReference>["https://supress.sites-pro.stanford.edu/sites/supress/files/media/file/9800_Chapter_1.pdf","https://isme.tamu.edu/JSCOPE98/HOOK98.HTM","https://journals.sagepub.com/doi/full/10.1177/00220027221078332?af=R&ai=1gvoi&mi=3ricys"]</RichMediaReference>
  - 注：Cancian 的样本是现代步兵，不能直接套用到冷兵器；只能借“训练/凝聚相对装备与编制是独立维度”这一可迁移原则。

### 24.3 参考游戏：类型与经验/质量分层

- 《中世纪 2：全面战争》手册把单位类型（Light/Heavy Infantry、Spears、Missile、Light/Heavy/Missile Cavalry、Artillery）与单位经验（无 chevron / 铜 / 银 / 金）明确分开：经验是同一 unit type 上的独立成长/质量层，不是另一个 unit type。<RichMediaReference>["https://support.feralinteractive.com/docs/en/medieval2/latest/steam/manual/#!spread2"]</RichMediaReference>
- 《全面战争：战锤》学院把单位按兵科/职能分成步兵、骑兵、投射、怪兽、飞行、法师、炮兵七类；精锐/高级兵是这些类型里的高 tier/高成本单位，而不是额外一个“精锐”职能类。<RichMediaReference>["https://academy.totalwar.com/category/basics/"]</RichMediaReference>
- 《欧陆风云 4》兵种按步兵/骑兵/炮兵分型，战斗用 fire/shock/morale pips；质量由纪律、士气、军团传统、理念等全局/军队修正承担，而不是增加“精锐步兵”兵种。<RichMediaReference>["https://eu4.paradoxwikis.com/Land_fire_damage","https://forum.paradoxplaza.com/forum/developer-diary/europa-universalis-iv-development-diary-20th-of-december-2022-unit-pips-rebalance.1562834/"]</RichMediaReference>
- 《十字军之王 3》Dev Diary #18 把征召兵（levies）与常备专业兵（Men-at-Arms）分开，MaA 的“类型”决定地形/克制；MaA 本身被描述为“in many ways your elite troops”，即“精锐”首先是常备/职业化与招募来源的差别，不是 MaA 列表里的一个类型。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/ck3-dev-diary-18-men-at-arms-mercenaries-and-cbs.1357939/","https://productionwiki-ck3.paradoxwikis.com/Men-at-Arms"]</RichMediaReference>
- 批判性取舍：CK3 的 unique MaA（如 Varangian Veterans、Order Knights）会把精英色彩注入兵种模板，且 MaA 的克制/建筑叠乘导致单兵种堆叠争议（D258/D259 已讨论）；Total War 的高 tier“精锐”单位也多以独立兵种卡出现；我们不能百分百否定这些设计（它们在内容辨识度、付费/收集与可读性上有效），但 Myriad 是长时段世界模拟 + 大战略，若把“精锐”做成 unitId，会导致精锐无法由任何部队训练产生、混编协同把同职能不同质量误算成两个职能、存档里 101 与 102 永远无法互相转化。故 Myriad 保留“高装备内容”作为独立兵种（如钢甲步兵），但把“精锐”保留在编制质量层。

### 24.4 对 D260 的约束（证据→设计）

1. **三轴正交**：`UnitArmType`（兵科：步兵/骑兵/海军）、`UnitTacticalRole`（纯战术职能：LineInfantry/HeavyInfantry/MissileInfantry/LightCavalry/ShockCavalry/Chariot/Warship/Transport）、`UnitQualityGrade`（兵员质量：Militia/Recruit/Regular/Veteran/Elite）。质量不得进入 UnitTacticalRole、UnitDef 字段或 unitId 名称。
2. **移除 `EliteInfantry`**：`UnitTacticalRole` 由 9 项减为 8 项并重排；102 “精锐步兵”改名为“钢甲步兵”（对应 203 渗碳炼钢的装备升级），职能划回 `HeavyInfantry`；兵员质量不再由 data 静态写死，而由 `Army.training` 派生。
3. **精锐是编制档位不是拼合元件**：`UnitQualityRules` 把 `Army.training`（0–100）分为 5 档（20/40/60/80 与旧 `Army.GetTrainingLevel` 完全一致）；Elite 只是最高档名称。质量修正仍由连续 training 函数给出（战力 ×0.85–1.15、组织损失 ×1.0–0.5、溃退 ±0.10、追击 ×0.8–1.2），**不**给“精锐”再叠一层离散乘区，避免双重计权与阈值跳变，也避免把“精锐”做回拼合元件；跨 79→80 战力连续变化。
4. **组成（混编/克制/权重）只按职能统计**：101 与 102 同为 HeavyInfantry，权重合并、克制池合并、混编只算一个职能；防止“带一队精锐/低甲变体白拿混编加成”。质量差异通过军队 `training` 的连续修正影响战力、组织损失、溃退与追击，不改变兵种克制关系。
5. **兵科—职能一致性**：步兵职能 0..2、骑兵职能 3..5、海军职能 6..7；UnitArmType 继续服务部署域（海军仅沿海）与骑兵侦察等既有消费者；不修改 `UnitCategory` 运行时类别。
6. **反辉格与 tier 边界**：`tier` 仅保留为内容/装备代际元数据，不直接产生战力；战力来自装备数值（armor/penetration/shock/brace 等）与职能/地形/克制，102 的数值优势解释为渗碳炼钢装备而非“精锐=自动更强”。
7. **验证方式**：v88 纯核心直接读取真实 `Units.json`/`Traditions.json`/`Ethos.json`，断言 8 职能/5 质量档/14 条兵种映射与兵科一致、101+102 权重与混编合并、Laethis/steppe 文化加成对 102 的新归属、质量阈值与连续修正、Army/CombatManager/GameWorld 源码接线；v86/v87 同步更新并回归；全量回归 + A2 + EditMode 新增 `UnitQualityRulesTests`。真实 Unity 编译/PlayMode 仍未验收（D213）。

## 25. D261 军队特质/修正与专门兵种（山地兵）资料落点（2027-01-02）

### 25.1 专门兵种不是“文化传统加成”的替代品，而是额外的地形/制度特化

- 美军《FM 3-97.6 Mountain Operations》明确指出：陆军部队并不例行山地环境训练（"Army units do not routinely train for operations in a mountainous environment"），山地作战可能需要**专门装备、专门训练与高山适应（acclimatization）**；同时山地环境对人员、装备能力与地面机动有极大影响，补给/机动极难。<RichMediaReference>["https://libertas.mobi/library/get/88/pdf/"]</RichMediaReference>
- 《FM 3-97.61 Military Mountaineering》把登山技能分为 Basic/Assault Climber/Mountain Leader 等级，强调这是需专门课程与认证的技能体系，而不是文化传统式的全民小加成。<RichMediaReference>["https://files.trex-arms.com/pdf/army/legacy/fm/fm_3-97-61_2002-01.pdf"]</RichMediaReference>
- 美军第 10 山地师（10th Mountain Division, 1940–45）研究显示：山地部队的形成依赖志愿者的滑雪/登山经验筛选、Camp Hale 的集中训练、专门冬季装备与山岳作战条令（DOTMLPF 的 doctrine/organization/training/materiel 全链条改革）；同时山岳战历史资料指出山地补给、道路、驮畜/人背运输与炮兵/车辆使用受限——专门化既有集中收益，也有后勤/装备代价。<RichMediaReference>["https://www.govinfo.gov/content/pkg/GOVPUB-D110-PURL-gpo141718/pdf/GOVPUB-D110-PURL-gpo141718.pdf","https://api.pageplace.de/preview/DT0400.9781849088091_A26650704/preview-9781849088091_A26650704.pdf"]</RichMediaReference>
- 对 Myriad 的约束：
  - 文化传统/气质（D259）是**文化层、全域、小幅**加成（如 Laethis `levy +0.15` 对 101/102 在所有地形生效）；
  - 专门兵种（如山地战专精）是**军队编制层、集中、带地形条件与代价**的特质（山地 +25% 战力/+15% 速度/-20% 补给；非山地 -10% 战力/-5% 速度/+5% 补给）；两者是不同层、不同粒度，应相乘而非互相合并。
  - 用户明确要求编制保持“人口块”形式，不细化到团/营（“营团式”过于复杂、优化不便）。因此特化挂在整支 `Army`（`unitCounts` 仍为 unitId→100 人块），不引入团/营实体；需要“只有一部分是山地兵”时拆成不同军队，未来再评估 per-regiment 下沉。

### 25.2 长期（永久）vs 短期（临时）修正：游戏与规则先例

- CK3 的 Modifiers 同时存在永久修正（如事件获得的 Miraculous Tonic +1 Prowess 等）和带持续时间的临时修正（如临时王朝修正 Ardent Dynasty 持续 30 年、Northern Chapel 50 年等），并区分修正、特质（Traits）与事件临时状态；说明“长期身份/制度 vs 短期状态”在角色/国家层是成熟分层。<RichMediaReference>["https://ck3.paradoxwikis.com/index.php?diff=cur&oldid=32709&title=Modifiers","https://ck3.paradoxwikis.com/index.php?title=Modifiers&veaction=edit&section=13","https://ck3.paradoxwikis.com/index.php?diff=cur&mobileaction=toggle_view_mobile&oldid=11077&title=Traits"]</RichMediaReference>
- EU4 的修正体系把大量军队修正如士气、纪律、补给消耗、损耗等与地形/临时条件分开结算，并明确修正有 additive/multiplicative 类型；其 Wiki 同时列出强制行军等以机动/损耗为代价的机制。说明“修正有明确叠加方式与上限、临时状态有持续/代价”是必要规范。<RichMediaReference>["https://eu4.paradoxwikis.com/index.php?title=Modifier_list&unhide=1","https://eu4.paradoxwikis.com/index.php?action=edit&title=Army"]</RichMediaReference>
- 批判性取舍：CK3 的临时修正多以“年”计，而 Myriad 的战役/行军尺度以日计，短期修正用 `remainingDays` 逐日倒计时更贴合日结；EU4 的全局 idea/国家修正多是全国性，Myriad 这里把永久特质挂在**单支军队**上，避免“一次选择=全国永久叠乘”。同时不引入“可重复叠层同类修正”（刷新取 max 而非相加），防止无限叠乘。

### 25.3 对 D261 的约束（证据→设计）

1. **三轴互不混淆**：文化传统（`UnitCultureProfile`，全域小乘区，≤+35% 战力）、兵员质量（`UnitQualityRules`，连续 training）、军队特质/修正（`ArmyModifierRules`，集中/地形条件/有代价）各自独立 API、独立字段；最终战力按层相乘（兵种×克制×地形 × 文化 × 质量 × 军队特质/修正 × 军队状态）。
2. **长期/短期分离**：`Army.traitIds`（长期，不随日递减，槽上限 3、专门兵种槽 1）与 `Army.temporaryModifiers`（短期，带 remainingDays，每日 -1，到期移除，最多 8 个，同 id 刷新取 max 不叠层）；两者共用 `ArmyModifiers.json` 的定义模式（基础三项 + 地形覆盖）。
3. **山地战专精**：`mountain_specialist`（长期、`isSpecialization=true`）基础为 Plain/Forest/Desert 等非山地的 -10% 战力/-5% 速度/+5% 补给；Mountain 覆盖为 +25% 战力/+15% 速度/-20% 补给。数值远大于文化传统的全域小加成，但代价明确、上限受 ±40% 钳制。
4. **通用长期教范示例**：`combined_arms_doctrine`（协同战法，非专门兵种，+5% 战力）展示长期槽不只服务地形特化；短期示例 `forced_march`（20 日，-10% 战力/+20% 速度/+25% 补给）、`victory_fervor`（15 日，+10% 战力）、`camp_fever`（30 日，-15% 战力/-10% 速度/+5% 补给）。
5. **保持人口块**：不新增团/营（regiment/battalion）实体、不给 `unitCounts` 增加 per-block 质量或特质字段；特质只存 Army 层，存档以 `traitIds` + 平行数组 `temporaryModifierIds/temporaryModifierDays` 写入 `ArmySaveData`，旧档缺字段安全为空。
6. **验证方式**：v89 纯核心读取真实 `ArmyModifiers.json` 与 `Units.json/Traditions.json/Ethos.json`：目录/JSON 一致性、槽位与刷新/到期规则、地形覆盖与 ±40% 钳制、文化×特化数值对比、Army/ContentDefinitionIndex/存档源码接线；EditMode 新增 `ArmyModifierRulesTests`；全量回归与 A2 见日志。

## 26. D262 军务修正体系（全地形长短期/术语/成本与设计原则）资料落点（2027-01-02）

> D261 只落地了山地一例；D262 按用户“山地只是例子”“地形可以有长期和短期两种”“名字不必叫特质”“按大宪章全流程并重新规划前两轮未完成项”的要求，补齐资料、术语、数据、获取与验证。

### 26.1 地形不是单例：八个地形环境都有“准备/熟悉”决定优劣的证据

- 美军 ATP 3-21.8 的 OAKOC 地形分析明确：**地形与天气本身不会偏袒任何一方，除非一方更有所准备（better prepared）或更熟悉（more familiar）该环境**；地形分析按观察与射界、接近路线、关键地形、障碍、掩蔽与隐蔽展开。<RichMediaReference>["https://infantrydrills.com/fm-3-21-8/appendix-a-planning/a-52-observation-and-fields-of-fire/"]</RichMediaReference>
- ATP 3-34.80 把地形分析定义为研究地形属性及其随时间/天气的变化，要求把气候（当前与预报天气）、自然与人工特征、装备与部队能力一起纳入分析——这是 D262 把地形修正分为“常设（长期训练/编制/装备）”与“临时（短窗口适应/准备）”的军事地理依据。<RichMediaReference>["https://files.trex-arms.com/pdf/army/atp/atp_3-34-80_2024-03.pdf"]</RichMediaReference>
- **山地**（D261 沿用）：FM 3-97.6 指出陆军部队不例行山地训练，山地行动需要专门装备、专门训练与高山适应，且山地严重限制机动与补给；FM 3-97.61 与第 10 山地师史显示山地兵来自选拔、集中训练、专门装备与条令改革，同时补给/道路/车辆受限。<RichMediaReference>["https://libertas.mobi/library/get/88/pdf/","https://files.trex-arms.com/pdf/army/legacy/fm/fm_3-97-61_2002-01.pdf","https://www.govinfo.gov/content/pkg/GOVPUB-D110-PURL-gpo141718/pdf/GOVPUB-D110-PURL-gpo141718.pdf"]</RichMediaReference>
- **森林/丛林**：FM 90-5《Jungle Operations》把中暑列为未适应丛林者的主要风险，并强调丛林作战需要专门训练与适应；MCTP 12-10C 指出红树林/沼泽限制机动到步行或小船、观察与射界有限、隐蔽极好、车辆几乎无法通行。<RichMediaReference>["https://irp.fas.org/doddir/army/fm90-5.pdf","https://tiles.fortitak.com/manuals/mctp-12-10c.pdf"]</RichMediaReference>
- **沙漠**：FM 90-3《Desert Operations》把水与燃料补给列为沙漠作战的关键约束，不习惯的士兵在最初数日需要额外盐分；ATP 3-90-99 指出沙漠中的水源、山口、高地与稀有道路常是关键地形，水补给 logistics 决定作战半径。<RichMediaReference>["https://xyzzy.info/documents/military/MCWP%203-35.6%20Desert%20Operations.pdf","https://bits.de/NRANEU/others/amd-us-archive/FM90-3(77).pdf","https://tiles.fortitak.com/manuals/atp-3-90-99.pdf"]</RichMediaReference>
- **河流/河网**：美国内战、第二次塞米诺尔战争到越战都反复出现“河上舰队+登陆部队”的专门化：第二次塞米诺尔战争论文记载了河上伏击与舟艇战术的形成；越战 Mobile Riverine Force 需要陆军-海军联合、专门船只与内河作战程序、火力支援与后勤；第 15 工兵营战史记载湄公河三角洲 2400 km 可航水道、4000 km 运河、三分之一为沼泽/森林，水网决定机动与补给。<RichMediaReference>["https://stars.library.ucf.edu/cgi/viewcontent.cgi?article=4256&context=fhq","https://www.abmc.gov/news-events/news/remembering-vietnam-war-50-years-later-u-s-mobile-riverine-force-succeeds/","http://15thengineer.50megs.com/rivhist_chp1.htm"]</RichMediaReference>
- **湿地/沼泽**：越战档案《Operations in Swampy and Inundated Areas》记载红树林沼泽无道路、潮汐变化使水深 1–3 m、只能小船/步行、需特殊两栖/涉水装备与持续疾病防护；MCTP 12-10C 说明稻田/沼泽徒步需涉水踩泥、车辆难行。<RichMediaReference>["https://vva.vietnam.ttu.edu/images.php?img=/images/1353/13530114001c.pdf","https://tiles.fortitak.com/manuals/mctp-12-10c.pdf"]</RichMediaReference>
- **要塞攻坚**：Vauban 的攻城术被军事工程史视为专门化艺术：平行壕、接近壕、跳弹射击、攻城炮兵与工程测绘使围攻从“碰运气”变成可预测、可计划但耗时且后勤密集的体系；《Musée du Génie》与 Osprey 研究均强调其专门训练/工程与代价。<RichMediaReference>["https://www.musee-du-genie-angers.fr/fpdb/19655451-1-considerationsautourdelaguerredesiege.pdf","https://api.pageplace.de/preview/DT0400.9781849080415_A26651927/preview-9781849080415_A26651927.pdf"]</RichMediaReference>
- **两栖**：1933–34 年美军陆战队在 Quantico 停课集中编写《Tentative Manual for Landing Operations》，系统化船到岸运动、海军炮火支援、空中支援、滩头与后勤；发展专门登陆艇（Higgins boat）、两栖牵引车与每年 Fleet Landing Exercises，说明两栖是专门装备+训练+条令的高风险作战，非临时渡河。<RichMediaReference>["https://www.npshistory.com/publications/wapa/npswapa/extContent/usmc/pcn-190-003115-00/sec1.htm","https://www.usni.org/magazines/proceedings/1947/november/u-s-marine-corps-author-modern-amphibious-war","https://www.historynet.com/hit-the-beach/"]</RichMediaReference>
- **平原/开阔地**：FM 101-5 地形判断把开阔地、道路网、河流、沼泽、森林与起伏的影响按观察/射界/掩蔽/障碍/通信五项评估，并指出机械化/装甲部队需要开阔地机动、步兵在障碍地形更少受限制；FM 34-130 把机动走廊、接近路线与关键地形视为地形分析核心。<RichMediaReference>["https://www.ibiblio.org/hyperwar/USA/ref/FM/FM101-5/FM101-5-II.html","https://webapp1.dlib.indiana.edu/virtual_disk_library/index.cgi/1304387/FID938/ACROREAD/CHAP2.PDF"]</RichMediaReference>
- 结论：Myriad 的 8 个 `TerrainTacticType`（Plain/Forest/Mountain/River/Wetland/Desert/Fortress/Amphibious）各自对应可辨识的作战环境与专门准备；D262 为每个地形提供一条**地形专精（长期）**与一条**地形适应（短期）**，而不是只做山地。

### 26.2 短期地形适应的时间尺度：生理适应 1–2 周、停止暴露后衰减

- 运动医学/军队体能综述：US Army 建议约 2 周每日热暴露（约 2 h/d）以获得热适应，系统综述与共识推荐 1–2 周、每天 60–120 min；停止热暴露后约 2.5%/天衰减，好处约保留 1 周、约 1 个月内基本消失。<RichMediaReference>["https://pmc.ncbi.nlm.nih.gov/articles/PMC10176841/","https://journals.physiology.org/doi/full/10.1152/physrev.00038.2020#B215R"]</RichMediaReference>
- 高原适应：美军 TB MED 505/Wilderness Medical Society 建议 >3000 m 每天上升 ≤500 m、逐步提高睡眠海拔；间歇性常压低氧约 12 天可产生心肺适应（Ghaleb 等）。冷/热适应也以约 10–14 天为常见训练窗口。<RichMediaReference>["https://pmc.ncbi.nlm.nih.gov/articles/PMC10176841/"]</RichMediaReference>
- 对设计约束：
  - 地形适应默认 **14 天**（贴合 1–2 周窗口），只占 1 个地形适应槽，离开偏好地形**零效果、零额外惩罚**；
  - 与长期地形专精可以同时存在（如山地专精 + 沙漠适应），但三项合计受 ±40% 封顶；
  - 为可读性（UI 一眼看懂剩余天数与确定到期），D262 用**离散剩余天数**而非每日 2.5% 连续衰减；这是对生理学的刻意简化，换取无隐藏乘区与工具提示可审计（见 26.4），记录在案。

### 26.3 术语与分类：为什么改叫“军务修正 / 常设教范 / 临时军况”

- 用户指出不必叫“特质”（RPG 角色 trait 的语义会误导：军队的长期能力来自训练、装备、条令与编制投入，不是角色天赋）。D262 统一为：
  - 总称 **军务修正（Army Modifiers）**：沿用代码 `ArmyModifier*` 的中性名；
  - 长期（永久）：**常设教范（Doctrine）**——含“地形专精”（isSpecialization，占唯一地形专精槽）与“通用教范”；
  - 短期（带天数）：**临时军况（Condition）**——含“地形适应”与强行军/士气高涨/营中疫病等。
- 依据：军事术语中 doctrine 指条令/作战教范与训练制度，能覆盖 FM 3-97.6 式山地训练、FM 90-5 丛林作战、两栖 landing doctrine 等长期制度化能力；condition 则更贴合临时状态/战场条件。游戏先例：CK3 的 Modifiers/Traits 并存、EU4 的 modifier 分永久/有期限，D261 已研究；D262 采用“军务修正”而非“特质”，避免与角色特质 `CharacterData.traits`/`traitIds`（RPG 层）重名冲突，也便于未来 UI/Mod 制作者区分角色特质与军队修正。
- 兼容：D261 存档字段 `traitIds`/`temporaryModifierIds`/`temporaryModifierDays` 保留为只读回退字段；新档写 `doctrineIds`/`conditionIds`/`conditionDays`，旧档读档自动迁移。

### 26.4 游戏设计基本原则：取舍、情境、可读性、封顶与反支配策略

- **取舍（trade-off）**：Sid Meier 的 GDC 2012 总结“有趣的选择”须有取舍、与情境互动、让玩家表达风格，并区分短期与长期效应；没有代价的选项是无效选择。<RichMediaReference>["http://www.shturl.cc/1c74fa28fcb848bdbf610992d861f404","http://www.gamelook.com.cn/2018/10/341165/"]</RichMediaReference>
  - D262 的体现：地形专精在偏好地形集中加成，但在其他 7 个地形承受基础代价；教范槽 3（1 地形专精 + 2 通用教范）而通用教范有 4 个（协同/辎重/就粮/疾行），必须在“战力/补给/速度”之间取舍；地形适应槽只有 1 个且须国库 30 采购，面对不同战区只能选一个；国库与训练度门槛使“立刻采用最强教范”不是无成本。
- **情境与反支配**：地形修正按当前地形解析，没有永久全地形最优项；`Fortress` 专精 + 攻坚准备恰好到 +40% 封顶但仍要放弃其他地形专精与其他地形适应；`logistics_doctrine`/`foraging_doctrine` 省补给但降机动/战力，避免“数值越高越好”的单轴答案。
- **可读性/工具提示与规则同源**：Stormbinders 的开发日志强调 tooltip 必须反映真实规则，短提示给结论、长提示给当前数值/持续时间/缩放，二者与机制共用数据；Paradox Tinto Talks 也强调嵌套 tooltip、百分号/数值来源与透明化。<RichMediaReference>["https://www6.slitherine.com/news/stormbinders-dev-diary-13-refining-combat-tooltips-and-progression","https://forum.paradoxplaza.com/forum/developer-diary/tinto-talks-77-20th-of-august-2025.1856053/page-5"]</RichMediaReference>
  - D262 增加 `ArmyModifierRules.Describe(def, terrain)`，直接由同一 `Resolve` 数值生成中文说明（如“山地战专精（常设教范·地形专精） 战力+25% 速度+15% 补给消耗-20%”）；增加 `ScoreModifier`/`RecommendDoctrine`/`RecommendCondition` 供 UI 排序与确定性 AI 调用，避免文案/评分各自硬编码。
- **乘算一致性与上限**：Tinto Talks #105 把地形/植被惩罚改为乘法进入效率分母而非与其他加成加算，理由是“山就是山，不因道路多好而改变”；Myriad 对应为：文化层（UnitCultureProfile 全域小乘区）、质量层（UnitQualityTraining 连续乘区）、军务修正层（本层内加算后封顶 ±40%，层间相乘），各层职责与上限明确、不会互相污染。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/tinto-talks-105-22nd-of-april-2026.1918289/"]</RichMediaReference>
- **数据驱动与可扩展**：23 条定义全部来自同一 JSON，新增地形/Mod 只要给 id、偏好地形、覆盖项与成本/门槛，不改代码；`ContentDefinitionIndex` Base→Mods 覆盖；字段校验写入 D262 文档与 v90。

### 26.5 D262 设计映射（证据→机制）

1. 8 地形 × (专精 + 适应) = 16 条地形军务修正；4 条通用教范；3 条通用军况（沿用强行军/士气高涨/营中疫病）；共 23 条。
2. 地形专精（常设教范，isSpecialization）：偏好地形强加成、其他地形基础代价；槽 3 中仅 1 个地形专精；成本 120、训练门槛 40。
3. 地形适应（临时军况，14 天）：仅偏好地形给小幅加成，离地形零效果；只占 1 个地形适应槽；成本 30、无训练门槛，可单独采购，也可由事件直接 `ApplyCondition`。
4. 通用教范（4 条，成本 80、训练门槛 30）：协同战法（+5% 战力）、辎重教范（速度 -5%、补给 -12%）、就粮教范（战力 -4%、补给 -10%）、疾行教范（战力 -3%、速度 +10%、补给 +8%）；3 个教范槽中的 2 个通用槽形成 4 选 2 的取舍。
5. 临时军况总槽 8，但同一时间只能有 1 个地形适应；同 id 刷新取 max，不叠层；日结 `TickConditions` 到期移除。
6. 获取入口：`Army.TryAcquireDoctrine(RealmData, id, out reason)` 与 `TryAcquireCondition(RealmData, id, duration, out reason)` 检查训练门槛/槽位/国库并经 `RealmTreasury.TrySpend` 扣款；失败不扣款；`camp_fever`（成本 0）不可主动采购，只能事件/战斗施加以保留负面事件语义。
7. 地形识别补全：`Army.GetTerrainTacticType` 新增 `!tile.isLand`→Amphibious、`tile.isRiver`→River（`exists` 守卫避免测试默认 TileData 误判），使 8 个地形在战斗/日结/行军路径中实际可达。
8. 未完成项重规划见 `docs/plan-v3/D262_ARMY_MODIFIER_SYSTEM.md` 第 6 节。

## 27. D263 地形类别映射、设防情境、季节封冻与百年地质资料落点（2027-01-02）

> 本节修正 §26 中的两处概念错误并以 D263 为准：① 要塞/城防不是自然地形，已从地形枚举移出为 `ArmyModifierContext.Fortified` 作战情境；② “两栖”不是地形，已改为 `Coast`（海岸/水域）类别，并覆盖全部 92 个生物群系到 9 个 `TerrainCategory` 的显式映射。历史记录保留在 §26，供追溯 D262→D263 的演进。

### 27.1 问题盘点与资料选取顺序

- 用户指出：**“要塞不是地形”**、**“地形也能算是一种类别映射，毕竟我们的生物群系应该有 100 多种”**、游戏本来要搞**地形变化**（可能接入正在规划的地质变迁）、需要类似 **EU5 河流湖泊结冰**的机制，并要求按自身多类型定位（大战略策略 + 世界模拟 + 上帝模拟 + 模拟经营 + RPG）盘点现有模块后再决定查什么；参考重心仍以 CK3/DND/博德之门等 RPG 相关作品为主，EU4/Stellaris/Victoria 3/通用设计作补充，批判性借鉴，不照搬缺陷也不百分百否定被诟病之处。
- 现行代码盘点：`BiomeType` 与 `Biomes.json` 为 **92 条**；`TileData` 已有 `isLand/isCoast/isRiver/elevation01/slopeDegree/annualPrecipMm`、`buildingLevels[3]`（城防/要塞等级，与 DetectionContactService 同源）；`PlanetaryTerrainGenerator` 已有 `SphericalVoronoi` 板块网格与 `plateBoundary`；`PlanetClimateSimulator.UpdateForSeason` 已按季重建气候但缺冰雪相位；`RiverAvulsion` 已做改道但未把水文变化送入气候脏块；`GameWorld.RegisterSimulationSchedules` 已有 LongTerm 年调度的先例。
- 结论：D263 只解决“地形概念 + 类别映射 + 季节封冻 + 地质变更第一步（百年陆地高程演化）”，不把海平面变化、板块漂移方向/速度伪装成已完成，明确列入 P7.5 后续。

### 27.2 军用地形分类：按自然地理/通行性分类，不把人工设防当地形

- 美军 FM 34-130《Intelligence Preparation of the Battlefield》第 2 章把地形分析拆为 OCOKA/地形因子（观察、掩护、障碍、通道、关键地形），分类对象是自然地貌与通行环境，而非“城堡”这类人工工事。<RichMediaReference>["https://www.globalsecurity.org/military/library/policy/army/fm/34-130/ch2.htm"]</RichMediaReference>
- NATO STANAG 2515 (2009) 地形/障碍分析条令与 NPS 地形分类说明同样把地形按起伏、相对高差、地表覆盖与通行性归类，人工障碍另列。<RichMediaReference>["https://nsiteam.com/social/wp-content/uploads/2017/09/NATO-STANAG-2515-2009.pdf","https://www.nps.gov/articles/000/terrain-classification.htm"]</RichMediaReference>
- 对设计约束：
  - 地形类别只表达自然地理与通行环境，共 **9 类**（Plain/Forest/Mountain/River/Wetland/Desert/Hill/Cold/Coast）；`River` 是水文覆盖（没有群系直接映射 River，运行时 `isRiver` 优先），`Coast` 覆盖海洋/湖泊/岛屿/礁/河口/极端寒水等水域—海岸环境；
  - 92 个生物群系通过显式映射归入 8 个陆域/海岸类别（Plain 21、Forest 10、Mountain 5、Wetland 9、Desert 11、Hill 6、Cold 7、Coast 23），`Biomes.json` 的 `terrainCategory` 可被 Mod 覆盖，代码 `TerrainCategoryRules.ClassifyBiome` 为同值兜底（v91 逐条核对 92 条相等）；
  - **设防/攻城是正交情境**：`TerrainCategoryRules.IsFortified(buildingLevels)` 与 DetectionContactService 同源（`buildingLevels[3] > 0`），映射 `ArmyModifierContext.Fortified`；`siege_specialist`/`siege_adaptation` 只在 Fortified 生效，野外零效果、零“离场惩罚”，并且不占地形专精槽/地形适应槽（攻坚专精单独 1 槽，但仍占 3 个教范槽之一）。

### 27.3 EU5 冬季与水体封冻：三层分离 + 封冻可通行但有代价

- Paradox Tinto Talks #28（2024-09-11）介绍 EU5 冬季系统：冬季长度从 3–7 天到 3–7 个月不等、平均约 3.4 周；**严冬海域结冰**，船只无法穿过/绕过封冻区，军队可跨冰面，解冻时仍留在海上的军队约一半兵力损失；**普通冬季河流可能结冰**允许军队过河；大山在普通/严冬封路。EU5 Wiki《Winter》同样说明海区封冻阻断船只、冻河可通行、解冻有风险。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/tinto-talks-28-11th-of-september-2024.1597047/","https://eu5.paradoxwikis.com/Winter"]</RichMediaReference>
- Tinto Talks #2（2024-02-07）明确 EU5 把 **Climate / Topography / Vegetation** 三层分开，气候/植被不混进地形定义；EU5 Wiki《Terrain》也按地形与植被/气候分列。<RichMediaReference>["https://forum.paradoxplaza.com/forum/developer-diary/tinto-talks-2-7th-of-february-2024.1549650/","https://eu5.paradoxwikis.com/Terrain"]</RichMediaReference>
- 批判性借鉴（不照搬、不百分百否定）：
  - **保留**：季节温度相位→水体封冻→通行方式切换（船/冰面/渡河）的因果链。Myriad 用 `CryosphereRules` 的 0–1 冰盖连续量 + 0.5 阈值封冻，河/湖/海不同冰点（−2.5/−0.5/−1.8℃），冻结 0.05/日慢于融解 0.08/日（对应冰物候滞后），并叠加大气陆地积雪独立推进；年均温 >6℃ 的海洋即使寒潮短时低于阈值也不封冻（海洋热容量）。
  - **改造**：EU5 的“解冻滞留海上损失约一半兵力”是宏观概率事件；Myriad 当前只把封冻接入 `TerrainConditions.CrossingMultiplier`（冰面 0.2、冰湖 0.25）、`TransportUnit`（冰面慢行 0.15，不再强制船）、`BarrierSystem`（封冻河流无路 1.15 替代 1.5），不引入无提示的半数兵力蒸发；后续若加解冻滞留损耗，必须做成显式事件/可预告风险并纳入 P7.5 规划，不在 D263 伪造。
  - **拒绝**：不把“冬季/气候”塞进 `TerrainCategory` 枚举（避免地形、气候、植被三层混杂）；季节只是地形/水面状态的时间相位输入。

### 27.4 河冰/湖冰/海冰物候与冰面交通：冰点、累积—消融与冰路

- 河冰与湖冰/海冰物理不同：流动水体扰动与热容量导致河冰封冻条件更严、冰盖增长慢于消退；USGS 冰情资料与休斯顿大学《River Ice Processes and Phenomena》概述了河冰形成、封冻、破裂与解冻过程。<RichMediaReference>["https://water.usgs.gov/osw/ice/","http://civilengineering.egr.uh.edu/files/2012/11/River-Ice-Processes-and-Phenomena.pdf"]</RichMediaReference>
- 湖冰/海冰物候与气候驱动的封冻—解冻周期有大量观测研究（MDPI Land 10(2):122；Limnology & Oceanography 2020；Environmental Research Letters ad1714；PNAS 0902120106；PubMed 30395022；Springer s11434-013-0020-1；Reviews of Geophysics 2018RG000604）。<RichMediaReference>["https://www.mdpi.com/2073-445X/10/2/122","https://aslopubs.onlinelibrary.wiley.com/doi/10.1002/lno.11473","https://iopscience.iop.org/article/10.1088/1748-9326/ad1714","https://www.pnas.org/doi/10.1073/pnas.0902120106","https://pubmed.ncbi.nlm.nih.gov/30395022/","https://link.springer.com/article/10.1007/s11434-013-0020-1","https://onlinelibrary.wiley.com/doi/10.1029/2018RG000604"]</RichMediaReference>
- 冰面作为交通通道的现实与历史依据：NWS 冰安全/冰路指南、FHWA 冰路桥梁研究、WSDOT/NPS 冰路说明，以及历史上冰面行军/海战案例（Wikipedia《Battle of Lake Peipus》《Ice march on Kronstadt》）说明“封冻水面可通行但存在解冻风险”。<RichMediaReference>["https://www.weather.gov/lmk/ice","https://www.fhwa.dot.gov/publications/research/infrastructure/structures/97148/icf1.cfm","https://www.wsdot.wa.gov/transportation-commission/ice-roads/","https://www.nps.gov/articles/000/ice-roads.htm","https://en.wikipedia.org/wiki/Battle_of_Lake_Peipus","https://en.wikipedia.org/wiki/Ice_march_on_Kronstadt"]</RichMediaReference>
- 对设计约束：
  - 冰盖/积雪以“当前值→目标值 + 日速率”确定性推进，目标由当季温度相对冰点/2℃ 雪线决定；不依赖 Random、可存档、可 tooltip 解释；
  - 封冻水面只改变通行方式与成本，不改变地形类别本身（`Classify` 不看 `waterFrozen`）；`TerrainConditions` 携带 `IsWaterFrozen/IceCover01/SnowCover01/CurrentTempC/IsLake` 供战斗/移动/UI 消费；
  - 内陆湖由 `SeaLandGenerator.RecalculateSeaConnectivity` 判断水体连通组是否接触地图边界（不触边即湖），才可用湖冰冰点；外部水体为海。

### 27.5 长期地貌：抬升、侵蚀、沉积的百年标量模型（P7.5 第一步）

- 河流侵蚀/沉积与坡面过程：BCcampus Open Text《Physical Geology》14.3 Stream Erosion and Deposition 说明侵蚀、搬运、沉积与坡度/流量/流速关系；Elsevier《Treatise on Geomorphology》/相关综述讨论构造抬升、气候降水与侵蚀的耦合。<RichMediaReference>["https://opentextbc.ca/geology/chapter/14-3-stream-erosion-and-deposition/","https://www.sciencedirect.com/science/article/pii/B9780128182675000013"]</RichMediaReference>
- 气候/海平面长期变化：IPCC AR6 WGI Chapter 2 与 Reviews of Geophysics 2019RG000645 给出海平面、冰盖与长期气候变率证据；这些是 P7.5 后续“海平面变化”的依据，但 D263 未实现。<RichMediaReference>["https://www.ipcc.ch/report/ar6/wg1/chapter/chapter-2/","https://agupubs.onlinelibrary.wiley.com/doi/10.1029/2019RG000645"]</RichMediaReference>
- 对设计约束：
  - `GeologicalChangeRules` 只在 100 年 `EpochYears` 纪元步进：板块边界抬升 0.0015/百年、坡度×降水侵蚀最多 0.0007/百年、低地（elevation<0.45）河流沉积 0.0004/百年；高程钳 [0.02,1]；
  - `GeologicalDynamics.ApplyEpoch` 只改陆地 `elevation01`，把变化 ≥`ClimateDirtyDelta`(0.0005) 的地块交给 `_worldMapSimulation.MarkClimateDirty`，由既有 dirty 机制重算气候/群系；`TerrainCategoryRules` 实时重新分类，地形类别自动跟随高程变化传播；
  - 可读性与守恒：不逐日改全图，不一次改写全部气候；`plateId`/`plateBoundary` 由原 `SphericalVoronoi` 网格写入供后续板块漂移/速度扩展；
  - **明确未实现**：海平面变化、板块漂移方向/速度、造山带侧向迁移、冰川/河流改道耦合长期演化均保留在 P7.5 后续阶段，D263 不声称完成全部 P7.5。

### 27.6 游戏设计原则与 CK3/DND/BG3 批判性借鉴

- CK3 的架构仍是大战略/RPG 混合的重要参考，但社区长期批评其**事件刷屏、事件与玩家当前处境脱节、重复事件破坏代入感**；D263 不借此否定 CK3 的“角色/关系/修正驱动”机制，而是要求新系统（地形、封冻、地质）只做**可解释的状态与因果**，不为了“有事发生”而堆无来源随机事件。后续事件系统可借鉴 CK3 的触发/权重/角色条件，但必须用冷却、情境过滤与可读原因避免刷屏（见研究笔记 §24–§26 的事件层约束）。
- BG3 的 **red check 读档焦虑**与 D&D bounded accuracy 的争议说明：高随机检定会放大读档动机、数值压缩也会带来成长感问题。D263 的地形/封冻/地质都不掷骰、不藏乘区，所有结果可由地形类别、温度、冰盖与高程公式复算；TRPG 检定仍只在规划/事件层使用，不污染地形规则。
- 策略游戏地形“可被打破”与复杂系统可理解性：Paradox 想让 EU5 地形系统可被玩家打破、而非永久固定；Robin Meyer 讨论游戏“可能的与挑战的”空间，Federico Chopin 的“游戏设计化学”强调机制元素组合与反馈循环。<RichMediaReference>["https://www.pcgamer.com/games/strategy/paradox-boss-wants-players-to-be-able-to-break-europa-universalis-5s-terrain-system/","https://robin-meyer.medium.com/the-possible-and-the-challenging-6e7f49d4a0e1","https://www.gamedeveloper.com/design/the-chemistry-of-game-design"]</RichMediaReference>
  - D263 用 92→9 类别映射避免“92 个地形枚举”造成规则/UI/平衡不可维护，同时保留每个群系的细微差异（群系字段仍被气候、生态、移动等系统使用）；设防独立成情境，使同一地形“野战/攻城”两种玩法可读且不互相污染。

### 27.7 D263 证据→机制映射

1. 92 群系 → 9 类 `TerrainCategory` 显式映射（`Biomes.json terrainCategory` + `TerrainCategoryRules.ClassifyBiome` 双份同值，v91 逐条核对）；`River` 仅由水文覆盖，`Coast` 覆盖水域/海岸；Mod 可覆盖 `terrainCategory`。
2. 要塞移出地形：`ArmyModifierContext { Field, Fortified }` + `TerrainCategoryRules.IsFortified(buildingLevels[3]>0)`；`siege_specialist`（+30% 战力，−10% 补给，仅设防生效）与 `siege_adaptation`（+10% 战力，−8% 补给，14 天）；不再有 `fortress_specialist`/`fortress_adaptation`。
3. 军务修正由 23 条扩为 **27 条**：9 地形专精（新增 `hill_specialist`/`cold_specialist`/`coast_specialist`）+ 9 地形适应（新增 `hill_adaptation`/`cold_adaptation`/`coast_adaptation`）+ 4 通用教范 + 3 通用军况 + 2 攻坚情境；槽位 `MaxDoctrines=3`、`MaxSpecializations=1`、`MaxFortificationSpecializations=1`、`MaxConditions=8`、`MaxTerrainAdaptations=1`。
4. 封冻：`CryosphereRules` 季节温度、河/湖/海冰点、0–1 冰盖、0.5 封冻阈值、冻结/融解滞后、陆地积雪；`PlanetClimateSimulator.UpdateForSeason` 逐季推进并写入 `TileData.currentTemp/iceCover01/waterFrozen/snowCover01`；`TerrainConditions`/`TransportUnit`/`BarrierSystem` 消费封冻状态；`SeaLandGenerator` 判定内陆湖。
5. 地质：`GeologicalChangeRules` + `GeologicalDynamics.ApplyEpoch`（100 年抬升/侵蚀/沉积），`GameWorld.Simulation` 注册 `geology.epoch.century` 并在改道/地质纪元后 `MarkClimateDirty`；`PlanetTerrainGenerator` 写 `plateId/plateBoundary`。
6. 数据：`Units.json` 舰船旧地形 7 改为 8（Coast）；`Army`/`UnitCombatRules`/`UnitCatalog`/`UnitDef`/`GameWorld.Core` fallback profiles 全部迁移到 `TerrainCategory`；旧 `TerrainTacticType` 从生产代码彻底删除。
7. 验证：新增 `verifier/v91`（地形映射 92 条、设防情境、封冻/积雪、地质规则与源码接线）；v86–v90 适配后全量回归；Unity EditMode 测试同步适配但本环境无 Unity，未执行 Test Runner。

## 28. D264/D265 证据笔记：垂直层、地表高度层、生成/板块/气候参数与季节气候

### 28.1 需求盘点与参考路由

- 用户要求：参考 [civ-atlas](https://github.com/guaner-334/civ-atlas) 与 [atlas-forge](https://github.com/UnknownGlyph/atlas-forge)，参数取国际上最先进的；计划加入地下层与天空层（各最多 3 层），先规划处理既有地表高度层问题；地形/群系/地形生成/板块迁移/地形变化参数要尽可能好且保证优化；气候季节提上日程；按项目全流程推进。
- 自身属性仍是五类复合：大战略策略 + 世界模拟 + 上帝模拟 + 模拟经营 + RPG（不宜窄化为“历史模拟 + RPG”）。因此参考按模块路由：世界生成/侵蚀/气候/地质参考地理模拟与这两个仓库；层间通行/战役/探索/事件仍优先参考 CK3、D&D/TRPG、Baldur's Gate 3，EU/EU5/Stellaris/Victoria 3/Civ7 作大战略与经营补充。
- 代码盘点（D263 后）：
  - `TileData.elevation01` 在 `PlanetTerrainGenerator` 是 `QuantileNormalize` 后的 0..1（阈值 0.5=海平面），生成期用 `LandElevationAboveSea` 折成 0..1 陆地高程给温度；`SeaLandGenerator.RecalculateSingleTile` 之后把 `elevation01` 改成**相对阈值的有符号值**（0=海平面，陆地约 0..0.5，海洋 −1..0），`RaiseSelectionCommand` 允许 −1..1；`PlanetClimateSimulator.BuildTerrainArrays` 直接用 `Clamp01(elevation01)` 传温度，`AnnualClimateModel` 乘以 45℃，而 `WorldConfig.lapseRate=6.5℃/km` 未接入。
  - `SphericalVoronoi` 当前只做球面最远点采样+Lloyd 松弛的 12 板块静态分区与边界，没有欧拉极/速度向量。
  - `HydraulicErosion` 为粒子式水力侵蚀；长期 `GeologicalChangeRules` 为百年归一化标量（抬升 0.0015、侵蚀≤0.0007、沉积 0.0004）。
  - 季节：D263 已接入 `CryosphereRules`（河/湖/海冰点、0–1 冰盖、积雪）；D265 追加 12 月气候画像/生长季/干旱指数/Köppen。
- 范围决策：D264 为**纯规划**（垂直层、高度层真值、参数基线、分阶段）；D265 为**已实现可验证第一步**（季节气候规则）；两者同日提交，不把规划说成已完成。

### 28.2 两个参考仓库（提交号、许可、可借鉴点）

- **civ-atlas**：仓库 https://github.com/guaner-334/civ-atlas ，AGPL-3.0（LICENSE 头为 GNU AFFERO GENERAL PUBLIC LICENSE Version 3），本地浅克隆提交 `cc91447`（2026-12-07）。`src/gen/params.ts` 默认 `cells: 36000, landFraction: 0.33, plates: 30, mountains: 1, temperature: 0, rainfall: 1, continents: 0, gather: 0, rugged: 1, hardness: 1, north: 0`；`src/gen/erosion.ts` 采用 stream power `dh/dt = U − K·A^m·S` 的隐式更新 `h[i] = (h[i] + dt·uplift[i] + F·hr)/(1+F)`，`F = K·dt·A^m / dist`；`src/gen/world.ts` 侵蚀参数 `{ steps: STEPS/2, dt: 0.9, K: 1, m: 0.5 }`；`src/gen/climate.ts` 使用 `TEMP_BY_LAT`、季节振幅 `SEASON_TEMP_LAND=0.22`、`SEASON_TEMP_SEA=0.08`、风带位移 `SEASON_WIND=6`、地形雨 `ORO=0.00018`、再循环 `RECYCLE=0.7`。**只借鉴思想与量级，不复制 AGPL 代码/文本/资源**；其 36k 球面网格与 20 万规模作为我的宏观层评估参照，不强加给现有栅格。
- **atlas-forge**：仓库 https://github.com/UnknownGlyph/atlas-forge ，MIT License，本地浅克隆提交 `ab7ee75`（2026-12-12）。其 `crates/map_core/src/climate/model.rs` 常量：`RESTORE=3.8 W/m²/K`、`OCEAN_HEAT=4.2e6*50≈2.1e8 J/m²/K`、`LAND_HEAT=OCEAN_HEAT/60`、`LAKE_HEAT=OCEAN_HEAT*0.3`、`DIFFUSION=0.3`、`MIXING=6`、`EVAPORATION=2.6 mm/day`、`RAIN_RATE=0.45`、`SINKING=0.013`、`BELT_FOLLOWS=0.5`、`BELT_WIDTH=0.23`、`STORMS=0.45`、`STORMS_AT=1.73`、`RECYCLING=0.17`、`EDDY=3.4e5`、`THERMAL_WIND=1.05`、`HARMONICS=5`；注释指出无来源者是在粗网格地球（`tests/climate_earth.rs`）上拟合的。`crates/map_core/src/erosion.rs` 默认 `Spec { m: 0.45, iterations: 10, strength: 0.75, measure: true }`；`worldgen.rs` 默认 `WorldSpec { radius_km: 6371, land: 0.32, continents: 3, roughness: 0.5, erosion: 0.75 }`。MIT 允许合规借鉴，仍须保留声明与验证记录。
- 对比结论：civ-atlas 强在球面不规则网格与侵蚀/水文生成流程，atlas-forge 强在月度能量平衡/水汽收支与可解释常量；两者都不含地下/天空垂直层，垂直层须由 Myriad 依据大气/地质分层资料自行规划。

### 28.3 地形、侵蚀与板块

- **Stream power law**：河流下切常用 `E = K·A^m·S^n`，工程与地貌建模常取凹度 `m/n≈0.5`、`n≈1`；Braun & Willett (2013) 给出 O(N)、隐式、可并行的求解算法，时间步长大也稳定（FastScape）。[Braun & Willett 2013 介绍](https://agupubs.onlinelibrary.wiley.com/doi/full/10.1029/2023JF007140)
- **参数不确定性**：Harel et al. (2016) 汇总全球 1457 个 10Be 流域剥蚀率、59 个区域，以参考凹度 `m/n=0.5` 归一后指出 `n` 与 `K` 变化很大；ESurf 2022 预印本提到 Harel 的拟合 `n≈2.6` 但离散度大，陡峭河段/裂点可接近 1。[Harel et al. 2016 作者稿](https://www.research.ed.ac.uk/files/25670599/25669129._Harel_et_al_2016_author_accepted_manuscript_002_.pdf)、[ESurf 2022 预印本](https://esurf.copernicus.org/preprints/esurf-2022-54/esurf-2022-54-manuscript-version3.pdf)
- 对 D264 的约束：不把 `m=0.5, n=1` 宣称为唯一“国际最佳”，而是将 `m=0.5` 作为凹度基线、`n` 做成可调参数（初版 1，区间覆盖 0.8–2.6），并用河网/坡度—面积/高度分布校准；先做隐式求解 + Priority-Flood，取代粒子式侵蚀；保留 D263 百年标量规则作为性能降级模式。
- **板块运动**：civ-atlas 用绕欧拉轴旋转板块，意味着 D264 的 `plateId` 只是静态分区不够；规划增加每板块欧拉极+角速度，以地球板块约 2–10 cm/yr（局部更高）量级换算百年位移。D263 现有 `plateBoundary bool` 扩展为汇聚/离散/转换/被动边界，以相对速度法向/切向分量驱动造山/裂谷/错位，与岩性（影响 K）耦合。具体速度分布应作为可配置参数并在后续阶段用造山带/裂谷分布验证，不声称已实现板块动力学。

### 28.4 垂直分层与地表高度层

- **大气垂直分层**：NASA 指出对流层从地表延伸约 8–14.5 km（NASA Science）或平均约 12 km、赤道高极地低；平流层从对流层顶延伸至约 50 km，中间层至约 85 km；UCAR 教材卡片给出对流层 0–2 km/5–15 km、平流层 10–50 km 的教学带。[NASA Earth's Atmospheric Layers](https://www.nasa.gov/image-article/earths-atmospheric-layers-3/)、[UCAR Atmosphere Layers Trading Cards](https://scied.ucar.edu/sites/default/files/documents/Atmosphere%20Layers_TradingCards.pdf)、[NASA Science 大气文章（转载镜像）](http://www.shturl.cc/2477a63b783f6384769c2273ae507045)
- **分层大气模拟**：Vimont et al. (2020, Computer Graphics Forum) 提出地形+大气的分层模型：水平层为 2D 网格、垂直层高可独立设定，层间做对流/热湿交换；层可打包纹理并 GPU 加速 2D 层内平流，显著降低内存需求。[Wiley 摘要](https://onlinelibrary.wiley.com/doi/abs/10.1111/cgf.13954)、[HAL 作者稿](https://hal.science/hal-02517935v1/file/vimont2020skyscapes.pdf)
- **多层高度场渲染**：Vangers 多层可编辑高度场论文比较多种 GPU 绘制路径，指出多层会显著增加几何与三角化成本（某基准约 319 MiB GPU geometry/535 MiB CPU triangulation），说明垂直层必须稀疏/按需构建，不能简单复制整张地表网格。[arXiv 2608.17390](https://arxiv.org/html/2608.17390v1)
- **地下深度与温度**：Kola 超深钻孔 SG-3 深 12,262 m；实测 10 km 约 180℃、约 12 km 约 205–212℃，高于早期 8–10℃/km 的预期；平均大陆地温梯度约 25℃/km 量级。[SG-3 50 周年论文](https://core.ac.uk/download/490938602.pdf)、[GJI 2014 Kola 热流研究](https://academic.oup.com/gji/article/199/2/829/617464?searchresult=1)
- 对 D264 的约束：天空 3 层基线 0–3 km、3–12 km、12–50 km（以 NASA/UCAR 范围兼容，游戏高度图上限 2000m 另作地表基准）；地下 3 层基线 0–200 m、200–2000 m、2000–10000 m（参考 SG-3 深度与地温梯度；具体温度模型可配置）；每类 0..3 层、默认 0 层、旧档零迁移成本；层数据用稀疏分块，不复制 `TileData`；层间必须显式连接器，层语境作为与地形正交的 `LayerContext`，不塞进 `TerrainCategory`。

### 28.5 地表高度口径（必须修）

- 现有代码证据：`PlanetTerrainGenerator` 注释与实现显示生成期温度用 `LandElevationAboveSea`（0=海岸、1=最高点），`QuantileNormalize` 以 0.5 为阈值；`SeaLandGenerator.RecalculateSingleTile` 随后把 `elevation01` 改成 `elevation01 - seaThreshold`（有符号，钳 −1..1），`ApplyCoastFragmentation` 写 −0.03/+0.02；`PlanetClimateSimulator.BuildTerrainArrays` 用 `Mathf.Clamp01(tile.elevation01)` 调 `AnnualClimateModel.ComputeBaseTemperature`，而后者 `elevationTerm = Clamp01(elevationForTemperature) * 45f`；`WorldConfig.lapseRate=6.5f` 未在该公式使用；`RaiseSelectionCommand` 允许 −1..1。这是 D264 规划中“先修高度口径再加层”的直接依据。
- 设计结论：以 `surfaceElevationMeters`（海平面=0；与高度图 0–2000m 严格线性约定对齐）为真值；`elevation01` 保留为渲染/旧存档归一化投影；所有换算集中到 `SurfaceHeightModel`；温度改为 `lapseRate(6.5℃/km)×米制高程`；`RaiseSelectionCommand` 改米制输入。D265 为避免破坏旧验证器（v8 等依赖旧 45℃ 公式）暂不迁移该公式，列入 P1 并同步更新旧验证器。

### 28.6 气候与季节（D265）证据

- **能量平衡热容**：North & Coakley (1979) 季节 EBM 方程以及爱丁堡讲义：季节尺度海洋混合层取约 40m（热容约 1.6×10⁸ J/m²/K），数百年尺度用深海 4km（约 1.6×10¹⁰ J/m²/K）；NYU 零维 EBM 取 70m 混合层得约 2.08×10⁸ J/m²/K；ESD 2020 指出有效热容对温度模拟很关键。atlas-forge 的 50m 混合层（≈2.1×10⁸）处于合理区间。[North & Coakley PDF](http://faculty.washington.edu/battisti/589paleo2005/Papers/NorthCoakley.pdf)、[PoC04 讲义](https://www.geos.ed.ac.uk/~hcp/poc/PoC04_handouts.pdf)、[ESD 2020](https://esd.copernicus.org/articles/11/1195/2020/)、[NYU 零维 EBM](https://math.nyu.edu/~kleeman/zero_dim_ebm.html)
- **D265 简化**：因无法在本环境运行完整 2D 月能量平衡并验证长期平衡，D265 用“纬度振幅 + 下垫面热容缩放（内陆 1.15 / 海岸 0.68 / 海洋 0.51）+ 相位滞后（25/35/55 天）”的单正弦年循环，确保年均守恒、半球/季节翻转可验、月较差排序符合热容物理；完整能量平衡与风带位移列入 D264 P6。
- **Köppen-Geiger 更新**：Beck et al. (2018) 提供 1km 全球图（1980–2016 及 2071–2100 投影），采用更新判据（C/D 最冷月 0℃ 界线）；Kottek et al. (2006) 是旧版（−3℃ 界线）数字图。D265 采用 Beck 更新判据，31 分类含第三字母，构造测试覆盖全部类别与边界。[Beck et al. 2018, Scientific Data](https://www.nature.com/articles/sdata2018214)、[Kottek et al. 2006 PDF](https://koeppen-geiger.vu-wien.ac.at/pdf/kottek_et_al_2006_A4.pdf)
- **干旱指数**：UNEP (1992) `AI=P/PET`，IPCC AR6 WG2 CCP3 图注给出干湿区：半湿润干旱 0.50≤AI<0.65、半干旱 0.20≤AI<0.50、干旱 0.05≤AI<0.20、极旱 AI<0.05，湿润 AI>0.65；Science 2017 补充材料同值。[IPCC AR6 WG2 CCP3 Figure 1](https://www.ipcc.ch/report/ar6/wg2/figures/chapter-ccp3/figure-ccp3-001/)、[Science 2017 补充材料](https://www.science.org/doi/suppl/10.1126/science.aam6527/suppl_file/aam6527-bastin-sm.pdf)
- **海平面（长期，不在 D265）**：IPCC AR6 WGI Ch9 给出 2100 年 GMSL 相对 1995–2014 上升 0.38m（SSP1-1.9，可能范围 0.28–0.55）至 0.77m（SSP5-8.5，0.63–1.01）；2300 年 SSP5-8.5 无 MICI 约 1.7–6.8m，考虑 MICI 上限可达 16m（低置信）；4℃/5℃ 峰值 2000 年承诺约 12–16m/19–22m。[IPCC AR6 WGI Ch9](https://www.ipcc.ch/report/ar6/wg1/chapter/chapter-9/)、[AR6 WGI Ch9 FGD](https://www.ipcc.ch/report/ar6/wg1/downloads/report/IPCC_AR6_WGI_FGD_Chapter09.pdf)
- **D265 气象近似边界**：D265 不声称实现能量平衡/水汽收支；月度降水按气候型（热带季风/地中海冬雨/内陆对流/近均匀）分配并守恒；当季降水/AI 仍取既有环流，Köppen/生长季/年 AI 基于月序列计算；既不覆盖 `biome` 也不改写 `frostFreeDays/accumulatedTemp`。

### 28.7 游戏设计原则与批判性借鉴（CK3 / DND / BG3）

- CK3：可借鉴角色/关系/修正驱动与事件-条件-效果组合，但社区长期批评事件刷屏、事件与当前处境脱节、重复事件破坏代入感；D264/D265 的垂直层/气候规则因此只做**可解释状态与因果**，不为了“有事发生”而随机生成事件；RPG 层接入（地下/天空探索）需在上层事件系统中用冷却、情境过滤、可读原因约束，而不是让底层地形随机掷骰。
- D&D/TRPG：bounded accuracy 争议在“数值压缩与成长感”之间；D264 参数基线不把一切压成抽象小加成，保持物理量（温度、深度、坡度、降水、侵蚀）可解释，同时 TRPG 检定仍只用于规划/事件层。
- Baldur's Gate 3：red check 读档焦虑说明高随机失败会诱导存档刷取；D265 气候/季节规则完全不掷骰，层间环境风险若未来用于 RPG 需可预告/可规避/可解释，不用隐藏惩罚。
- 多类型定位：垂直层不只是“加地图层”，而是同时服务大战略（层间通道/关隘）、世界模拟（地质/气候/热湿交换）、上帝模拟（米制编辑/层数据）、模拟经营（分层资源/环境）、RPG（探索/遭遇/环境情境）；参数取舍必须逐项说明对五类玩法的影响，不窄化成单一类型。

### 28.8 证据→机制映射（D264 / D265）

- D264：`elevation01` 双口径 → `surfaceElevationMeters` 真值 + `SurfaceHeightModel`（指标：换算往返、温度同源、旧档迁移、RaiseSelection 钳制）；参数基线表 → 4.1 生成/侵蚀（m=0.5、n 可调 0.8–2.6、隐式 stream power、Priority-Flood、36k–200k 宏观层评估）、4.2 气候（6.5℃/km、1361 W/m²、23.44°、热容/restore 等常量）、4.3 板块（欧拉极、2–10 cm/yr 量级、边界类型、岩性）、4.4 垂直层（U1 0–200m / U2 200–2000m / U3 2000–10000m；S1 0–3km / S2 3–12km / S3 12–50km；0..3 层默认 0；稀疏块+连接器）；优化（只渲染可见层、sparse chunk、脏块增量、性能预算）。
- D265：`SeasonalClimateRules`（月温/月降水/生长季/AI/Köppen）+ `GameEnums.KoppenClimate`(31)/`AridityZone`(5) + `TileData` 6 字段 + `PlanetClimateSimulator` 年度/换季/旧档懒初始化 + 2 个 12-float 复用缓冲；v92 2623 断言覆盖 31 类 Köppen、边界、守恒、接线；旧验证器 19 个 Stubs 补字段；全量回归/A2 记录于 `verifier/runs/v92-runs.log`。

## 29. D266 控制台系统证据与 D264 决策补充（2027-01-02）

### 29.1 D264 用户补充拍板（对应 §28 的更新）

- 地下层语义：**通道（Tunnel）+ 大型空洞（Cavern）**；不是铺满整层的实心/体素地图，用 `CavernNode` + `TunnelEdge` 稀疏实体/图结构 + 局部 `LayerCellData` 占位，默认仅在有内容的 chunk 分配。
- 天空层语义：以**浮空岛（FloatingIsland）**为主；天上飞行物/航线为**高级选项**（`skyFlyingObjectsEnabled` 默认 false；关闭时零动态飞行物对象，只保留静态浮岛与环境查询）。
- 垂直高度分布与整个世界参数联动：`VerticalScaleProfile` 从 `maxLandElevationMeters / maxOceanDepthMeters / mountainStrength / landAmount / planetRadiusKm / gravityScale / 年均温` 推导 `subsurfaceDepthMeters`、`skyTopMeters`、地温梯度与大气标高；默认 2000m 世界仍得到 U1 0–200m/U2 200–2000m/U3 2000–10000m、S1 0–3km/S2 3–12km/S3 12–48km（`skyTopMeters=6×8000=48000m`），参数变化则同步缩放；开局可选 Auto/Custom。
- 地质演化方式由助手按优化决定：默认 `Epoch`（百年/千年低频步进，保留/升级 D263 `GeologicalChangeRules` 与 `GeologicalDynamics.ApplyEpoch` 思路），开局可选 `Static`（冻结）与 `Dynamic`（实验性小图）；不把实时板块漂移放进每 tick 热路径。
- 开局设置接入现有 `NewGameRequestDto → NewGameRequestMapper → WorldSetupOptions → MainMenuUI` 链路（字段见 D264 §5.5）；旧档缺省 0 层/自动尺度。
- 新增控制台需求：独立 D266；核心框架本轮已落地并验证（见下）。

### 29.2 控制台参考（游戏工具/UX，不是学术论文）

- **CK3 Wiki, Console commands**：CK3 默认关闭 debug mode；控制台窗口仅在非铁人模式且 debug mode 下通过键盘快捷键开启（键位随键盘布局变化，QWERTY 为 `` ` ``，另有 Shift+Alt+C 等组合）；上下键遍历历史命令；Tab 可补全/显示 ID；`help` 打印命令说明或列出全部命令；`clear` 清空历史；`script_docs` 生成脚本效果/触发器文档；使用任何控制台命令会禁用当前游戏成就。来源：https://ck3.paradoxwikis.com/index.php?title=Console_commands&oldid=31728 与 https://ck3.paradoxwikis.com/index.php?title=Console_commands&oldid=31406
- **CK3 Wiki, Modding**：启动参数 `-debug_mode -develop` 开启热重载与控制台；`script_docs` / `dump_data_types` 用于把效果/触发器/数据类型导出日志；`release_mode` 显示错误追踪。来源：https://ck3.paradoxwikis.com/Modding
- **Paradox Dev Diary #87: Royal Modding**：控制台命令支持别名（如 `bypass_requirements` 别名 `bypass`）、命名空间式命令（`AI.try_send_decision`、`AI.try_send_interaction`、`Ironman.ToggleIgnore`）、日期/存档/选区/对象批量调试命令（`set_date`、`save_every`、`ToggleShowAllKillers`）。来源：https://www.paradoxinteractive.com/games/crusader-kings-iii/news/dev-diary-87-royal-modding
- **HOI4 Wiki, Console commands**：控制台仅在非铁人模式可用；部分命令需 `-debug` 启动；上下键历史；命令含变量 get/set/list（`get_var`/`set_var`/`list_vars`）、标记（`set_country_flag`/`list_flags`）、触发器/效果求值（`trigger`、`eval_trigger`、`effect`、`eval_effect`）、`ai` 调试开关等；命令通常带“当前选中 scope”语义。来源：https://hoi4.paradoxwikis.com/index.php?title=Console_commands
- **Quake/WinQuake TECHINFO.TXT（id Software 官方发行说明）**：Quake 控制台是文本输入/输出框，用于查看/修改变量（cvars）与执行命令；`` ` ``/`~` 键开启，ESC 关闭；上下键历史；Tab 补全当前输入；PgUp/PgDn 翻页查看输出；控制台变量与命令共享补全池。来源：https://github.com/id-Software/Quake/blob/master/WinQuake/data/TECHINFO.TXT
- **CPMA Console Guide**：控制台是命令行界面，包含命令输入缓冲、输出滚动、自动补全（输入前缀后列出匹配变量/命令）、别名缩写（`cv`→`callvote` 等）、`cmdlist`/`cvarlist` 搜索（前缀/包含匹配）；说明命令与 cvar 两类对象。来源：https://playmorepromode.com/guides/cnq3-console
- **QuakeSpasm 手册/发布说明**：自动补全参数（`viewpos`/`imagelist` 等）、可配置控制台宽度/通知/历史容量、非标准键位等现代引擎增强。来源：https://quakespasm.sourceforge.net/Quakespasm.html 与 https://github.com/Novum/vkQuake/releases

### 29.3 批判性借鉴与 Myriad 决策

- **借鉴**：CK3 的 debug/非铁人权限分层、快捷键开启、上下历史、Tab 补全、`help`/`clear`/`script_docs` 文档化、别名与命名空间；Quake 的 cvars+commands 两类对象、前缀/包含搜索、补全与历史；HOI4 的“当前 scope”对选中地块/对象操作的语义（Myriad 用 `tile.info`、`cave.*`、`island.*` 等显式参数或当前选中上下文）。
- **拒绝/改造**：
  - 不照搬 CK3 以脚本语言 `effect = { ... }` 直接执行任意脚本（难校验、易崩溃、与代码解耦冲突）；Myriad 只注册**类型化命令处理器**，参数解析与权限校验在 Core，实际修改必须走既有服务/命令总线与脏块标记，不直接写私有字段。
  - 不照搬“把作弊与正常游玩混在一起无记录”：Myriad 规划 `allowCheats` 开局设置 + 每世界 `consoleCheatsUsed` 标记（未来若有成就/铁人可拦截）；`IsDeveloper` 与 `CheatsEnabled` 分开，适配/调试命令不要求开作弊，作弊命令要求两者/开关。
  - 不照搬“必须加启动参数才能开控制台才能用”：Myriad 是单机沙盒/上帝模拟，`consoleEnabled` 可开局配置（默认开启，玩家可关）；正式挑战态可关闭。
  - 不复制任何参考实现的代码/文案/资源；只借鉴交互模式与命令分类。
- **本轮已实现（D266 P0）**：`Core.Contracts/Console` 纯核心框架（`ConsoleTokenizer` / `ConsoleCommandRegistry` / `ConsoleCommandDispatcher` / `ConsoleHistory` / `ConsoleSession` / `ConsoleBuiltInCommands` / 类型契约），实现 help/commands/echo/version/history/clear/exit 等元命令、权限 flags、参数补全与异常隔离；v93 验证器断言见 `verifier/v93/ACCEPTANCE.md`（310 断言量级，实际以运行输出为准）。
- **后续阶段（未实现）**：`App.Contracts.IConsoleService` + App 实现 + `ConsolePanel` UI、按键/移动端入口、具体世界/垂直层/模拟命令、Mod 命令注册、`script_docs` 导出与批量 `run_script`。典型命令范围：只读诊断（state/world/tile/layer/perf）、上帝编辑（elevation/season/cave/island/geology）、模拟调试（time/event/realm/army/character/settlement）、Mod/开发（content.validate/script_docs/benchmark）。所有写命令必须经过既有服务与 dirty 标记，禁止反射/任意求值。

### 29.4 证据→机制映射（D266）

- CK3/HOI4 权限分层 → `ConsoleCommandFlags { RequiresWorld, RequiresCheats, RequiresDeveloper, Hidden }` + `ConsoleExecutionContext { HasWorld, IsDeveloper, CheatsEnabled }`。
- Quake/CK3 交互 → 分词器（引号/转义/长度上限 2048/词元上限 64）、大小写不敏感命令/别名、前缀匹配与参数补全、历史环形缓冲（忽略连续重复/空白）、输出记录（容量可控）、`help/commands` 可读文档。
- Quake cvars/命令两类 → 当前只实现 commands；cvar（可读写设置变量）列入 P2 诊断/规则设置命令，不混入核心分派器。
- CK3 `script_docs` → 后续 `dump.commands` / `script_docs` 导出所有已注册命令的 usage/summary/flags 到文本日志；不作为运行时脚本执行器。
- 安全/优化 → 核心零 Unity/IO/反射依赖，处理器异常转为 `handler_error`，无每帧轮询，控制台关闭零开销，历史/输出上限防内存膨胀，修改必须标脏块并走主线程。

> 注：上述检索结果来自 `general_search`（2027-01-02）；来源链接以检索返回为准。
