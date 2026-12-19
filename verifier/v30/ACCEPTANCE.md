# v30 真实 Unity 可用性门禁盘点

## 范围

本版本只审计真实 Unity 验收所需引擎与授权环境是否实际存在，不是 COMPILE_OK、EditMode、PlayMode、WebGL 或发布验收。项目版本以 `MyriadCreation/ProjectSettings/ProjectVersion.txt` 为准，目标为 Unity 6000.6.3f1。v29 的 Git 恢复结论与此前 .NET 验证结论保持独立。

## 必须满足

1. 检查命令搜索路径、常见 Unity 安装目录、工作区／应用目录的有界可执行文件搜索和系统包记录，不能仅因 `unity-editor` 不在 PATH 就断言未安装。
2. 只检查授权环境变量名称和常见许可目录是否存在，不读取、输出、提取或伪造许可证与凭据，不绕过激活机制。
3. 若发现匹配引擎，后续必须实际运行 batchmode 并保存真实退出码、编译日志和测试 XML；若未发现，则明确记录真实 Unity 验收暂不可执行，不生成伪 COMPILE_OK 或测试通过文件。
4. 记录项目要求版本、实际发现的引擎数量和授权环境发现情况；没有引擎时不得声称版本匹配。
5. 所有发现命令及结果追加到 `verifier/runs/v30-runs.log`，v29 及更早目录不覆盖，verifier/README.md 只追加 v30 索引。

## 保留边界

本盘点不安装来路不明引擎、不伪造许可证，也不关闭真实 Unity 编译、EditMode／PlayMode、整世界 Unity 存档往返、WebGL、浏览器或发布欠账。环境具备后仍需另建版本执行这些验收。
