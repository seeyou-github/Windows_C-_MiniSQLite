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

Phase 6 已实现：

- `Models/SearchCriteria.cs`：搜索列和关键字模型，忽略关键字开头的 UTF-8 BOM
- `Services/DataQueryService.cs`：新增带搜索条件的分页查询，使用参数化 `LIKE`，转义 `%`、`_`、`\`，BLOB 值不参与文本匹配，返回过滤后的总数
- `Forms/MainForm.cs`：搜索框、列选择、Search / Clear、Enter 搜索、过滤后的分页和记录数显示
- `tests/MiniSQLite.Tests/DataQueryServiceTests.cs`：全列 / 指定列、大小写、通配符、特殊字符、视图、WITHOUT ROWID、BLOB、分页、BOM 和错误列名测试
- `tests/MiniSQLite.Tests/SearchCriteriaTests.cs`：搜索条件模型和 BOM 处理测试

Phase 5 的结构浏览、`Services/SchemaService.cs` 和 Phase 4 的分页数据浏览继续保留。

Phase 7 将继续完善异常处理、测试覆盖和发布检查。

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
