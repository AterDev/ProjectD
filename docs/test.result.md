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
