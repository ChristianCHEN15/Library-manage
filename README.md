# 图书管理系统 (Library-manage)

基于 **WPF (.NET 9)** 的图书管理系统，采用 **手写 MVVM** 架构，数据访问层使用 **Dapper + Microsoft.Data.Sqlite**，数据库为本地 SQLite 文件，零外部服务依赖，开箱即用。

项目作为课程设计/工程实践，配套 **16 个单元测试 + 9 个 FlaUI UI 测试**，全部通过。

---

## ✨ 功能特性

- **角色权限**：区分「学生端」与「管理员端」，按角色控制菜单与操作可见性
- **图书管理**：增、删、改、查，按书名 / ISBN 检索
- **借阅流转**：借书、还书、续借，自动维护库存与借阅额度
- **业务规则校验**：借阅超额度、存在逾期记录、库存不足等均抛出业务异常并提示
- **用户管理**：管理员可增删改用户、设置借阅额度与天数；用户可修改自身密码/联系方式
- **仪表盘**：学生看个人统计（当前借阅数、逾期提醒），管理员看全局

### 角色权限矩阵

| 功能模块 | 学生端 | 管理员端 |
| --- | --- | --- |
| 仪表盘 | 只看自己统计 | 全局提醒 |
| 图书浏览/搜索 | 只读 | 只读 |
| 新增/编辑/删除图书 | 无 | 有 |
| 借阅记录：查看 | 仅自己 | 所有人 |
| 借阅记录：新建借阅 | 自己 | 任意用户 |
| 归还、续借 | 仅自己记录 | 任意记录 |
| 删除借阅记录 | 无 | 有 |
| 用户/读者管理 | 无 | 增删改、设置额度 |
| 修改自身密码/联系方式 | 有 | 有 |

---

## 🛠 技术栈

| 层 | 技术选型 |
| --- | --- |
| UI 框架 | WPF (.NET 9, `net9.0-windows`, `UseWPF`) |
| 架构模式 | 手写 MVVM（`ViewModelBase` + `RelayCommand`，无第三方 MVVM 库） |
| 数据访问 | Dapper (2.1.35) 微 ORM + 手写 DAO |
| 数据库 | SQLite，`Microsoft.Data.Sqlite` (9.0.0) 本地文件 |
| 单元测试 | xUnit |
| UI 测试 | FlaUI |

---

## 📂 项目结构

```
Library-manage/
├── Library-manage.sln
└── Library_manage/                     # 主程序
    ├── App.xaml / App.xaml.cs          # 启动与数据库初始化
    ├── Models/                         # Book / User / BorrowingRecord
    ├── Data/                           # DAO 层 (Dapper)
    │   ├── DatabaseHelper.cs           # 建表 / 种子数据 / 连接管理
    │   ├── BookDao.cs
    │   ├── UserDao.cs
    │   └── BorrowingDao.cs
    ├── Services/                       # 业务服务层
    │   ├── AuthService.cs               # 登录 / 会话
    │   └── BookService.cs
    ├── ViewModels/                     # 手写 MVVM ViewModel
    │   ├── ViewModelBase.cs (Mvvm/)
    │   ├── RelayCommand.cs   (Mvvm/)
    │   ├── LoginViewModel / MainViewModel / ...
    ├── Views/                          # XAML 界面
    │   ├── LoginWindow.xaml
    │   ├── MainWindow.xaml
    │   └── Pages/  (Dashboard / Book / Borrowing / User)
    └── Exceptions/                     # BusinessRuleException / ServiceException
```

测试项目：
- `Library_manage.Tests/` — 16 个单元测试，覆盖登录、借阅/归还/续借规则、软删除、权限边界
- `Library_manage.UITests/` — 9 个 FlaUI UI 自动化测试

---

## 🚀 快速开始

### 环境要求

- **.NET 9 SDK**（`net9.0-windows`，Windows）
- Visual Studio 2022 17.x 或 `dotnet` CLI

### 构建与运行

```bash
# 还原依赖
dotnet restore Library-manage/Library-manage.sln

# 运行主程序
dotnet run --project Library-manage/Library_manage/Library_manage.csproj
```

首次运行时，程序会在输出目录自动创建 `library.db`，并写入建表 SQL 与种子数据（仅在 Users 表为空时插入，重复执行不会重复写）。

### 默认账号（种子数据）

| 角色 | 用户名 | 密码 |
| --- | --- | --- |
| 管理员 | `admin` | `admin123` |
| 学生 | `student01` | `123456` |

> ⚠️ 种子数据密码以明文存储，仅用于演示。生产环境请替换为安全的哈希方案。

种子数据还包含 2 本示例图书（《C# 高级编程》《算法导论》）。

### 运行测试

```bash
# 单元测试
dotnet test Library-manage/Library_manage.Tests/Library_manage.Tests.csproj

# UI 测试（需 Windows 桌面环境）
dotnet test Library-manage/Library_manage.UITests/Library_manage.UITests.csproj
```

---

## 🗄 数据库

- **存储**：SQLite 单文件 `library.db`，位于程序运行目录
- **建表**：`DatabaseHelper.InitializeDatabase()` 使用 `CREATE TABLE IF NOT EXISTS`，幂等
- **连接**：默认开启外键约束 (`PRAGMA foreign_keys = ON`) 与忙等待超时 (`busy_timeout = 5000`)，避免并发写入时 `database is locked`

### 主要表

- **Users** — 用户，含角色 (Role)、状态 (Status)、学号、借阅额度 (MaxBorrowCount)、借阅天数 (MaxBorrowDays)
- **Books** — 图书，含 ISBN、库存总数 / 可借数 (TotalCount / AvailableCount)、状态
- **BorrowingRecords** — 借阅记录，含借阅日、应还日、归还日、续借次数、状态

枚举状态以字符串形式存入 SQLite（如 `'Active'`、`'Borrowed'`）。

---

## 📐 架构说明

采用分层 + 手写 MVVM，避免引入 CommunityToolkit.Mvvm 等库以保持学习目的的透明度：

- **Models**：纯数据实体
- **Data (DAO)**：基于 Dapper 的数据访问，一个表一个 DAO
- **Services**：业务逻辑与规则校验，向上抛出 `BusinessRuleException`
- **ViewModels**：继承 `ViewModelBase`，命令通过 `RelayCommand` 绑定；后台异步任务使用 Dispatcher 回到 UI 线程
- **Views**：纯 XAML + code-behind，通过 `DataContext` 绑定 ViewModel

> 完整设计说明见仓库根目录的 `图书管理系统-类设计开发说明.md`、`复刻图书管理系统-开发文档-完整版.md`、`ARCHITECTURE-v2-simplified.md`。

---

## 📜 License

本项目用于课程设计与学习用途。
