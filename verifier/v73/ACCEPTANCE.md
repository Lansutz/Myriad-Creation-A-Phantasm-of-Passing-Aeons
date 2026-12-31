# v73 验收记录（D245 事件显著性策略配置化、分组键与 Mod 覆盖）

- 日期：2026-12-31
- 命令：`dotnet run --project verifier/v73/EventSalienceConfigCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均输出 `EVENT_SALIENCE_CONFIG_CHECK_OK assertions=29 wiring=7`。
- 覆盖：
  1. 策略 API：合法校验、Clone 独立性、CopyFrom 全字段/null 安全、负窗口/负衰减/负上限/上限>90/负下限非法、上限 90 合法、自定义 25%/下限 2 生效。
  2. 数据：`Events.json` 根 `saliencePolicy` 四字段值正确，事件总数 >=26，至少 2 事件有 `salienceGroup`，派系事件链共享 `court.faction`。
  3. 接线：`EventDefinition.salienceGroup`、`EventCatalog.SaliencePolicy`、解析/校验 `saliencePolicy`、Reset 重置默认；世界层 `EventSalience.CopyFrom(EventCatalog.SaliencePolicy)`、`GetEventSalienceKey` 分组回落；EditMode 新测试已登记。
- 全量回归：v33–v73 Debug/Release 全过（见 `verifier/runs/v73-runs.log`）。
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1591`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、Mod 局部字段覆盖、UI 明细展示、特质/关系/事态加权 salience。
