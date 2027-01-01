# v82 验收记录（D254 属性层校准：12 项基本能力检定）

- 日期：2027-01-01
- 命令：`dotnet run --project verifier/v82/BasicAbilityLayerCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均 `BASIC_ABILITY_LAYER_CHECK_OK assertions=28 wiring=2`。
- 覆盖：12 项基本能力取值、四组归类、组平均值（60/50/70/40）、基本能力修正（80→+3、情境+2）、专长派生（Prowess 基础 64×训练 0.8）作技能修正、优劣势抵消与 diceOverride 清模式重建分布、基本能力状态来源（低健康命中力量/耐力不命中洞察；高压力命中逻辑/魅力不命中观察/力量；Resolve 档次）、源码接线。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、事件 JSON 迁移。
