# Team Workflow（本项目）

## 角色
- **Lead**：读代码 → 定接口 → 实现 → 编译/测试 → 汇总。
- **Code Auditor（只读 subagent）**：独立复审 diff 与现有系统一致性；不改文件、不跑 Unity batchmode。
- **Verifier（可选）**：在 Lead 测试完成后复核结果文件与回归基线；不并行跑 Unity。

## 硬性门禁（每批）
1. **读**：`codebase-first` 技能流程；写“现有事实”表（文件:行）。
2. **定**：先写接口/迁移映射，再写代码；命名先定义。
3. **改**：小步补丁；不新增平行系统，接现有创建/存档/UI 入口。
4. **编译**：使用工程版本对应的 Unity 批处理入口 `MyriadCreation.Editor.BatchCompileCheck.Run`，必须看到 `COMPILE_OK`；本机脚本只是包装，不能替代结果检查。
5. **测试**：新增测试后分别运行 Unity Test Framework 的 EditMode 与 PlayMode，保存 XML 结果并对比基线，不允许新增失败。
6. **审计**：挂起只读 subagent 复审；Lead 处理结论后才能报完成。
7. **记录**：更新技能参考/文档；未提交状态明确告知。

## 当前基线
- 全量 EditMode：以最近一次真实 Unity `Logs/editmode-results.xml` 为准；最近已记录的完整基线为 2026-11-14 P11：1111 例、1099 通过、11 Explicit、零失败、零 warning CS（见 `PROJECT.md` / D168）。
- Play Mode：`Logs/playmode-results.xml`（-nographics，无像素断言）与 `Logs/playmode-gfx-results.xml`（有图形设备，真像素断言）应分别保留结果；改动场景/渲染/UI 后必须重跑两条，旧结果不能冒充当前验证。
- 2026-11-29 聚落内视批：精确 Unity 6000.6.3f1 + WebGL 已真实启动，但许可证授权失败、退出码 198，未进入脚本编译；本批没有新的编译/测试 XML，仍以上述 D168 为最近完整基线，详见 D169。
- 当前总计划：`docs/plan-v3/SYSTEM_MASTER_PLAN.md`；设计约束：`docs/plan-v3/DESIGN_CHARTER.md`；决策：根目录 `DECISIONS.md`。文档入口见 `docs/README.md`，不要再引用 `docs/archive/` 内的旧总纲或旧架构规则。
- SaveVersion：18（唯一值以 `GameConstants.SaveVersion` 为准）。
- 程序集：Core ← World ← Simulation；World 不得引用 Simulation。**旧单块程序集 `CivilizationEvolution.Runtime` 已删除（Round 11 B 线第二步 b：20 旧目录 + 旧 asmdef + `_Recovery`，备份 `D:/TEMP/legacy-runtime-backup.tar.gz`）；删除后编译 + 全量测试全绿。**
- 场景：`Assets/Scenes/Main.unity` 已从 HEAD 恢复并重绑 4 个脚本 GUID（Bootstrap/GameManager/GameWorld/MapRenderer）；恢复时被 `_Recovery/0.unity` 覆盖的版本留在备份里，不要再回退到它。
- 注意：`JsonUtility.FromJson` **不认** `[FormerlySerializedAs]`，旧键迁移必须走 `SaveJsonMigration` 这类显式入口。
- 注意：恢复过程重生成过 `.meta` GUID，凡是旧引用（场景/asset/TMP Settings）都要按"当前 meta GUID"重新核对；TMP Settings 的 linebreaking 两处引用已修。

## 命名约定
- 点组：`SiteMode`（定居点组/据点组/营地组），组决定锚点代码分支。
- 锚点：内部空间/关系节点，不对外显示该词。
- 关系：结构事实（领属/附庸/宗主/占领/委任/建制/雇佣/指挥/驻扎/空间从属/行政区划/朝贡）。
- 契约：协议（特许状/雇佣合同/贸易协定/同盟条约/纳贡协议），与关系分离。
- 机制：过程（武装殖民等），不是关系名。
