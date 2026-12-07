# MiniSQLite

MiniSQLite 是一个轻量级、绿色免安装的 Windows SQLite 数据库只读浏览工具。

- 目标框架：.NET Framework 4.8
- 界面框架：Windows Forms
- 目标平台：Windows x64
- 数据库驱动：System.Data.SQLite
- 测试框架：MSTest
- 自动构建：GitHub Actions

## 当前阶段

Phase 1：项目基础。

已完成：

- Solution 与项目结构
- WinForms 基础主窗口
- MSTest 测试项目
- NuGet 依赖配置
- GitHub Actions 自动编译、测试和打包流程

数据库打开、对象浏览、数据浏览、结构浏览和搜索功能将在后续阶段实现。当前版本不会修改任何数据库文件。

## 目录结构

```text
MiniSQLite.sln
src/
  MiniSQLite/
    Forms/
    Helpers/
    Program.cs
    MiniSQLite.csproj
tests/
  MiniSQLite.Tests/
    ProjectSmokeTests.cs
    MiniSQLite.Tests.csproj
.github/
  workflows/
    build_windows_x64_zip.yml
```

## 本地构建

需要安装：

- Visual Studio 2022，或 MSBuild
- .NET Framework 4.8 Developer Pack

命令行构建：

```powershell
msbuild MiniSQLite.sln -t:Restore -p:Configuration=Release -p:Platform=x64
msbuild MiniSQLite.sln -t:Build -p:Configuration=Release -p:Platform=x64
dotnet test tests\MiniSQLite.Tests\MiniSQLite.Tests.csproj -c Release -p:Platform=x64
```

## 自动构建

向 `main` 分支 Push 或手动触发 `Build Windows x64` workflow 后，GitHub Actions 会：

1. 恢复 NuGet 包
2. 使用 MSBuild 编译 Release x64
3. 执行 MSTest 单元测试
4. 生成 `MiniSQLite-win-x64.zip`
5. 上传构建产物，保留 1 天

## 只读原则

- 使用 SQLite 只读连接模式
- 执行 `PRAGMA query_only = ON`
- 不提供 SQL 编辑器
- 不执行 INSERT、UPDATE、DELETE、CREATE、DROP、ALTER
- 不修改数据库文件
- 不自动修复数据库，不执行 VACUUM

## 第一阶段不包含

SQL 编辑器、SQL 命令执行、数据库写入、新建数据库、结构修改、用户权限、多数据库服务器、数据库修复、图片预览和 BLOB 编辑。
