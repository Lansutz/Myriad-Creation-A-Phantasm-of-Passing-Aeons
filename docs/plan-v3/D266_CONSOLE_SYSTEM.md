# D266 控制台系统设计与核心框架落地（2027-01-02）

> 用户新增需求：“之前没提的一点就是，我们要搞控制台。”本文记录控制台的需求边界、参考证据、架构设计、权限/安全/优化约束、分阶段命令目录与验收；**本轮已实现纯核心框架并通过 v93 验证器**，App 服务、UI 面板与具体世界/层命令列入后续阶段，不把规划说成已完成。

## 1. 结论摘要

1. **是什么**：Myriad 的**游戏内文本控制台**（开发/调试/沙盒作弊/上帝编辑入口），不是操作系统终端，也不是任意脚本执行器。支持文本命令、别名、双引号参数、历史、Tab 补全、帮助、输出记录与权限分层。
2. **为什么**：大战略/世界模拟/上帝模拟/模拟经营/RPG 的复合体需要快速检查世界状态（地块高度、气候、层、地质）、触发模拟步骤、做精准的上帝编辑与回归复现；同时模组/开发者需要可文档化的调试入口。
3. **参考批判性借鉴**：CK3/HOI4 提供“debug/非铁人权限、上下历史、Tab 补全、help/clear/script_docs、别名与命名空间”；Quake/CPMA 提供“命令 + cvar、前缀/包含搜索、补全与历史”。**拒绝** CK3 式任意脚本 `effect = { ... }` 求值，改为**类型化命令处理器**，写操作必须走既有服务/命令总线与 dirty 标记；不照搬其文案/代码/资源。证据见 `RESEARCH_NOTES_SYSTEM_DESIGN.md` §29。
4. **架构边界**：核心框架放 `Core.Contracts.Console`（无 Unity、无 IO、无反射、确定性、可在纯 .NET 验证）；App/模拟层通过 `IConsoleService` 注册命令与填 `ConsoleExecutionContext`；UI 面板只依赖 `App.Contracts`。
5. **本轮已完成（P0）**：分词器、命令注册表、分派器（权限/参数/异常隔离）、历史环形缓冲、会话输出记录、内置元命令（help/commands/echo/version/history/clear/exit）、参数补全；v93 验证器（310 断言，Debug/Release）+ EditMode 测试文件（未在 Unity 执行）；全量 69 个 flat 验证器 ×2 = 138 项通过、A2 `guids=1621`（`verifier/runs/v93-runs.log`）。
6. **默认策略**：控制台默认对玩家开放（单机沙盒属性），但作弊类命令需 `allowCheats`（默认 Custom/Sandbox 开启，Standard/正式挑战预设默认关闭）；开发者命令需开发者模式；所有作弊使用记录到世界元数据（未来成就/铁人拦截依据）。开局设置可关闭控制台或禁用作弊。

## 2. 自身盘点与接入点

| 现有模块 | 与本任务关系 | 缺口/约束 |
|---|---|---|
| `Core.Contracts/SimulationCommandBus`、`ISimulationCommand`、`CommandResult` | 已有强类型游戏命令总线（如 DeclareWar、RaiseSelection 等） | 控制台不能绕过总线/服务直接改字段；控制台命令处理器应调用这些服务 |
| `Core.Contracts/NewGameRequestDto`、`World.Generation.WorldSetupOptions`、`App/NewGameRequestMapper.cs` | 开局设置链路已存在，可加 `consoleEnabled`/`allowCheats` 等字段 | 旧字段默认值兼容；不要写入 PlayerPrefs |
| `App.Contracts/IGameSession`、`App/GameManager.cs`、`App/Services/AppServices` | 运行时会话入口；需读取 `HasWorld`、当前世界状态、暂停/速度、WorldRuleSettings | 需新增 `IConsoleService` 给 UI；UI 不得直接引用 Simulation |
| `UI/Panels/MainMenuUI.cs`、`WorldSettingsPanel.cs`、`SettingsPanel.cs` | 现有文本/输入/面板样式（TMP_InputField、ScrollRect、中文 UI） | 需新增 `ConsolePanel` 与快捷键；局内设置只读展示，不中途重算地形 |
| `Rendering/Editing/IMapEditCommandService.cs`、`App/Editing/WorldEditService.cs`、`World/Editing`、`RaiseSelectionCommand` | 上帝编辑/地表修改已有服务与命令 | 控制台写地形/层必须复用这些入口并标 dirty；不能直接操作 TileData |
| Modding/内容定义 | `Content.Modding`、脚本定义 | 后续只允许声明式注册命令（C# 注册或清单声明），不做任意代码执行 |

