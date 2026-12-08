# MiniSQLite

MiniSQLite 是一个轻量级、绿色免安装的 Windows SQLite 数据库只读浏览工具。

- 目标框架：.NET Framework 4.8
- 界面框架：Windows Forms
- 目标平台：Windows x64
- 数据库驱动：System.Data.SQLite
- 测试框架：MSTest
- 自动构建：GitHub Actions
- 当前版本：v1.0.0

## 当前阶段

Phase 7：稳定性和发布，已完成。

已实现：

- Phase 1 的项目基础、基础窗口和 CI 流水线
- Phase 2 的只读数据库打开、关闭、重新加载和异常处理
- Phase 3 的对象树、Tables / Views 列表、对象选择和刷新
- Phase 4 的分页数据浏览、NULL / BLOB 显示、行号和复制
- 双击单元格弹窗查看完整内容，支持滚动和复制
- 数据列宽随窗口宽度自动填充
- Phase 5 的 Structure 结构查看（右键表或视图选择 Show Structure 弹窗）
- Phase 6 的搜索框、指定列搜索、参数化查询、BOM 和特殊字符处理
- 暗色低对比度界面（含滚动条、表头和下拉框），右侧直接显示数据表格
- 移除 About 按钮和 About 窗口
- 移除 Data / Structure 标签和底部状态栏
- 全局异常处理，避免未处理异常直接导致程序退出
- SQLite 原生依赖和 x64 运行环境检查
- 打开新数据库失败时保留当前已打开的数据库连接
- 分页数据表释放、查询失败时临时数据释放，减少内存占用
- `--self-test` 启动自检，验证 x64、原生依赖、SQLite、主窗口和只读访问
- CI 发布包校验：必要文件、x64 PE 架构、.NET Framework 4.8、无多余文件、无绝对路径
- `v*` 标签自动创建 GitHub Release 并上传 ZIP

当前版本不会修改任何数据库文件。

## 发布包

文件名：

```text
MiniSQLite-v1.0.0-win-x64.zip
```

解压后直接运行 `MiniSQLite.exe`，不需要安装。

发布包只包含：

```text
MiniSQLite.exe
MiniSQLite.exe.config
System.Data.SQLite.dll
x64\SQLite.Interop.dll
```

运行要求：

- Windows 10 / Windows 11 x64
- .NET Framework 4.8（Windows 10 1903 及更高版本和 Windows 11 已内置）

## 使用

1. 启动 `MiniSQLite.exe`。
2. 点击 `Open`，选择 SQLite 数据库文件。
3. 打开成功后，左侧显示 Tables 和 Views，窗口标题显示当前数据库文件名。
4. 展开 Tables 或 Views，点击表或视图，右侧显示第一页数据。
5. 在搜索框中输入关键字，选择 `All columns` 或指定列，点击 `Search` 或按 Enter。
6. 搜索结果可继续使用 First / Previous / Next / Last 翻页，或在 Rows per page 中切换每页记录数。
7. 点击 `Clear` 清除搜索条件并恢复完整数据。
8. 右键左侧的表或视图，选择 `Show Structure`，弹窗查看字段名称、类型、NULL 属性、默认值和主键信息。
9. 双击单元格可弹窗查看该单元格的完整内容，弹窗支持滚动和复制；右键单元格可复制当前单元格或整行，也可以使用 Ctrl+C 复制选中单元格。
10. 点击 `Refresh` 重新读取数据库对象，点击 `Close` 关闭当前数据库。

## 配置

`MiniSQLite.exe.config` 的 `<appSettings>` 中默认包含以下设置：

| 键 | 默认值 | 说明 |
| --- | --- | --- |
| `BackgroundColor` | `#1E1E1E` | 主背景色，支持 `#RRGGBB`、`R,G,B` 和 .NET 颜色名 |
| `TextColor` | `#dddddd` | 主文字色，格式同上 |
| `WindowSize` | `1380,750` | 初始窗口客户区大小，单位像素 |
| `WindowWidth` / `WindowHeight` | `1380` / `750` | 分别指定宽高，同时存在时优先于 `WindowSize` |

修改背景色或文字色后，其余界面颜色会按基础色自动派生。窗口尺寸不会小于 `900x560`，也不会超过主屏幕工作区。

默认配置：

```xml
<appSettings>
  <add key="BackgroundColor" value="#1E1E1E" />
  <add key="TextColor" value="#dddddd" />
  <add key="WindowSize" value="1380,750" />
  <add key="WindowWidth" value="1380" />
  <add key="WindowHeight" value="750" />
</appSettings>
```

## 自检

在解压目录中运行：

```powershell
.\MiniSQLite.exe --self-test
```

自检会验证：

- 当前进程是否为 x64
- `x64\SQLite.Interop.dll` 是否存在并可加载
- SQLite 版本是否可读取
- 主窗口是否能够初始化
- 是否能以只读方式打开数据库并查询
- 写入操作是否被拒绝

自检结果写入 `self-test.log`，退出码 `0` 表示通过。

## 目录结构

```text
MiniSQLite.sln
src/
  MiniSQLite/
    Controls/
    Forms/
    Helpers/
    Models/
    Services/
    Theming/
    Program.cs
    MiniSQLite.csproj
tests/
  MiniSQLite.Tests/
    ColumnInfoTests.cs
    DatabaseErrorHelperTests.cs
    DatabaseServiceTests.cs
    DataQueryServiceTests.cs
    IdentifierHelperTests.cs
    ProjectSmokeTests.cs
    SchemaServiceTests.cs
    SearchCriteriaTests.cs
    StartupDiagnosticsTests.cs
    TestDatabaseFactory.cs
    ThemeTests.cs
    MiniSQLite.Tests.csproj
.github/
  workflows/
    build_windows_x64_zip.yml
RELEASE_NOTES.md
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

## 自动构建与发布

向 `main` 分支 Push 或手动触发 `Build Windows x64` workflow 后，GitHub Actions 会：

1. 恢复 NuGet 包
2. 使用 MSBuild 编译 Release x64
3. 执行 MSTest 单元测试
4. 生成 `MiniSQLite-v1.0.0-win-x64.zip`
5. 校验发布包内容和 x64 架构
6. 在打包目录中运行 `MiniSQLite.exe --self-test`
7. 上传构建产物，保留 1 天

推送 `v1.0.0` 标签后，还会自动创建 GitHub Release 并上传 ZIP 文件。

## 只读原则

- 使用 SQLite 只读连接模式
- 执行 `PRAGMA query_only = ON`
- 不提供 SQL 编辑器
- 不执行 INSERT、UPDATE、DELETE、CREATE、DROP、ALTER
- 不修改数据库文件
- 不自动修复数据库，不执行 VACUUM

## 第一阶段不包含

SQL 编辑器、SQL 命令执行、数据库写入、新建数据库、结构修改、用户权限、多数据库服务器、数据库修复、图片预览和 BLOB 编辑。
