# Mellow Market

一个基于 `.NET 9`、`Blazor WebAssembly`、`ASP.NET Core Web API` 和 `PostgreSQL` 的简洁 PC 商城示例。

## 项目结构

- `Mall.Client`: Blazor WebAssembly 前端，只有商品页和购物车页两个主页面。
- `Mall.Api`: ASP.NET Core API，负责商品、认证、购物车和数据库访问。
- `Mall.Contracts`: 前后端共享 DTO / 请求模型。
- `Mall.Tests`: 购物车规则与 API 链路测试。

## 功能概览

- 商品列表来自 PostgreSQL 持久化数据。
- 注册 / 登录使用 `ASP.NET Identity + JWT`。
- 每个登录用户有自己独立的购物车。
- 登录弹窗内完成账号认证，不额外新增第三个页面。
- 提供 8 个演示商品和 3 个演示账号。

## 演示账号

- `ada@mall.local / MallDemo123`
- `linus@mall.local / MallDemo123`
- `grace@mall.local / MallDemo123`

## PostgreSQL 初始化

1. 确保本机 PostgreSQL 服务已经启动，并监听 `localhost:5432`。
2. 使用超级用户执行 [database/init.sql](/D:/work/workplace/用%20AI%20快速生成可运行的后端项目/database/init.sql)。
3. 默认连接串位于 [appsettings.json](/D:/work/workplace/用%20AI%20快速生成可运行的后端项目/Mall.Api/appsettings.json)。

示例命令：

```powershell
psql -U postgres -f .\database\init.sql
```

## EF Core 迁移

仓库已经包含初始迁移，新增模型后可继续使用：

```powershell
dotnet dotnet-ef migrations add <MigrationName> --project .\Mall.Api --startup-project .\Mall.Api --context MallDbContext --output-dir Data/Migrations
```

应用迁移：

```powershell
dotnet dotnet-ef database update --project .\Mall.Api --startup-project .\Mall.Api
```

API 在启动时会自动执行迁移；如果数据库为空也会自动补充种子数据。

## 本地运行

1. 启动 API：

```powershell
dotnet run --project .\Mall.Api
```

2. 启动前端：

```powershell
dotnet run --project .\Mall.Client
```

默认开发地址：

- API: `https://localhost:5025/swagger`
- Client: `https://localhost:5126`

## 测试

```powershell
dotnet test .\Mall.Tests\Mall.Tests.csproj --no-build
```

## 说明

- 当前不包含订单、支付、后台管理。
- 商品图片使用本地 SVG 静态资源。
- 若 PostgreSQL 端口、账号或密码不同，只需调整 API 连接串即可。