**结论**：现有架构已有命令总线与 UI 面板模式，控制台应作为“薄核心分派 + App 适配 + 既有服务处理器”的新模块接入，而不是另起一套模拟逻辑。

## 3. 参考证据与批判性借鉴（详见研究笔记 §29）

| 参考 | 观察到的事实 | 借鉴 | 拒绝/改造 |
|---|---|---|---|
| CK3 Console commands Wiki | debug mode 默认关闭；控制台在非铁人+debug 下通过键位/快捷键打开（QWERTY 为 `` ` ``，键位随布局）；上下键历史；Tab 补全；`help`、`clear`、`script_docs`；使用控制台禁用成就 | 权限分层、键位可配置、历史/补全/帮助、作弊记录、命令文档导出 | 不默认要求启动参数才可用；不复制其脚本语言/文案/命令实现 |
| CK3 Dev Diary #87 | 命令别名（`bypass`）、命名空间式命令（`AI.try_send_decision`、`Ironman.ToggleIgnore`）、调试批处理/选区命令 | 别名、`namespace.action` 命名规范、调试命令分类 | 不照搬其命令集/实现细节；命令元数据用中文可读摘要 + 稳定英文名 |
| HOI4 Console commands Wiki | 非铁人/部分需 `-debug`；历史；`get_var/set_var`、`trigger/eval_trigger`、`effect/eval_effect`、当前选中 scope 语义 | 当前选中上下文、变量/cvar 诊断、调试作用域 | 不做运行时脚本求值 `eval_*`；Myriad 用显式参数/当前选中对象 + 强类型处理器 |
| Quake TECHINFO.TXT（官方） | 文本控制台用于命令与 cvar；`` ` ``/`~` 开关、ESC 关闭；上下历史；Tab 补全；PgUp/PgDn 翻页 | 命令 + 控制变量两类对象、历史/补全/翻页 | 不照搬 Quake 的绑定/配置体系；控制台关闭时零开销 |
| CPMA Console 指南、QuakeSpasm/vkQuake 说明 | 命令/变量补全、`cmdlist`/`cvarlist` 搜索、别名缩写、可配置历史容量/补全提示 | 前缀/包含搜索、别名、参数补全、历史容量配置 | 不照搬其特定命令名/网络投票功能 |

> 链接与检索日期见研究笔记 §29.2（CK3 Wiki、Paradox 官方 Dev Diary #87、HOI4 Wiki、id Software Quake TECHINFO、CPMA guide、QuakeSpasm 发布说明）。

## 4. 架构设计

### 4.1 分层与依赖方向

```
UI (MyriadCreation.UI)                ConsolePanel — 仅依赖 App.Contracts / Core
        ↓
App.Contracts                         IConsoleService（待实现）
        ↓
App (MyriadCreation.App)              ConsoleService：实现 IConsoleService；持有 ConsoleSession；
                                      填 ConsoleExecutionContext；注册 App/世界命令
        ↓
Core.Contracts.Console（已实现）       ConsoleTokenizer / ConsoleCommandRegistry /
                                       ConsoleCommandDispatcher / ConsoleHistory /
                                       ConsoleSession / ConsoleBuiltInCommands
        ↓
World / Simulation 服务（既有）        命令处理器调用既有服务/命令总线/编辑服务，不直接写私有字段
```

