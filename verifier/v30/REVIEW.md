# v30 Unity 可用性盘点复核

## 实际结果

- 项目要求版本确认为 Unity `6000.6.3f1`，修订信息为 `45d8eee7de74`。
- PATH、常见安装根目录，以及 `/opt`、`/usr/local`、`/root`、`/mnt/agents`、`/app`、`/usr/share` 的有界搜索均未发现 Unity／UnityHub 可执行文件。
- 系统包记录未发现 Unity，环境变量名称未发现 Unity／许可证相关项，常见许可目录不存在。没有读取任何凭据或许可证内容。
- 可复现审计输出：`UNITY_ENVIRONMENT_AUDIT_OK required_version=6000.6.3f1 unity_executables=0 unity_packages=0 unity_or_license_env_names=0 license_directories=0 compile_run=0 editmode_run=0 playmode_run=0 webgl_run=0 reason=engine_not_installed`，exit 0。

## 结论边界

这里的 `AUDIT_OK` 只表示“环境不存在”的盘点结论经复核成立，不表示 Unity 编译或测试通过。当前没有可执行的真实引擎，因此本轮不能生成真实 COMPILE_OK、EditMode／PlayMode XML、整世界 Unity 存档往返、WebGL、浏览器或发布验收结果，也未生成这些伪证据。

未安装第三方来路不明引擎，未绕过激活或许可证机制。若后续提供官方 Unity 6000.6.3f1 与有效授权，应另建 verifier 版本实际执行 batchmode 编译和测试。总目标不因此标记完成或整体阻塞，其他可施工架构与机制工作仍可继续。
