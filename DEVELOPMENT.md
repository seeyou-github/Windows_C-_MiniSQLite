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
- `Models`：数据模型（后续阶段）
- `Services`：数据库连接、结构读取、数据查询（后续阶段）
- `Helpers`：通用辅助功能
- `Tests`：MSTest 自动化测试

数据库访问逻辑不得直接写入 Form。

## 当前实现

Phase 2 已实现：

- `Services/DatabaseService.cs`：只读连接、`PRAGMA query_only`、数据库验证、关闭和重新加载
- `Helpers/FileHelper.cs`：数据库文件过滤器与路径规范化
- `Helpers/DatabaseErrorHelper.cs`：将底层异常转换为用户可理解的错误信息
- `Forms/MainForm.cs`：Open/Refresh/Close、后台打开、当前数据库路径显示
- `tests/MiniSQLite.Tests/DatabaseServiceTests.cs`：连接、关闭、重新加载、缺失文件、非 SQLite 文件和只读写入拦截测试

Phase 1 的 `Program.cs`、主窗口布局、`AboutForm` 和工具栏图标继续保留。

对象浏览属于 Phase 3，数据浏览属于 Phase 4。

## 构建与测试

```powershell
msbuild MiniSQLite.sln -t:Restore -p:Configuration=Release -p:Platform=x64
msbuild MiniSQLite.sln -t:Build -p:Configuration=Release -p:Platform=x64
dotnet test tests\MiniSQLite.Tests\MiniSQLite.Tests.csproj -c Release -p:Platform=x64
```

GitHub Actions 使用 `windows-latest`、MSBuild Release x64 和 MSTest。任何编译或测试失败都会使 workflow 失败，且不会上传成功构建产物。

## 编码规范

- 保持 .NET Framework 4.8 兼容，当前语言版本为 C# 7.3
- 保持代码简洁，避免不必要的设计模式
- 不添加 SQL 编辑器或数据库写入功能
- 动态表名、列名必须经过验证和 SQLite 标识符转义
- 搜索必须使用参数化查询
- 不在代码中写死开发机器绝对路径
- 新增业务逻辑必须补充测试
- 不得为了通过 CI 删除失败测试
- 未实际运行的测试不能声称已经通过

## 阶段规划

1. Phase 1：项目基础
2. Phase 2：数据库打开
3. Phase 3：对象浏览
4. Phase 4：数据浏览
5. Phase 5：结构浏览
6. Phase 6：搜索
7. Phase 7：稳定性和发布
