# MiniSQLite

MiniSQLite 是一个轻量级、绿色免安装的 Windows SQLite 数据库只读浏览工具。

- 目标框架：.NET Framework 4.8
- 界面框架：Windows Forms
- 目标平台：Windows x64
- 数据库驱动：System.Data.SQLite
- 测试框架：MSTest
- 自动构建：GitHub Actions

## 当前阶段

Phase 3：对象浏览。

已完成：

- Phase 1 的项目基础、基础窗口和 CI 流水线
- Phase 2 的只读数据库打开、关闭、重新加载和异常处理
- 从 `sqlite_master` 读取表和视图列表
- 左侧对象树按 Tables / Views 分组显示
- 表和视图使用不同图标
- 点击表或视图后显示当前选中对象
- 打开数据库后自动加载对象列表
- 刷新时重新读取数据库对象并尽量保留当前选择
- 自动隐藏 `sqlite_` 开头的系统内部对象

数据浏览、结构浏览和搜索功能将在后续阶段实现。当前版本不会修改任何数据库文件。

## 使用

1. 启动 `MiniSQLite.exe`。
2. 点击 `Open`，选择 SQLite 数据库文件。
3. 打开成功后，左侧显示 Tables 和 Views，状态栏显示数据库路径。
4. 展开 Tables 或 Views，点击表或视图，状态栏显示当前选中的对象。
5. 点击 `Refresh` 重新读取数据库对象，点击 `Close` 关闭当前数据库。

## 目录结构

```text
MiniSQLite.sln
src/
  MiniSQLite/
    Forms/
    Helpers/
    Models/
    Services/
    Program.cs
    MiniSQLite.csproj
tests/
  MiniSQLite.Tests/
    DatabaseServiceTests.cs
    ProjectSmokeTests.cs
    SchemaServiceTests.cs
    TestDatabaseFactory.cs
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
