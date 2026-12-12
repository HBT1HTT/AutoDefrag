# AutoDefrag 1.9.9 更新说明（预览版）

发布日期：2026-12-12

- 版本：1.9.9（FileVersion 1.9.9.0）
- 平台：Windows 10/11 x64
- 文件：`publish/AutoDefrag.exe`（自包含单文件，压缩，已嵌入图标，目标机无需安装 .NET）
- SHA256：`96409F9DD6CAB9692084CC78333DBC894D5AFE7BC22274303A7D02FD2A6C4F3B`
- 性质：独立代码审查后的缺陷修复（不改变配置结构，配置版本仍为 v10）
- 发布标记：`v1.9.9-preview`（pre-release，不发布正式版）

## 一、修复的缺陷

1. **高：全部候选被跳过时仍判定“成功”**
   - 现象：选中的文件全部因占用、只读或无权限而被跳过时，`Succeeded=0 / Failed=0 / Skipped>0`，结果仍为“成功”、退出码 0，并播放完成提示音。
   - 修复：无成功重写时统一判为“无可改善”，退出码改为非 0；报告与提示明确列出跳过原因。
   - 位置：`Rewrite/LargeClusterRunner.cs`、`Rewrite/RewriteCommand.cs`

2. **高：碎片复算失败被写成 0%**
   - 现象：重新分析失败且已分析簇数 ≤0 时，处理后碎片率直接返回 `0.0`，报告显示“降到 0%”，属于假数据。
   - 修复：返回 `null`，报告统一显示“未复核（未知）”；日志与汇总使用同一格式化口径。
   - 位置：`Rewrite/LargeClusterRunner.cs`、`Rewrite/RewriteReport.cs`

3. **中：备份在最终元数据校验通过前被删除**
   - 现象：`File.Replace` 成功后先删除备份，再做时间戳/属性恢复，且后者吞异常；元数据恢复失败时已无备份可回滚，结果仍为“成功”。
   - 修复：时间戳/属性写回并回读校验通过后，才删除备份；校验失败立即回滚。
   - 位置：`Rewrite/RewriteExecutor.cs`

4. **中：CPU 挂起/恢复状态与真实结果不一致**
   - 现象：`TrySuspend`/`TryResume` 失败时仍切换到 `Suspended`/`Running`，并清零计数，随后对未挂起进程执行恢复。
   - 修复：仅在实际调用成功时切换状态；失败保留原状态并做半程重试。
   - 位置：`DefragEngine.cs`

5. **中：停止标记竞态与残留**
   - 现象：worker 启动时无条件清理停止标记，用户刚提交的停止请求可能被抹掉；只读预览会被上次残留标记提前截断。
   - 修复：新增统一的 `StopFlag.cs`，停止请求携带 runid；worker 只清理上次残留；预览不再响应残留标记。
   - 位置：`StopFlag.cs`（新增）、`WorkerService.cs`、`WorkerHost.cs`、`MainViewModel.cs`、`DefragEngine.cs`、`Rewrite/RewriteCommand.cs`

6. **低：测试实例互斥量互相阻塞**
   - 现象：任务互斥量名固定，不随 `--instance` 变化。
   - 修复：互斥量名按 `--instance` 隔离。
   - 位置：`AppPaths.cs`、`TaskGate.cs`、`App.xaml.cs`

7. **低：误导性文案**
   - 现象：用户手动开启“允许大簇卷系统整理”后，计划说明仍写“系统整理默认跳过”。
   - 修复：文案随开关状态变化。
   - 位置：`DefragEngine.cs`

8. **构建告警**：按 SDK 推荐方式配置 PerMonitorV2（项目属性 + 启动期 API 调用），移除 manifest 中手写 DPI 节点，消除 WFO0003 警告。高 DPI 行为保持不变。

### 审查更正

此前审查中“SACL 未还原却按完整 SDDL 比对”为误判：`SecurityInformationAll` 常量名虽如此，实际取值 `0x7` 是 OWNER|GROUP|DACL，并不包含 SACL(`0x8`)。本次将其重命名为 `OwnerGroupDaclSecurityInformation` 以消除歧义，并在 README 明确 ACL 保留范围。

## 二、验证范围

- Release 构建：0 错误、0 警告（使用本地 .NET SDK 10.0.403）。
- 单文件产物：FileVersion 1.9.9.0，体积 70,138,094 字节，SHA256 见文件头。
- 只读预览：在独立临时数据目录与隔离实例下执行 `--dry-run --quiet`，退出码 0，进度/引擎日志无异常；未对真实固定盘执行整理或文件重写。
- 仓库内无自动化测试项目，未做真实磁盘重写回归；涉及重写事务的修复以静态审查与编译验证为主。

## 三、产物

- `AutoDefrag.exe`：自包含压缩单文件，已嵌入图标。
- `AutoDefrag-1.9.9-src.zip`：对应 tag `v1.9.9-preview` 的源码。
- `RELEASE_NOTES.md`：本说明。
