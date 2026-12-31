# D250 被动检定与团体检定（2027-01-01）

> 按大宪章 §0.6–0.7 盘点 TRPG 检定模块（D216b/D246/D247）后补齐长期挂账的被动检定/团体检定。

## 1. 现状与缺口

- 现有 `TabletopCheckEngine` 只有主动单项掷骰与优势/劣势（D247）；`TabletopContest` 为多人拼点。
- 缺少不掷骰的被动检定（如察觉/被动洞察类规划门槛）与“全队各掷一次、至少半数通过”的团体检定；事件选项/规划执行器此前只能退化为单人掷骰或伪随机。

## 2. 设计

- `TabletopCheckRules` 增 `passiveBase=10`、`passiveAdvantageBonus=5`（可配置）。
- `TabletopPassiveCheck.Evaluate(profile, difficulty, rules, checkId)` → `TabletopPassiveCheckResult`：`total = passiveBase + modifier + rollModeAdjustment`（优势 +bonus、劣势 -bonus、普通 0），`margin` 与 `outcome` 复用 `TabletopCheckEngine.ResolveOutcome` 同一档位（critical/success/partial/failure），`successProbability` 复用主动检定分布概率，便于 UI 说明“若主动掷骰的成功率”。
- `TabletopGroupCheck`：`NeededSuccesses(n)=ceil(n/2)`（n=0→0）；`ComputeSuccessProbability` 按独立二项卷积精确合成逐人成功概率；`Resolve(profiles, participantIds, difficulty, rng, rules, checkId)` 逐人调用 `TabletopCheckEngine.Resolve`，记录 `participants[].participantId/check/countsAsSuccess`，`groupSucceeds = n>0 && successes>=needed`、`allSucceeded`，并保留 `successes/neededSuccesses` 供部分后果使用；null profile 抛参数异常，不给隐性默认。

## 3. 测试与验证

- EditMode `PassiveAndGroupChecks_FollowHalfMajorityAndPassiveAdjustments`。
- `verifier/v78/GroupPassiveCheck`：被动精确值/优势+5/劣势-5 落入部分成功/大成功/自定义规则/概率一致；所需成功数 0..5；2 人 0.75、3 人 0.5、混合独立概率、空集 0；固定修正多数成功/少数失败/全员成功/空团失败/单人等同单项；参与者 id 保留与源码接线。Debug/Release `GROUP_PASSIVE_CHECK_OK assertions=20 wiring=3`。
- v33–v78 全量 Debug/Release 与 A2 随后执行。

## 4. 未完成

- 尚未把被动检定/团体检定接入具体事件选项或规划执行器门槛（本批为规则核心与契约）；协助/Help、优劣势来源自动抵消、真实 Unity 验收与 D215 仍顺延。
