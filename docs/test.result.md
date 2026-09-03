# 2026-09-03 Perigon 基础框架升级记录

## 升级方式

- 使用 Perigon CLI `1.2.0` 执行 `perigon update`，27 个模板变更全部应用。
- 重点同步了租户上下文与全局查询过滤器、EF Core 数据工厂、声明转换、Web 中间件、Hash/AES 安全实现、ImageSharp 图片验证码和 Excel 流式处理。
- 清空迁移目录后，通过现有 `scripts/EFMigrations.ps1` 生成全新迁移 `20260903081227_PerigonTemplateUpdate`，包含当前完整模型及租户维度唯一索引。

## 本轮兼容修复

- 为 Toolkit 补齐免费的 SixLabors ImageSharp 依赖，并避免使用需要商业许可证的 Drawing 版本。
- 保留 `TenantDbFactory` 兼容入口，新增 `AppDbFactory` 注册，避免现有模块构造函数失配。
- 恢复本地文件存储注册与静态文件映射，并在迁移初始化和测试模型写入前设置租户上下文。
- 补齐 Admin/Api 服务的 `Components:IsMultiTenant=false` 配置，保持本项目单租户默认行为。
- 恢复业务异常的真实 HTTP 状态码，并为未处理请求异常增加日志。
- 为 AdminService 增加 EF Core Design 依赖，使现有迁移脚本可继续使用。

## 最终验证

- `dotnet build .\ProjectD.slnx --nologo`：✅ 0 警告、0 错误。
- `dotnet test --project .\tests\ApiTest\ApiTest.csproj --no-ansi --no-progress`：✅ 5/5 通过。

---

# 测试结果记录

## ✅ 本次验证范围

### 前端构建

- 项目：`src/ClientApp/WebApp`
- 执行结果：通过
- 说明：构建前自动生成 i18n keys，项目管理页面新版模板、样式、编辑器与双语资源均参与编译。
- 备注：本轮已将项目管理页样式迁移到全局样式表，组件样式预算告警已消除。

### 后端集成测试

- 项目：`tests/ApiTest/ApiTest.csproj`
- 执行结果：通过
- 汇总：`total: 5, failed: 0, succeeded: 5, skipped: 0`

## 🧪 已执行测试项

### System 模块

- `LocalUserFlow_ShouldCreateRoleUserAndReturnCurrentUserInfo`
- 覆盖内容：
  - 创建角色
  - 查询内置 `User` 角色
  - 创建系统用户
  - 本地账号密码登录
  - 获取当前登录用户信息
  - 验证普通用户可访问 `userinfo`

### ProjectManagement 模块

- `ProjectManagementCoreFlow_ShouldCreateProjectAndCompleteTaskLifecycle`
- `UploadSvgImage_ShouldRejectUnsupportedFileType`
- `UpdateProjectOwner_ShouldTransferProjectAccessToNewOwner`
- 覆盖内容：
  - 创建角色与项目用户
  - 用户登录获取 JWT
  - 创建工作流
  - 创建项目并绑定默认工作流
  - 验证未传 `OwnerEmail` 时创建者自动成为项目 Owner
  - 创建项目迭代
  - 添加项目成员
  - 创建任务
  - 更新执行内容
  - 添加评论活动
  - 记录工时
  - 任务状态流转到完成
  - 查询任务详情与活动记录
  - 查询项目详情与仪表盘数据
  - 验证 `.svg` 上传被拒绝
  - 验证项目 Owner 变更后，新 Owner 获得访问权限，旧 Owner 不再保留隐式 Owner 权限

### 数据模型验证

- `ProjectAggregate_ShouldPersistIterationsTasksAndTimeEntries`
- 覆盖内容：
  - `ProjectItem`、`ProjectIteration`、`WorkItem`、`TimeEntry` 基本持久化关系验证

## 🔧 本轮修复中发现并处理的问题

