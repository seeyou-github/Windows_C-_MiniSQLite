# 开发说明

## 技术约束

- C# + WinForms
- .NET Framework 4.8，不得升级到 .NET 6/8/10
- Windows x64
- System.Data.SQLite
- MSTest
- MSBuild Release x64
- GitHub Actions 自动构建

## 分层结构

- `Forms`：窗口、布局、用户交互
- `Controls`：可复用 UI 控件（后续阶段）
- `Models`：数据模型，如 `DatabaseObject`、`PageResult`、`SearchCriteria`
- `Services`：数据库连接、结构读取、数据查询、启动诊断和自检
- `Helpers`：通用辅助功能、错误消息映射
- `Tests`：MSTest 自动化测试

数据库访问逻辑不得直接写入 Form。

## 当前实现

Phase 7 已完成，版本 v1.0.0。

Phase 7 新增：

- `Helpers/NativeDependencyException.cs`：SQLite 原生依赖或运行环境异常
- `Services/StartupDiagnostics.cs`：检查 x64 进程、SQLite 原生库路径和 SQLite 版本
- `Services/SelfTestRunner.cs`：`--self-test` 启动自检，验证主窗口、数据库打开、查询和只读写入拦截
- `Program.cs`：全局异常处理、自检入口
- `Helpers/DatabaseErrorHelper.cs`：补充原生库缺失、架构错误、文件被阻止、超时、内存不足等友好提示
- `Services/DatabaseService.cs`：`BusyTimeout`；打开新数据库失败时保留原连接；重新加载复用 `Open`
- `Services/DataQueryService.cs`：查询失败时释放临时 `DataTable`
- `Forms/MainForm.cs`：替换分页数据时释放旧 `DataTable`，关闭窗口时释放数据源
- `tests/MiniSQLite.Tests/DatabaseErrorHelperTests.cs`：异常映射测试
- `tests/MiniSQLite.Tests/StartupDiagnosticsTests.cs`：运行环境和 SQLite 原生依赖测试
- `tests/MiniSQLite.Tests/DatabaseServiceTests.cs`：连接字符串、失败打开保留旧连接、Dispose 测试
- `tests/MiniSQLite.Tests/DataQueryServiceTests.cs`：重复分页释放数据表、失败查询后连接可用测试
- `tests/MiniSQLite.Tests/ProjectSmokeTests.cs`：版本号 1.0.0 测试
- `.github/workflows/build_windows_x64_zip.yml`：发布包文件、x64 PE 架构、.NET Framework 4.8、绝对路径和自检校验；`v*` 标签自动创建 GitHub Release
- `RELEASE_NOTES.md`：v1.0.0 发布说明

Phase 6 的搜索、Phase 5 的结构浏览、Phase 4 的分页数据浏览和 Phase 2 的只读连接继续保留。

## 只读设计

`DatabaseService.Open` 使用：

- `ReadOnly=True`
- `FailIfMissing=True`
- `Pooling=False`
- `DefaultTimeout=10`
- `BusyTimeout=3000`

打开后执行 `PRAGMA query_only = ON`，并查询 `sqlite_master` 验证数据库可读。连接级只读和 `PRAGMA query_only` 双重保证写入被拒绝。

## 发布包

发布包文件名为 `MiniSQLite-v1.0.0-win-x64.zip`，只包含：

```text
MiniSQLite.exe
MiniSQLite.exe.config
System.Data.SQLite.dll
x64\SQLite.Interop.dll
```

CI 在打包后执行：

1. 检查必要文件是否齐全
2. 检查是否有多余文件
3. 检查 `MiniSQLite.exe` 和 `x64\SQLite.Interop.dll` 的 PE machine 是否为 `0x8664`
4. 检查 `MiniSQLite.exe.config` 是否声明 .NET Framework 4.8
5. 检查配置中是否包含构建机器绝对路径
6. 运行 `MiniSQLite.exe --self-test`
7. 计算并输出 ZIP 的 SHA-256

## 构建与测试

```powershell
msbuild MiniSQLite.sln -t:Restore -p:Configuration=Release -p:Platform=x64
msbuild MiniSQLite.sln -t:Build -p:Configuration=Release -p:Platform=x64
dotnet test tests\MiniSQLite.Tests\MiniSQLite.Tests.csproj -c Release -p:Platform=x64
```

## 发布流程

1. 更新 `MiniSQLite.csproj` 的 `Version`、`FileVersion`、`AssemblyVersion`
2. 更新 workflow 中的 `APP_VERSION`
3. 更新 `RELEASE_NOTES.md`
4. Push 到 `main`，等待 CI 编译、测试、打包和自检通过
5. 创建并推送 `v1.0.0` 标签
6. 等待标签流水线自动创建 GitHub Release 并上传 ZIP

## 测试覆盖

测试覆盖只读连接、文件不存在、非 SQLite 文件、连接生命周期、分页、搜索、结构读取、特殊标识符、BLOB、异常映射、启动诊断、数据表释放和版本号。所有测试在 GitHub Actions 的 Windows x64 环境运行。
