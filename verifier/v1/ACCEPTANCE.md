# V1 欠账核销验收标准

范围：以 DESIGN_CHARTER.md、SYSTEM_MASTER_PLAN.md、DECISIONS.md、PROJECT.md 的现行记录为准；历史已作废项不重新施工。

1. 建立带路径和当前状态的欠账清单，区分代码欠账、验证欠账、发布欠账，禁止把历史完成项重复列为待办。
2. P11.7：落实 Save.World 折入 Simulation 的 A2 最终形态；保持 Core ← World ← Simulation，UI 仅经 Core Contracts / IWorldReadModel 读取，不新增 UI → Simulation 可变状态依赖。
3. 所有本轮改动必须有对应回归或源码门禁；可用检查实际执行并通过，失败必须修复或准确记录阻塞。
4. 存档、遗传、编年史等既有独立检查不得因本轮重构退化；不得伪造 Unity、Test Runner、WebGL、浏览器或发布结果。
5. 真实 Unity COMPILE_OK、EditMode/PlayMode、WebGL 构建与浏览器验收必须实际执行才允许标记完成；环境或许可证阻塞必须单独保留证据。
6. 不提交、不推送、不发布，除非用户另行明确授权；不修改权威历史记录来掩盖未完成状态。

每次执行均向 verifier/runs/ 追加时间戳、命令、退出码和关键输出。后续改变验收口径时新建 v2，不覆盖 v1。