1. `ProjectManagementMod` 缺少上传相关 `using`，导致集成测试构建时失败。
2. 缺少 EF Core 迁移，测试环境数据库未创建 `Tenants`、`SystemUsers` 等表。
3. `SystemUserController` 在类级别使用 `AdminUser` 策略，导致普通用户访问 `userinfo` 被错误拦截；已调整为仅对管理动作启用管理员策略。
4. SSO 首次登录在单租户匿名上下文下可能拿不到有效 `TenantId`；已改为自动解析默认租户。
5. 项目创建未填写 `OwnerEmail` 时，创建者可能失去后续项目访问权限；已默认回填当前登录用户邮箱并创建 Owner 成员。
6. 项目权限校验在邮箱缺失时曾存在单租户放行逻辑；已改为默认拒绝，避免越权。
7. 本地图片上传默认允许 `.svg`；已移除允许列表并增加回归测试。
8. 多租户模式下本地登录在缺失租户上下文时曾可能跨租户命中账号；已改为直接拒绝登录。
9. 项目 `OwnerEmail` 变更时，`ProjectMembers` 未同步导致授权语义不一致；已同步 Owner 成员并补回归测试。
10. `OpenTelemetry.*` 依赖存在 `NU1902` 漏洞告警；已升级到补丁版本并启用传递依赖版本钉住。
11. `index.scss` 超过 Angular `anyComponentStyle` 预算；已迁移项目管理页样式到全局 `styles.scss` 并消除预算告警。

## 📌 当前已知告警

- 当前轮验证未发现新的构建阻断问题或编译告警。

## 📍结论

 当前版本已完成本轮审查问题修复，并通过以下验证：

- 后端：`dotnet build .\ProjectD.slnx` ✅ 通过（无编译告警）
- 前端：`pnpm build` ✅ 通过（已清除 `index.scss` budget warning）
- 测试：`tests/ApiTest/ApiTest.csproj` ✅ 5/5 通过

可继续进入下一轮审查或提交阶段。

---

# 2026-09-03 最新模板手动更新后的回归修复

## 修复内容

- 移除 `SystemUserManager` 和 `ProjectManagementManager` 对已删除 `_isMultiTenant` 字段的依赖；单租户与多租户统一通过 `TenantId` 和 `ContextBase` 全局租户过滤处理。
- 允许匿名登录先使用租户目录上下文解析默认租户，再绑定租户数据库上下文；租户数据写入仍强制要求有效 `TenantId`。
- 租户索引约定仅改写唯一索引，非唯一外键索引交由 EF Core 关系约定维护，避免索引名称冲突。
- 恢复 `BusinessException` 携带的真实 HTTP 状态码，修复预期 404/400 被错误返回为 500 的问题。

## 回归验证

- `dotnet build .\ProjectD.slnx --nologo`：✅ 0 警告、0 错误。
- `dotnet test --project .\tests\ApiTest\ApiTest.csproj --no-build --no-ansi --no-progress`：✅ 5/5 通过。
- 负责人转移定向测试：✅ 1/1 通过。
- 非法 SVG 上传定向测试：✅ 1/1 通过。
- `dotnet ef migrations has-pending-model-changes -c DefaultDbContext --project .\src\Definition\EntityFramework\EntityFramework.csproj --startup-project .\src\Services\AdminService\AdminService.csproj --no-build`：✅ 无待迁移模型变化。
- `pnpm build`（`src\ClientApp\WebApp`）：✅ 构建完成。
- 静态检查：✅ `src`/`tests` 中无 `_isMultiTenant` 残留。

---

# 2026-09-03 迁移目录清理与全量重生成验证

## 处理结果

- 直接删除 `src/Definition/EntityFramework/Migrations` 目录，移除其中的历史迁移、快照和此前生成的增量迁移。
- 未为删除流程新增脚本逻辑，使用现有 `scripts/EFMigrations.ps1 -Name PerigonTemplateUpdate` 重新生成全新迁移。
- 新迁移 `20260903081227_PerigonTemplateUpdate` 为完整初始迁移，包含建表、索引和外键操作；唯一索引包含 `TenantId`，关系外键索引保持非唯一。

## 验证

- `pwsh -NoProfile -File .\scripts\EFMigrations.ps1 -Name PerigonTemplateUpdate`：✅ 生成成功。
- `dotnet build .\ProjectD.slnx --nologo`：✅ 0 警告、0 错误。
- `dotnet ef migrations has-pending-model-changes ...`：✅ `No changes have been made to the model since the last migration.`
- `dotnet ef migrations list ...`：✅ 仅列出 `20260903081227_PerigonTemplateUpdate`。

迁移列表查询时 AdminService 直启环境没有 AppHost 注入的数据库连接字符串，因此 EF 会输出无法读取已应用状态的警告；本次仅生成设计时迁移文件，未执行数据库变更。
