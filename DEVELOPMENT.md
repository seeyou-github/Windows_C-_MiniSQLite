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
- `Models`：数据模型，如 `DatabaseObject`
- `Services`：数据库连接、结构读取、数据查询
- `Helpers`：通用辅助功能
- `Tests`：MSTest 自动化测试

数据库访问逻辑不得直接写入 Form。

## 当前实现

Phase 4 已实现：

- `Models/PageResult.cs`：分页查询结果模型
- `Services/DataQueryService.cs`：分页查询、总数统计、rowid / 主键稳定排序、NULL 与 BLOB 格式化
- `Helpers/IdentifierHelper.cs`：SQLite 标识符验证与双引号转义
- `Forms/MainForm.cs`：DataGridView 数据绑定、分页按钮、每页记录数、行号、复制和加载状态
- `tests/MiniSQLite.Tests/DataQueryServiceTests.cs`：分页、NULL、BLOB、空表、无主键表、WITHOUT ROWID、视图、特殊名称和大表测试
- `tests/MiniSQLite.Tests/IdentifierHelperTests.cs`：标识符引用与特殊字符测试

Phase 3 的对象树、`Services/SchemaService.cs` 和只读安全设计继续保留。

结构浏览属于 Phase 5，搜索属于 Phase 6。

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
