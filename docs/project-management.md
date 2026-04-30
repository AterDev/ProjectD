# 项目管理系统产品说明

## 🎯 产品定位

项目管理系统面向企业内部研发、测试、交付和管理团队，提供接近成熟项目制产品的闭环能力：从用户登录、项目立项、工作流编排、成员协作，到任务执行、评论、工时登记和报表导出，均在同一工作台内完成。

当前版本已具备可落地的生产基础能力，不再是仅能演示的 MVP。

## ✅ 当前能力

| 模块 | 能力 |
| --- | --- |
| 登录认证 | 同时支持 **系统内账号密码登录** 与 **SSO 登录入口**；两者最终统一签发内部 JWT，走同一鉴权链路 |
| 项目管理 | 管理项目名称、标识、预算、计划周期、预计工期、负责人、状态和默认工作流 |
| 迭代管理 | 支持项目下创建迭代，维护目标、起止时间和迭代边界校验 |
| 成员管理 | 支持按邮箱添加项目成员，配置显示名、项目角色和投入占比，并阻止重复成员 |
| 工作流管理 | 支持创建多步骤工作流，设置默认工作流，定义步骤名称、执行角色和自动分配策略 |
| 任务管理 | 支持任务创建、状态流转、优先级、处理人、截止日期、预估工时和默认工作流继承 |
| 执行记录 | 任务支持执行内容维护、评论活动、状态变更活动和工时登记活动 |
| 富文本体验 | 前端支持 Markdown 风格文本编辑、实时预览、图片上传后插入内容 |
| 附件存储 | 提供本地文件存储能力，可配置存储根目录、访问路径、大小限制和图片扩展名 |
| 统计报表 | 提供项目数、活跃项目数、任务数、完成任务数、预算/成本和工时统计数据 |
| 导出 | 支持按项目导出 CSV 报表 |
| 国际化 | Angular 前端完整支持中文、英文双语资源 |

## 🧱 技术实现

### 后端

- 项目管理模块：`src/Modules/ProjectManagementMod`
- 系统认证模块：`src/Modules/SystemMod`
- 实体定义：
	- `src/Definition/Entity/ProjectManagementMod/ProjectEntities.cs`
	- `src/Definition/Entity/SystemMod/SystemEntities.cs`
- EF Core 上下文：`src/Definition/EntityFramework/AppDbContext/DefaultDbContext.cs`
- 数据迁移：`src/Definition/EntityFramework/Migrations`
- 本地文件存储：
	- `src/Definition/Share/Implement/LocalStorageOption.cs`
	- `src/Definition/Share/Implement/LocalFileStorageService.cs`
- API：
	- 项目管理：`/api/project-management/*`
	- 系统用户：`/api/systemuser/*`
	- 系统角色：`/api/systemrole/*`

### 前端

- 页面：`src/ClientApp/WebApp/src/app/pages/project-management/index`
- 服务：`src/ClientApp/WebApp/src/app/services/project-management.service.ts`
- 登录页：`src/ClientApp/WebApp/src/app/pages/login`
- 国际化资源：
	- `src/ClientApp/WebApp/src/assets/i18n/zh-CN.json`
	- `src/ClientApp/WebApp/src/assets/i18n/en-US.json`

## 🔐 权限与登录模型

### 登录方式

系统支持两种登录路径：

1. **系统登录**：测试阶段使用本地用户/角色体系，通过 `/api/systemuser/authorize` 获取 JWT。
2. **SSO 登录**：保留 Microsoft / Google 等外部登录入口，外部身份成功后仍然换发内部 JWT。

### 权限约束

- 普通业务接口使用 `WebConst.User` 策略。
- 系统用户/角色管理使用 `WebConst.AdminUser` 策略。
- `userinfo` 接口允许普通登录用户访问，用于前端获取当前用户信息。

## 📝 任务协作模型

任务在当前版本具备以下执行闭环：

1. 创建任务时可填写描述、执行内容、处理人、优先级和工时。
2. 若项目设置了默认工作流，任务可自动继承该工作流。
3. 状态流转会自动记录活动历史。
4. 执行内容更新、评论、工时登记也会写入活动流。
5. 任务详情页可查看实时活动记录与累计工时。

## 🖼️ 图片上传与本地存储

本地存储通过 `LocalStorage` 配置节点启用，支持：

- 存储根目录配置
- 静态访问路径配置
- 最大文件大小限制
- 图片扩展名白名单

前端编辑器支持上传图片，并以 Markdown 图片语法插入描述、执行内容或评论区域。

## 📊 报表与看板

当前产品提供两类视图：

- **管理看板**：项目、活跃项目、任务、已完成任务等总览指标
- **项目工作台**：按任务状态查看看板列，快速推进任务生命周期

CSV 导出当前包含：任务标题、所属迭代、状态、优先级、处理人、预估工时、实际工时和截止日期。

## 🧪 验证方式

### 已完成验证

- 前端：`pnpm build` ✅
- 后端集成测试：`dotnet test --project .\tests\ApiTest\ApiTest.csproj` ✅

### 已覆盖核心流程

- 创建角色
- 创建用户
- 本地账号登录
- 获取当前用户信息
- 创建工作流
- 创建项目并绑定默认工作流
- 创建项目迭代
- 添加项目成员
- 创建任务
- 更新任务执行内容
- 评论任务
- 记录工时
- 流转任务状态到完成

## 🚀 后续建议

1. 为任务详情增加附件列表与图片画廊视图。
2. 将项目管理前端 API 替换为自动生成的 OpenAPI 客户端。
3. 为项目成员权限增加更细粒度动作控制，例如导出、编辑工作流、删除项目。
4. 增加更多图表型报表，例如按迭代完成率、成员工时分布、预算消耗趋势。
