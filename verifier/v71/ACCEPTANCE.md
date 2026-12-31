# v71 验收（D243 持续事态应对方式、漂移分解与编年史）

- 命令：`PROJECT_ROOT=$PWD dotnet run --project verifier/v71/SituationApproachesCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 输出：`SITUATION_APPROACHES_CHECK_OK assertions=31 wiring=5`
- 覆盖：approach 定义校验（重复 key/负成本/NaN 漂移）、SetApproach 边界、有效漂移与漂移分解、Tick 按有效漂移、清空与快照；Situations.json approaches 与 Events.json SituationSetApproach 效果；世界层预检 unknown_approach、逐日成本扣除、Resolved/Failed 编年史；EditMode 与 D243 文档/资料笔记。
- 未完成：Approach UI/取舍预览、结构化故事筛选器、真实 Unity 验收。
