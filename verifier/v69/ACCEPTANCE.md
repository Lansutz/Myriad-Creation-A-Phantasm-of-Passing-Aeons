# v69 验收（D241 持续事态目录/世界/存档接入）

- 命令：`PROJECT_ROOT=$PWD dotnet run --project verifier/v69/SituationWorldCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 输出：`SITUATION_WORLD_CHECK_OK assertions=40 wiring=7`
- 覆盖：Situations.json 解析与 2 条事态边界/阈值/事件引用、Events.json 保留；SituationCatalog Base+Mods 覆盖、校验与引用告警；ContentRegistry 初始化；GameWorld 注册/每日 Tick/阶段事件入延迟队列；EventSystemSaveData.situations 与 SaveSystem 捕获恢复；D241 文档与资料笔记存在。
- 未完成：`SituationStart/SituationAdjust` 事件效果、Approach、编年史/故事筛选、UI、真实 Unity 验收。
