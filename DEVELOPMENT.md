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

Phase 5 已实现：

- `Models/ColumnInfo.cs`：字段名称、数据类型、NULL 属性、默认值和主键顺序模型
- `Services/SchemaService.cs`：新增 `GetColumns`，使用 `PRAGMA table_info` 读取表或视图结构
- `Forms/MainForm.cs`：Structure 标签页展示字段名称、类型、NULL、默认值和主键
- 普通表显示完整约束信息；视图显示列名和可取得的类型，约束字段标记为 `N/A`
- 无法取得结构时显示明确提示，不伪造字段信息
- `tests/MiniSQLite.Tests/SchemaServiceTests.cs`：普通表、复合主键、WITHOUT ROWID、视图、空表、特殊字符名称和错误参数测试

Phase 4 的分页数据浏览、`Services/DataQueryService.cs`、NULL / BLOB 处理和复制功能继续保留。

搜索属于 Phase 6。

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