- 严格遵守 A2 方向：`Core <- World <- Simulation`；UI 不引用 Simulation；App 引用全部并做适配；控制台核心不依赖 UnityEngine/System.IO/System.Reflection（v93 校验）。
- **单一职责**：Core 只负责解析、校验、分派、历史/输出记录；世界规则/权限上下文/UI 均不进入 Core。

### 4.2 命令语法与解析（已实现）

- 形式：`command [arg1 arg2 ...]`；命令名与别名大小写不敏感（`ECHO`/`echo` 等价）；规范名保留注册时写法。
- 参数：空白（空格/Tab/换行）分隔；双引号保留空白并支持 `\"`、`\\` 转义；引号段可与未引号片段拼接（`fo"o b"ar` → `foo bar`）；空引号 `""` 产生一个空参数；单引号按字面；引号外 `\"`、`\\` 可转义，其余反斜杠按字面（Windows 路径 `C:\temp` 不破坏）。
- 限制：输入最长 2048 字符（`input_too_long`）；最多 64 个词元（含命令名，`too_many_arguments`）；未闭合双引号返回 `unterminated_quote`；空输入返回 `IsEmpty`（无历史/输出）。
- 命令名规则：ASCII 字母开头，后续字母/数字/`_`/`-`/`.`，最长 40；`?` 作为 `help` 的专用别名允许；支持 `namespace.action`（如 `world.set-elevation`）。
- `RawArgs` 保留原始参数文本（引号/空格），供 `echo`/调试/日志使用；`ConsoleCall` 提供 `Arg(i)`、`TryGetInt`、`TryGetFloat`（InvariantCulture，不受系统区域设置影响）。
- **没有管道、重定向、变量插值、跨命令执行或脚本求值**；这些若需要，在后续阶段以显式类型化命令实现（如 `run_script` 仅开发者、逐行执行注册命令）。

### 4.3 命令模型与注册表（已实现）

`ConsoleCommandDefinition` 字段：`Name`、`Aliases`、`Usage`、`Summary`、`Category`、`Flags`、`MinArgs`、`MaxArgs`（`-1` 表示不限）、`Handler`、`ArgumentSuggestions`。

- 注册表 `ConsoleCommandRegistry`：`TryRegister` 原子校验（名称/别名冲突、Handler 为空、参数范围非法均不留下半注册状态）；`TryUnregister` 按规范名或别名注销并清除全部别名；`Resolve` 大小写不敏感；`GetAll()` 按命令名字典序返回副本。
- 别名去重（忽略自身与重复别名）；支持 `?`。
- 补全：`ConsoleCommandDispatcher.GetCompletions(input, maxResults)` 第一词补全命令（含别名命中返回规范名），后续参数由 `ArgumentSuggestions(call, argIndex)` 提供，按当前前缀过滤、去重、字典序、限条数；引号未闭合/未知命令返回空。
- 建议：未知命令用编辑距离给出“是否想输入 X？”提示（阈值按长度）。

### 4.4 分派器与结果（已实现）

- `ConsoleCommandDispatcher.Execute(input, context)` 顺序：分词 → 空输入返回 `Empty` → 解析命令（失败 `unknown_command` + 建议）→ 权限检查 → 参数数检查 → 构造只读 `ConsoleCall` → 调用 Handler（捕获所有异常 → `handler_error`，不泄露堆栈；返回 null → `handler_error`）。
- 权限 flags（`ConsoleCommandFlags`）：
  - `RequiresWorld`：未加载世界返回 `no_world`；
  - `RequiresDeveloper`：非开发者模式返回 `permission_denied`；
  - `RequiresCheats`：未允许作弊返回 `cheats_disabled`；
  - `Hidden`：不出现在 `commands` 列表，但仍可通过 `help` 查询与执行。
