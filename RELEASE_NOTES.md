# MiniSQLite v1.0.0

MiniSQLite 是一个轻量级、绿色免安装的 Windows SQLite 数据库只读浏览工具。

## 发布内容

- `MiniSQLite.exe`
- `MiniSQLite.exe.config`
- `System.Data.SQLite.dll`
- `x64\SQLite.Interop.dll`

解压 `MiniSQLite-v1.0.0-win-x64.zip` 后直接运行 `MiniSQLite.exe`，无需安装。

## 功能

- 只读打开、关闭和重新加载 SQLite 数据库
- 浏览 Tables / Views 对象树
- 分页浏览表或视图数据
- 查看字段名称、类型、NULL、默认值和主键结构
- 按全部列或指定列搜索，支持中文和特殊字符
- 复制单元格或整行
- 友好的错误提示和 SQLite 原生依赖检查
- 启动自检：`MiniSQLite.exe --self-test`

## 运行要求

- Windows 10 / Windows 11 x64
- .NET Framework 4.8（Windows 10 1903 及更高版本和 Windows 11 已内置）

## 只读保证

- 数据库连接使用只读模式
- 执行 `PRAGMA query_only = ON`
- 不提供 SQL 编辑器
- 不执行写入、修改结构、VACUUM 或数据库修复操作
- 不修改数据库文件

## 已知限制

- 加密或需要密码的数据库不支持
- 超大表的首次搜索可能较慢
- 不提供 BLOB 图片预览和导出
