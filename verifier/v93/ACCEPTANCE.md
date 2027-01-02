# v93 验收记录（D266 控制台核心框架，2027-01-02）

## 结果

- 验证器：`verifier/v93/ConsoleCoreCheck.csproj`（`AssemblyName=ConsoleCoreCheck`，纯核心，不链接 Unity）
- Debug：`CONSOLE_CORE_CHECK_OK assertions=310`，exit=0
- Release：`CONSOLE_CORE_CHECK_OK assertions=310`，exit=0
- 全量回归：69 个 flat 验证器（v23–v93）× Debug/Release = 138 项全部 exit=0（日志 `verifier/runs/v93-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1621`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0
- EditMode：新增 `MyriadCreation/Assets/Tests/EditMode/ConsoleCoreTests.cs`（6 用例，+ `.meta`）；无 Unity 环境，未执行 Test Runner。

## 覆盖内容（310 断言）

1. **分词器**：空/null/空白输入、命令与参数、多空白原始参数保留、双引号分组、`\"`/`\\` 转义、引号段拼接、空引号参数、单引号字面、引号外反斜杠字面与 `\"` 转义、未闭合引号 `unterminated_quote`、2048 字符上限 `input_too_long`、64 词元上限 `too_many_arguments`、最大边界接受、引号内双空格保留。
2. **注册表**：合法注册/大小写不敏感解析/trim、别名去重与顺序、规范名与别名冲突原子拒绝（无半注册）、非法名称/Handler 空/参数范围非法/非法别名拒绝、`GetAll()` 字典序、按别名注销清全部别名、注销后可复用名称、`?` 别名、`IsValidName` 命名空间/连字符/下划线规则。
3. **分派器**：空输入 `empty`、未知命令 `unknown_command` + 编辑距离建议、命令大小写不敏感、别名调用映射规范名、调用元数据（RawInput/RawArgs/Name/Args/Context）、`Arg` 越界、`TryGetInt/TryGetFloat` InvariantCulture、参数数不足/过多 `invalid_arguments` 与用法输出、变参 `MaxArgs=-1`、权限 flags `RequiresWorld/RequiresDeveloper/RequiresCheats` 与组合检查顺序、Handler 异常隔离 `handler_error`、null 结果 `handler_error`、结果工厂不可变与 `WithClearOutput/WithCloseConsole`、空注册表异常。
4. **补全**：命令前缀补全（含别名命中返回规范名）、大小写不敏感、去重、字典序、maxResults 限制、参数建议（参数下标、前缀过滤、空参数、引号未闭合、未知命令、无建议命令）。
5. **历史/会话/内置命令**：环形缓冲容量/丢弃最旧/忽略空白与连续重复/Entries 顺序/索引越界/非法容量；`help`（含 `?` 别名、未知命令失败）、`commands`（含 `cmdlist` 别名、过滤、无匹配、排除 Hidden 而 `help` 仍可查询 Hidden）、`echo`（引号/空参数）、`version`（appVersion、参数过多拒绝）、`history`（默认/条数/正整数校验）、`clear`（清空转录并保留历史）、`exit/close`（CloseConsole 不退出游戏）；会话空输入不记录、失败命令记录、转录容量淘汰、两个独立会话同脚本结果逐项一致（确定性）、注销命令后不可执行、会话补全。
6. **源码/metadata**：控制台核心 13 个 `.cs` 均存在且 `.meta` 存在、GUID 32 位唯一、目录 `.meta` 存在；源码不含 `UnityEngine`/`System.IO`/`System.Reflection`；`verifier/v93/ConsoleCoreCheck.csproj` 存在。

## 未验收 / 顺延

- 真实 Unity 编译、EditMode/PlayMode 未执行；EditMode 测试仅新增未跑。
- App.Contracts `IConsoleService`、App `ConsoleService`、`UI/Panels/ConsolePanel.cs`、快捷键/入口、开局 `consoleEnabled/allowCheats` 字段接线均未实现（见 D266 §5–§6）。
- 具体只读诊断/上帝编辑/垂直层/模拟调试/Mod 命令均未注册；当前仅元命令 help/commands/echo/version/history/clear/exit（close）。
- cvar 存储、`script_docs`/`dump.commands` 导出、`run_script` 批量、Mod 命令注册未实现。