- 检查顺序固定：世界 → 开发者 → 作弊 → 参数数（保证错误码可预测）。
- `ConsoleCommandResult`：`Success`、`IsEmpty`、`Code`（`ok`/`empty`/`unknown_command`/`invalid_arguments`/`no_world`/`permission_denied`/`cheats_disabled`/`handler_error` 等稳定机器码）、`Output`、`ClearOutput`、`CloseConsole`；不可变，`WithClearOutput()` / `WithCloseConsole()` 返回副本。
- `ConsoleExecutionContext`：`HasWorld`、`IsDeveloper`、`CheatsEnabled`；提供 `Player()`/`Sandbox()`/`Create()` 方便测试与 App 填充。

### 4.5 历史、会话与内置命令（已实现）

- `ConsoleHistory`：固定容量环形缓冲（默认 100）；添加时 trim、忽略空白与连续重复；索引 0 最旧、`Count-1` 最新；`Entries` 返回按时间排序副本；容量非法抛 `ArgumentOutOfRangeException`；UI 上下键基于 `Entries` 自行移动。
- `ConsoleTranscriptEntry`：记录 `Input`、`Output`、`Code`、`Success`；`ConsoleSession` 维护固定容量输出记录（默认 200），超出丢弃最旧；`clear` 清空输出；`clear`/失败命令仍进历史（便于复现），空输入不进历史/转录。
- 内置元命令（`ConsoleBuiltInCommands` + 会话命令）：
  - `help [命令]`（别名 `?`）：无参提示；有参显示 名称—摘要、用法、别名、分类、权限；
  - `commands [过滤词]`（别名 `cmdlist`）：按名称/别名/摘要/分类子串过滤列出非 Hidden 命令；
  - `echo [文本...]`：参数以单空格连接回显（用于测试输入/参数）；
  - `version`：`Myriad Creation <appVersion>（控制台核心）`；
  - `history [条数]`：最近 N 条（默认 20，必须正整数）；显示编号为全局时间序；
  - `clear`：清空当前输出记录（`ClearOutput=true`）；
  - `exit`（别名 `close`）：请求关闭控制台窗口（`CloseConsole=true`，不退出游戏）。
- 会话内元命令若注册表已有同名命令则跳过，避免重复构造会话时冲突；核心 `ConsoleBuiltInCommands.Register` 对同名已有命令同样跳过；其他注册错误抛 `InvalidOperationException`。

### 4.6 权限与作弊策略（规划，P1 接 App/开局设置）

| 层级 | 判定 | 默认 | 说明 |
|---|---|---|---|
| 控制台可用 | `consoleEnabled`（新开局字段/App 设置） | true（单机沙盒） | 设为 false 时 UI 不打开控制台，`IConsoleService` 返回空/禁用；旧档缺省 true |
| 作弊允许 | `allowCheats`（新开局字段，属当前世界） | Custom/Sandbox=true；Standard/挑战预设=false | 控制台可见但 `RequiresCheats` 命令返回 `cheats_disabled`；可在开局设置显式开启 |
| 开发者模式 | `IsDeveloper`（启动参数/应用设置，不写世界存档） | false（玩家） | 调试/批量/热重载等 `RequiresDeveloper` 命令需要；`Sandbox()` 测试上下文等价 true |
| 作弊记录 | 每世界 `consoleCheatsUsed`（计划加入 WorldRuleSettings 或世界元数据） | false | 一旦执行任何 `RequiresCheats` 命令设为 true 并随存档保存；未来成就/铁人模式据此禁用；控制台历史/转录本身不落盘 |

- 安全原则：控制台只分派已注册的强类型命令；**禁止**反射调用任意方法、**禁止**把字符串作为脚本/表达式求值、**禁止**路径穿越写文件（`run_script`/`dump` 后续只允许受控目录并开发者权限）；所有写世界命令必须经现有服务并标 dirty，保证存档/回放/验证一致。
- 主线程：控制台 API 非线程安全；UI 主线程调用；耗时命令（大图重算、benchmark、批量脚本）走分帧/异步队列并提供取消/进度，禁止阻塞帧 >50ms（沿用 D264 性能预算精神）。

### 4.7 优化约束

- 控制台关闭时零轮询/零分配；`ConsoleSession` 仅在输入提交时分配（低频率 UI 路径），不进入模拟 tick。
- 输入/词元上限、输出记录容量上限、单命令输出建议最多 200 行（超出截断并提示“共 N 行”）；历史容量可配置。
- 核心无 `UnityEngine`/`System.IO`/`System.Reflection` 依赖（v93 源检查）；`ConsoleCommandDispatcher` 仅在未知命令时计算编辑距离，命令数上限实际很小（<数百）。
- 后续大量输出/长列表命令（`tile.list`、`script_docs`）分页或写入开发者日志文件，不把超大字符串塞进 UI 转录。

## 5. 分阶段路线与命令目录（规划）

| 阶段 | 内容 | 验收 |
|---|---|---|
| P0（本轮已完成） | Core 控制台框架 + 元命令 + 历史/会话/补全 + v93 验证 + EditMode 测试文件 | v93 Debug/Release 通过；全量回归 + A2；无 Unity 依赖 |
| P1 App 服务 + UI | `App.Contracts.IConsoleService`（Open/Close/Toggle/Execute/GetCompletions/History/Transcript/事件）；`ConsoleService` 填上下文、注册 App 命令；`UI/Panels/ConsolePanel.cs`（TMP 输入、ScrollRect 输出、Tab 补全列表、Up/Down 历史、Esc/快捷键开关、中文 UI）；`MainMenuUI`/`HUD` 入口（含非 QWERTY 键位/屏幕按钮）；`NewGameRequestDto` 加 `consoleEnabled`/`allowCheats` 并接入 `MainMenuUI` 与 `NewGameRequestMapper` | 新增 v94 验证（上下文/权限/映射/服务契约）+ EditMode/PlayMode（Unity 环境执行）；旧档/旧请求默认兼容 |
| P2 只读诊断命令 | `state`/`world.info`/`tile.info <x> <y>`/`layer.info`/`climate.info`/`perf.budget`/`perf.memory`/`scheduler.queue`/`ai.list`/`dump.commands` | 命令处理器走只读查询、无副作用；输出有界；v9x 覆盖 |
| P3 上帝编辑/垂直层命令 | `world.set-elevation`、`world.raise/lower`、`world.set-season`、`climate.recompute`、`cave.create/connect/resize`、`island.create/move`、`geology.step <years>`、`time.advance`；全部走 `IMapEditCommandService`/世界编辑服务并标 dirty | 修改后存档/读档一致；越界/无连接器/权限失败可解释；v9x 覆盖 |
| P4 模拟/战略/RPG 调试命令 | `time.pause/speed`、`event.fire <id>`、`realm.gold`、`character.add-trait`、`army.spawn`、`unit.add-modifier`、`plan.force`、`settlement.set-pop` 等；沿用 `SimulationCommandBus` 类型化命令 | 每个命令最小必要参数/权限/校验；不绕过行动门槛/法律/资源规则除非标记作弊 |
| P5 Mod/开发者工具 | `content.validate`、`script_docs`（导出命令/效果/触发器文档）、`mod.reload`（开发者热重载）、`benchmark`、`run_script <file>`（开发者、逐行执行已注册命令、可取消、受控路径） | 仅开发者权限；不执行任意脚本语言；文档导出有确定性排序；性能/取消测试 |

**本轮实际注册的命令**：仅 `help`（`?`）、`commands`（`cmdlist`）、`echo`、`version`、`history`、`clear`、`exit`（`close`）。其余均未实现，避免文档超前宣称。

## 6. 开局设置中的控制台字段（拟加，P1 实现）

- `NewGameRequestDto` / `WorldSetupOptions` 新增：`consoleEnabled = true`、`allowCheats = true`（Custom/Sandbox 默认；Standard 预设映射为 false，可在 UI 勾选覆盖）；缺失时按默认，旧请求/旧档不迁移。
- `MainMenuUI` 新游戏面板加“控制台”区域：允许控制台、允许作弊（提示“作弊会记录到当前世界，未来成就/铁人模式将禁用”）；`WorldSettingsPanel` 局内只读显示当前世界是否已使用作弊，不允许中途打开/关闭作弊开关改变已生成世界的规则。
- 控制台历史/转录为 UI 会话状态，不写存档；`consoleCheatsUsed` 若后续加入，随世界规则副本返回、由 `IGameSession` 校验写入（同 `WorldRuleSettings` 原则）。

## 7. 对照大宪章原则

- **定位不窄化**：控制台服务五类玩法——大战略（调试军队/外交/事件）、世界模拟（地块/气候/地质/层查询与步进）、上帝模拟（米制高度/洞穴/浮岛编辑）、模拟经营（聚落/资源调试）、RPG（角色/事件/关系调试）。参考按工具/UX 路由，不把控制台变成某一类专属。
- **批判性借鉴**：借鉴 CK3/HOI4 的权限、历史、帮助、script_docs 文档化与命名空间；拒绝其任意脚本求值/无边界执行；借鉴 Quake 的命令+cvar/补全/搜索，不照搬实现。明确保留/改造/拒绝见 §3 与 §4.6。
- **真实性与可玩性平衡**：命令名与参数可读、错误信息中文可解释；不靠隐藏命令或未文档化接口；作弊有显式开关与记录，不假装不存在。
- **因果耦合与代码解耦**：Core 纯分派；App 做上下文适配；世界/模拟命令处理器调用既有服务/命令总线，不直接写私有字段；写操作标 dirty，保证因果链不断。
- **确定性与可解释性**：分词/补全/排序/错误码确定；同输入同上下文同结果；不依赖系统区域设置（数字 InvariantCulture）；不引入 LLM 运行时；异常隔离不崩溃。
- **反抽象数值驱动**：命令直接操作/查询具体物理量或状态（米制高程、季节、深度、时间步、资源/角色 ID），不提供“+10% 神秘加成”式命令；每个写命令须通过对应系统的规则校验。

## 8. 已实现文件与后续文件

**已实现（本轮）**：

- `MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Contracts/Console/`：
  - `ConsoleCommandFlags.cs`、`ConsoleExecutionContext.cs`、`ConsoleCommandResult.cs`、`ConsoleParseResult.cs`、`ConsoleTokenizer.cs`、`ConsoleCall.cs`、`ConsoleCommandDefinition.cs`、`ConsoleCommandRegistry.cs`、`ConsoleCommandDispatcher.cs`、`ConsoleHistory.cs`、`ConsoleTranscriptEntry.cs`、`ConsoleSession.cs`、`ConsoleBuiltInCommands.cs` + 全部 `.meta`
- `verifier/v93/ConsoleCoreCheck.csproj`、`Program.cs`、`ACCEPTANCE.md`
- `MyriadCreation/Assets/Tests/EditMode/ConsoleCoreTests.cs` + `.meta`（未在 Unity Test Runner 执行）
- 文档：`docs/plan-v3/D266_CONSOLE_SYSTEM.md`（本文）；研究笔记 §29；D264 决策补充；索引/决策条目录入。

**后续拟新增（未写）**：

- `App.Contracts/IConsoleService.cs`、`App/ConsoleService.cs`、`App/Services/AppServices` 注册
- `UI/Panels/ConsolePanel.cs` + 预制体/场景接入/快捷键
- `Core/Console` 或 `Simulation` 下的世界/垂直层/诊断命令处理器、`ConsoleVariableStore`（可选 cvar 支持）、`script_docs` 导出
- v94+ 验证器与真实 Unity EditMode/PlayMode 验收
