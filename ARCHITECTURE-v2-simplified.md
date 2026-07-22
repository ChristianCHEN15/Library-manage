# 图书管理系统 - 项目架构设计文档（精简版 v2）

> **项目名称**: LibraryManagementSystem  
> **技术栈**: C# / WPF / MVVM / Entity Framework Core / SQLite  
> **设计日期**: 2026-07-07  
> **版本**: v2.0（精简版，⭐⭐⭐ 难度）  
> **设计原则**: 最小可用架构 → 保留接口后期扩展

---

## 目录

1. [v1 → v2 变更说明](#1-v1--v2-变更说明)
2. [系统概述](#2-系统概述)
3. [技术选型（精简后）](#3-技术选型精简后)
4. [项目目录结构](#4-项目目录结构)
5. [MVVM 架构分层](#5-mvvm-架构分层)
6. [数据库设计](#6-数据库设计)
7. [核心接口设计](#7-核心接口设计)
8. [功能模块设计](#8-功能模块设计)
9. [页面与视图设计](#9-页面与视图设计)
10. [业务流程](#10-业务流程)
11. [依赖注入配置](#11-依赖注入配置)
12. [编码规范](#12-编码规范)
13. [迭代开发计划](#13-迭代开发计划)
14. [扩展预留清单](#14-扩展预留清单)

---

## 1. v1 → v2 变更说明

### 1.1 难度对比

| 维度 | v1（原版） | v2（精简版） |
|------|:---------:|:----------:|
| 综合难度 | ⭐⭐⭐⭐ | ⭐⭐⭐ |
| 文件数量 | ~50+ 文件 | ~30 文件 |
| 概念数量 | DI/Repository/DTO/Navigation/Validation... | DI/Service/简单导航 |
| 预估工期（小白） | 35~50 天 | **20~30 天** |

### 1.2 删减清单

| 删减项 | 原版做法 | 精简版做法 | 理由 |
|--------|---------|----------|------|
| **Repository 模式** | IRepository<T> + 每个实体单独 Repository | Service 直接注入 DbContext | 减少一层抽象，小白少学一个概念 |
| **FluentValidation** | 独立校验库 | ViewModel 里用 `if` 校验 | 校验逻辑简单，不值得引入新库 |
| **Serilog 日志** | 结构化日志 | `Debug.WriteLine()` | 开发阶段够用 |
| **双主题（亮/暗）** | LightTheme + DarkTheme | 只做亮色 | 省时间，后期可加 |
| **卡片/列表双视图** | BookCardControl + ListView | 只做 DataGrid 列表 | 减少自定义控件 |
| **自定义分页控件** | PaginationControl.xaml | 按钮 + 文字显示页码 | 功能一样，代码更少 |
| **批量盘点** | BatchInventoryCheckAsync | 只做单本盘点 | 降低复杂度 |
| **预约排队通知** | 异步通知 + 过期释放队列 | 简化为"标记可借"，不做自动过期 | 定时器+队列对新手太难 |
| **罚款模块** | IFineService + 缴纳/免除 | 只记录罚款金额，不做缴纳流程 | 罚款是附属功能，简化处理 |
| **IInitializable** | 独立接口 + NavigateTo 传参 | ViewModel 构造函数或公开方法 | 少一个抽象 |
| **BusinessException** | 自定义异常 + 错误码体系 | 直接抛 Exception + 中文消息 | 简单直接 |

### 1.3 保留清单（后期可扩展）

| 保留项 | 说明 |
|--------|------|
| **Service 接口** | 所有 Service 保留 `IXxxService` 接口，方便后期替换实现或加装饰器 |
| **DTO 分离** | 保留 DTO 不直接暴露 Entity 给 View，但减少 DTO 数量 |
| **枚举定义** | 所有 Status 枚举完整保留，后期加状态直接扩展 |
| **DI 配置** | 保留依赖注入架构，后期加 Service 只需注册一行 |
| **实体关系** | BookCategory 自引用保留，后期可加子分类 |
| **分页 PagedResult** | 保留通用分页类 |
| **异步规范** | 所有 I/O 操作 async/await |

---

## 2. 系统概述

### 2.1 系统定位

面向高校/中小型图书馆的 **WPF 桌面端**图书管理系统，支持**学生**和**管理员**两种角色。

### 2.2 角色与功能矩阵

| 功能模块 | 学生端 | 管理员端 | 优先级 |
|---------|:------:|:-------:|:-----:|
| 登录/登出 | ✅ | ✅ | P0 |
| 图书检索与查询 | ✅ | ✅ | P0 |
| 图书借阅 | ✅ | ✅ | P0 |
| 图书归还 | ✅ | ✅ | P0 |
| 图书续借 | ✅ | — | P0 |
| 图书预约 | ✅ | — | P1 |
| 个人中心 | ✅ | ✅ | P1 |
| 图书资源管理（编目/上架） | — | ✅ | P1 |
| 盘点库存 | — | ✅ | P2 |
| 读者信息管理 | — | ✅ | P1 |
| 数据统计与分析 | — | ✅ | P2 |

---

## 3. 技术选型（精简后）

| 层面 | 技术 | 说明 |
|------|------|------|
| UI 框架 | WPF (.NET 8) | 桌面端 |
| 架构模式 | MVVM | View / ViewModel / Service 三层 |
| MVVM 工具包 | **CommunityToolkit.Mvvm** | `[ObservableProperty]` + `[RelayCommand]` 源码生成器 |
| 数据库 | **SQLite** | 轻量级，无需服务器 |
| ORM | **Entity Framework Core 8** | Code-First |
| 依赖注入 | **Microsoft.Extensions.DependencyInjection** | 标准 DI |
| 图表 | **LiveCharts2** | 统计图表（P2 阶段引入） |
| 密码 | **BCrypt.Net-Next** | 密码哈希 |

### NuGet 包清单（仅 5 个，v1 有 9 个）

```xml
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.*" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="8.*" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="8.*" />
<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="8.*" />
<PackageReference Include="BCrypt.Net-Next" Version="4.*" />
<!-- P2 阶段再加 -->
<!-- <PackageReference Include="LiveChartsCore.SkiaSharpView.WPF" Version="2.*" /> -->
```

---

## 4. 项目目录结构

```
LibraryManagementSystem/
├── LibraryManagementSystem.sln
│
└── src/
    └── LibraryManagementSystem/
        ├── App.xaml / App.xaml.cs              # 入口 + DI 配置
        │
        ├── Models/                             # 实体模型（6 个文件）
        │   ├── User.cs                         #   含 UserRole/UserStatus 枚举
        │   ├── Book.cs                         #   含 BookStatus 枚举
        │   ├── BookCategory.cs
        │   ├── BorrowRecord.cs                 #   含 BorrowStatus 枚举
        │   ├── Reservation.cs                  #   含 ReservationStatus 枚举
        │   └── Fine.cs                         #   含 FineStatus 枚举
        │
        ├── Data/                               # 数据访问（2 个文件）
        │   ├── LibraryDbContext.cs              #   EF Core 上下文 + 关系配置
        │   └── DbInitializer.cs                #   建库 + 种子数据
        │
        ├── Services/                           # 业务服务层（接口+实现）
        │   ├── Interfaces/
        │   │   ├── IAuthService.cs
        │   │   ├── IBookService.cs
        │   │   ├── IBorrowService.cs
        │   │   ├── IReservationService.cs
        │   │   ├── IInventoryService.cs        #   后期扩展：批量盘点
        │   │   ├── IReaderService.cs
        │   │   ├── IStatsService.cs
        │   │   ├── INotificationService.cs     #   后期扩展：站内通知
        │   │   └── IFineService.cs             #   后期扩展：缴纳/免除
        │   ├── AuthService.cs
        │   ├── BookService.cs
        │   ├── BorrowService.cs
        │   ├── ReservationService.cs
        │   ├── InventoryService.cs
        │   ├── ReaderService.cs
        │   └── StatsService.cs
        │
        ├── ViewModels/                         # ViewModel 层
        │   ├── ViewModelBase.cs                #   基类
        │   ├── MainViewModel.cs                #   主窗口（导航容器）
        │   ├── LoginViewModel.cs
        │   │
        │   ├── Student/
        │   │   ├── BookSearchViewModel.cs      #   检索
        │   │   ├── BookDetailViewModel.cs      #   详情+借书+预约
        │   │   ├── MyBorrowsViewModel.cs       #   我的借阅+归还+续借
        │   │   ├── MyReservationsViewModel.cs  #   我的预约
        │   │   └── MyProfileViewModel.cs       #   个人中心
        │   │
        │   └── Admin/
        │       ├── BookManageViewModel.cs      #   图书管理（列表+增删改）
        │       ├── ReaderManageViewModel.cs    #   读者管理
        │       ├── BorrowManageViewModel.cs    #   借阅管理（全馆记录）
        │       ├── InventoryViewModel.cs       #   库存盘点
        │       ├── StatsViewModel.cs           #   数据统计
        │       └── AdminProfileViewModel.cs    #   个人中心
        │
        ├── Views/                              # XAML 视图
        │   ├── MainWindow.xaml                 #   主窗口
        │   ├── LoginView.xaml
        │   │
        │   ├── Student/
        │   │   ├── BookSearchView.xaml
        │   │   ├── BookDetailView.xaml
        │   │   ├── MyBorrowsView.xaml
        │   │   ├── MyReservationsView.xaml
        │   │   └── MyProfileView.xaml
        │   │
        │   └── Admin/
        │       ├── BookManageView.xaml
        │       ├── ReaderManageView.xaml
        │       ├── BorrowManageView.xaml
        │       ├── InventoryView.xaml
        │       ├── StatsView.xaml
        │       └── AdminProfileView.xaml
        │
        ├── Converters/                         # 值转换器（2 个）
        │   ├── BoolToVisibilityConverter.cs
        │   └── StatusToColorConverter.cs
        │
        └── Resources/
            └── Styles.xaml                     # 统一样式（单文件）
```

**文件统计**: ~40 个文件（v1 是 55+ 个）

---

## 5. MVVM 架构分层

### 5.1 三层架构（v1 是四层，去掉了 Repository 层）

```
┌─────────────────────────────────────────────┐
│  View（XAML）                                │
│  • 纯 UI，通过 Binding 绑定 ViewModel       │
│  • 通过 Command 绑定按钮点击                 │
├─────────────────────────────────────────────┤
│  ViewModel                                   │
│  • [ObservableProperty] 持有 UI 状态         │
│  • [RelayCommand] 定义操作命令               │
│  • 调用 Service，不直接操作数据库             │
├─────────────────────────────────────────────┤
│  Service（业务逻辑 + 数据访问合并）           │
│  • 业务规则校验                              │
│  • 直接操作 DbContext 增删改查               │
│  • 事务管理                                  │
├─────────────────────────────────────────────┤
│  Model（EF Core 实体 = 数据库表）            │
└─────────────────────────────────────────────┘
```

### 5.2 ViewModelBase

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

namespace LibraryManagementSystem.ViewModels;

/// <summary>
/// 所有 ViewModel 的基类，提供通用功能
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    /// <summary>是否正在加载（控制加载动画）</summary>
    [ObservableProperty]
    private bool _isBusy;

    /// <summary>页面标题</summary>
    [ObservableProperty]
    private string _title = string.Empty;

    /// <summary>错误提示消息</summary>
    [ObservableProperty]
    private string _errorMessage = string.Empty;

    /// <summary>成功提示消息</summary>
    [ObservableProperty]
    private string _successMessage = string.Empty;

    /// <summary>
    /// 包装异步操作：自动管理 IsBusy 和错误捕获
    /// 所有 ViewModel 中的异步操作都应使用此方法
    /// </summary>
    protected async Task ExecuteAsync(Func<Task> action)
    {
        if (IsBusy) return;  // 防止重复点击
        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
```

### 5.3 ViewModel 示例 — 图书搜索

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace LibraryManagementSystem.ViewModels.Student;

public partial class BookSearchViewModel : ViewModelBase
{
    private readonly IBookService _bookService;
    private readonly MainViewModel _main;   // 用于页面导航

    [ObservableProperty] private string _keyword = string.Empty;
    [ObservableProperty] private string _selectedCategory = "全部";
    [ObservableProperty] private List<string> _categories = new() { "全部" };
    [ObservableProperty] private ObservableCollection<BookDto> _books = new();
    [ObservableProperty] private BookDto? _selectedBook;
    [ObservableProperty] private int _currentPage = 1;
    [ObservableProperty] private int _totalPages = 1;

    public BookSearchViewModel(IBookService bookService, MainViewModel main)
    {
        _bookService = bookService;
        _main = main;
        Title = "图书检索";
    }

    /// <summary>页面初始化时加载分类列表</summary>
    public async Task InitAsync()
    {
        var cats = await _bookService.GetCategoriesAsync();
        Categories = new List<string> { "全部" };
        Categories.AddRange(cats);
        OnPropertyChanged(nameof(Categories));
        await SearchAsync();
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        await ExecuteAsync(async () =>
        {
            CurrentPage = 1;
            var result = await _bookService.SearchAsync(
                Keyword, SelectedCategory, CurrentPage, 20);
            Books = new ObservableCollection<BookDto>(result.Items);
            TotalPages = result.TotalPages;
        });
    }

    [RelayCommand]
    private void ViewDetail()
    {
        if (SelectedBook != null)
            _main.ShowBookDetail(SelectedBook.Id);
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (CurrentPage < TotalPages) { CurrentPage++; await SearchAsync(); }
    }

    [RelayCommand]
    private async Task PrevPageAsync()
    {
        if (CurrentPage > 1) { CurrentPage--; await SearchAsync(); }
    }
}
```

---

## 6. 数据库设计

### 6.1 ER 图（6 张表）

```
┌──────────────┐       ┌──────────────────┐       ┌──────────────┐
│    User       │       │   BorrowRecord    │       │    Book       │
├──────────────┤       ├──────────────────┤       ├──────────────┤
│ Id (PK)      │◄──────│ UserId (FK)       │       │ Id (PK)      │
│ Username     │       │ BookId (FK)       │──────►│ ISBN         │
│ PasswordHash │       │ BorrowDate        │       │ Title        │
│ RealName     │       │ DueDate           │       │ Author       │
│ Role         │       │ ReturnDate (null) │       │ Publisher    │
│ StudentId    │       │ RenewCount        │       │ CategoryId   │
│ Phone        │       │ Status            │       │ Location     │
│ Email        │       │                   │       │ TotalCount   │
│ MaxBorrowCnt │       └──────────────────┘       │ AvailableCnt │
│ MaxBorrowDay │                                   │ Status       │
│ Status       │       ┌──────────────────┐       │ CoverImage   │
└──────────────┘       │   Reservation     │       └──────────────┘
                       ├──────────────────┤
┌──────────────┐       │ Id (PK)          │
│ BookCategory  │       │ UserId (FK)     │──► User
├──────────────┤       │ BookId (FK)     │──► Book
│ Id (PK)      │       │ ReserveDate     │
│ Name         │       │ Status          │
│ Code         │       │ QueuePosition   │
│ ParentId(FK) │       └──────────────────┘
└──────────────┘
                       ┌──────────────────┐
                       │      Fine         │
                       ├──────────────────┤
                       │ Id (PK)          │
                       │ UserId (FK)     │──► User
                       │ BorrowId (FK)   │──► BorrowRecord
                       │ Amount          │
                       │ Reason          │
                       │ Status          │
                       │ CreatedAt       │
                       └──────────────────┘
```

### 6.2 实体定义（6 个文件）

```csharp
// ==================== Models/User.cs ====================
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string RealName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string? StudentId { get; set; }          // 学号（仅学生）
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public int MaxBorrowCount { get; set; } = 5;
    public int MaxBorrowDays { get; set; } = 30;
    public UserStatus Status { get; set; } = UserStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // 计算属性
    public bool IsActive => Status == UserStatus.Active;
    public bool IsStudent => Role == UserRole.Student;
    public bool IsAdmin => Role == UserRole.Admin;
}

public enum UserRole { Student, Admin }
public enum UserStatus { Active, Suspended }
// 精简说明：去掉了 Inactive，只有 Active 和 Suspended 两种状态

// ==================== Models/Book.cs ====================
public class Book
{
    public int Id { get; set; }
    public string ISBN { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
    public DateTime? PublishDate { get; set; }
    public int CategoryId { get; set; }
    public BookCategory? Category { get; set; }
    public string Location { get; set; } = string.Empty;
    public string? CoverImage { get; set; }
    public string? Description { get; set; }
    public int TotalCount { get; set; }
    public int AvailableCount { get; set; }
    public BookStatus Status { get; set; } = BookStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // 计算属性
    public bool CanBorrow => AvailableCount > 0 && Status == BookStatus.Active;
}

public enum BookStatus { Active, Removed }
// 精简说明：去掉了 Maintenance，后期需要时再加

// ==================== Models/BookCategory.cs ====================
public class BookCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;       // 中图分类号
    public int? ParentId { get; set; }                      // 保留自引用，后期扩展子分类
    public BookCategory? Parent { get; set; }
    public ICollection<BookCategory>? Children { get; set; }
    public ICollection<Book>? Books { get; set; }
}

// ==================== Models/BorrowRecord.cs ====================
public class BorrowRecord
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int BookId { get; set; }
    public Book? Book { get; set; }
    public DateTime BorrowDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public int RenewCount { get; set; }
    public BorrowStatus Status { get; set; } = BorrowStatus.Borrowed;

    // ===== 计算属性（不用存数据库，运行时判断）=====
    public bool IsOverdue => Status == BorrowStatus.Borrowed
                          && DateTime.Now > DueDate;
    public bool IsReturned => ReturnDate != null;
    public bool CanRenew => Status == BorrowStatus.Borrowed
                         && RenewCount < 2
                         && !IsOverdue;

    // 逾期天数（用于计算罚款）
    public int OverdueDays => IsOverdue
        ? (int)(DateTime.Now - DueDate).TotalDays
        : 0;
}

public enum BorrowStatus
{
    Borrowed,       // 借阅中（含续借）
    Returned,       // 已归还
    Lost            // 遗失（管理员标记）
}
// 精简说明：去掉了 Overdue/Renewed 状态
//   - 逾期 → 运行时通过 IsOverdue 计算，不需要单独状态
//   - 续借 → 只是 RenewCount+1，Status 仍然是 Borrowed

// ==================== Models/Reservation.cs ====================
public class Reservation
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int BookId { get; set; }
    public Book? Book { get; set; }
    public DateTime ReserveDate { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Waiting;
    public int QueuePosition { get; set; }   // 排队位置
}

public enum ReservationStatus
{
    Waiting,        // 等待中
    Available,      // 书已归还，可来取
    Fulfilled,      // 已取书完成
    Cancelled       // 已取消
}
// 精简说明：去掉了 Expired（自动过期），后期用定时器实现

// ==================== Models/Fine.cs ====================
public class Fine
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int BorrowRecordId { get; set; }
    public BorrowRecord? BorrowRecord { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public FineStatus Status { get; set; } = FineStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public enum FineStatus { Pending, Paid, Waived }
// 精简说明：v2 只做记录，不做缴纳/免除流程，后期通过 IFineService 扩展
```

### 6.3 DbContext

```csharp
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Data;

public class LibraryDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookCategory> Categories => Set<BookCategory>();
    public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Fine> Fines => Set<Fine>();

    public LibraryDbContext(DbContextOptions<LibraryDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // ===== User =====
        mb.Entity<User>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
            e.Property(u => u.Username).HasMaxLength(50).IsRequired();
            e.Property(u => u.RealName).HasMaxLength(50).IsRequired();
        });

        // ===== Book =====
        mb.Entity<Book>(e =>
        {
            e.HasIndex(b => b.ISBN);
            e.Property(b => b.Title).HasMaxLength(200).IsRequired();
            e.Property(b => b.Author).HasMaxLength(100);
            e.HasOne(b => b.Category)
             .WithMany(c => c.Books)
             .HasForeignKey(b => b.CategoryId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ===== BorrowRecord =====
        mb.Entity<BorrowRecord>(e =>
        {
            e.HasOne(r => r.User).WithMany()
             .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Book).WithMany()
             .HasForeignKey(r => r.BookId).OnDelete(DeleteBehavior.Restrict);
            // 忽略计算属性，不映射到数据库
            e.Ignore(r => r.IsOverdue);
            e.Ignore(r => r.IsReturned);
            e.Ignore(r => r.CanRenew);
            e.Ignore(r => r.OverdueDays);
        });

        // ===== Reservation =====
        mb.Entity<Reservation>(e =>
        {
            e.HasOne(r => r.User).WithMany()
             .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Book).WithMany()
             .HasForeignKey(r => r.BookId).OnDelete(DeleteBehavior.Restrict);
        });

        // ===== Fine =====
        mb.Entity<Fine>(e =>
        {
            e.HasOne(f => f.User).WithMany()
             .HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(f => f.BorrowRecord).WithMany()
             .HasForeignKey(f => f.BorrowRecordId).OnDelete(DeleteBehavior.Restrict);
        });

        // ===== BookCategory 自引用 =====
        mb.Entity<BookCategory>(e =>
        {
            e.HasOne(c => c.Parent).WithMany(c => c.Children)
             .HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
```

### 6.4 数据库初始化（种子数据）

```csharp
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Data;

/// <summary>
/// 数据库初始化：确保数据库已创建 + 种子数据
/// 注意：种子数据在运行时插入，不用 EF Core HasData()
/// （HasData 中 BCrypt 哈希每次不同，会导致 Migration 冲突）
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(LibraryDbContext db)
    {
        await db.Database.MigrateAsync();

        // 种子数据：只在数据库为空时插入
        if (!await db.Users.AnyAsync())
        {
            // 默认管理员
            db.Users.Add(new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                RealName = "系统管理员",
                Role = UserRole.Admin,
                MaxBorrowCount = 20,
                MaxBorrowDays = 60
            });

            // 默认图书分类
            db.Categories.AddRange(
                new BookCategory { Name = "计算机科学", Code = "TP" },
                new BookCategory { Name = "文学", Code = "I" },
                new BookCategory { Name = "理学", Code = "O" },
                new BookCategory { Name = "工学", Code = "T" },
                new BookCategory { Name = "经济学", Code = "F" }
            );

            // 测试学生
            db.Users.Add(new User
            {
                Username = "student01",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                RealName = "张三",
                Role = UserRole.Student,
                StudentId = "2024001",
                Phone = "13800000001"
            });

            // 测试图书
            var csCategory = await db.Categories.FirstAsync(c => c.Code == "TP");
            db.Books.AddRange(
                new Book
                {
                    ISBN = "978-7-111-69782-3",
                    Title = "C# 高级编程",
                    Author = "Christian Nagel",
                    Publisher = "清华大学出版社",
                    CategoryId = csCategory.Id,
                    Location = "A-03-01",
                    TotalCount = 5,
                    AvailableCount = 5
                },
                new Book
                {
                    ISBN = "978-7-115-54608-9",
                    Title = "算法导论",
                    Author = "Thomas H. Cormen",
                    Publisher = "机械工业出版社",
                    CategoryId = csCategory.Id,
                    Location = "A-03-02",
                    TotalCount = 3,
                    AvailableCount = 3
                }
            );

            await db.SaveChangesAsync();
        }
    }
}
```

---

## 7. 核心接口设计

### 7.1 DTO 定义（精简为 6 个）

```csharp
namespace LibraryManagementSystem.Services;

// ===== 通用分页 =====
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0
        ? (int)Math.Ceiling((double)TotalCount / PageSize)
        : 0;
}

// ===== 图书 DTO =====
public class BookDto
{
    public int Id { get; set; }
    public string ISBN { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string Location { get; set; } = "";
    public int AvailableCount { get; set; }
    public int TotalCount { get; set; }
    public bool CanBorrow { get; set; }
    public bool CanReserve { get; set; }    // 可借为0时可预约
}

// ===== 借阅记录 DTO =====
public class BorrowDto
{
    public int Id { get; set; }
    public string BookTitle { get; set; } = "";
    public string BookAuthor { get; set; } = "";
    public string ReaderName { get; set; } = "";
    public DateTime BorrowDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public int RenewCount { get; set; }
    public string Status { get; set; } = "";
    public bool IsOverdue { get; set; }
    public bool CanRenew { get; set; }
    public int OverdueDays { get; set; }
    public decimal FineAmount { get; set; }
}

// ===== 预约记录 DTO =====
public class ReservationDto
{
    public int Id { get; set; }
    public string BookTitle { get; set; } = "";
    public string BookAuthor { get; set; } = "";
    public string ReaderName { get; set; } = "";
    public DateTime ReserveDate { get; set; }
    public int QueuePosition { get; set; }
    public string Status { get; set; } = "";
}

// ===== 读者 DTO =====
public class ReaderDto
{
    public int Id { get; set; }
    public string StudentId { get; set; } = "";
    public string RealName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Status { get; set; } = "";
    public int CurrentBorrowCount { get; set; }
    public int MaxBorrowCount { get; set; }
}

// ===== 仪表盘 DTO =====
public class DashboardDto
{
    public int TotalBooks { get; set; }
    public int TotalReaders { get; set; }
    public int CurrentBorrows { get; set; }
    public int OverdueCount { get; set; }
    public int TodayBorrows { get; set; }
    public int TodayReturns { get; set; }
}
```

### 7.2 认证服务

```csharp
public interface IAuthService
{
    /// <summary>登录，成功返回 User，失败返回 null</summary>
    Task<User?> LoginAsync(string username, string password);

    /// <summary>修改密码</summary>
    Task<bool> ChangePasswordAsync(int userId, string oldPwd, string newPwd);

    /// <summary>更新个人信息</summary>
    Task UpdateProfileAsync(int userId, string realName, string? phone, string? email);

    /// <summary>当前登录用户</summary>
    User? CurrentUser { get; }

    /// <summary>登出</summary>
    void Logout();
}
```

**实现要点**：
```csharp
public class AuthService : IAuthService
{
    private readonly LibraryDbContext _db;
    public User? CurrentUser { get; private set; }

    public AuthService(LibraryDbContext db) => _db = db;

    public async Task<User?> LoginAsync(string username, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return null;
        if (!user.IsActive)
            throw new Exception("账户已被停用，请联系管理员");
        CurrentUser = user;
        return user;
    }

    public void Logout() => CurrentUser = null;
    // ...其他方法略
}
```

### 7.3 图书服务

```csharp
public interface IBookService
{
    // ===== 通用（学生+管理员）=====
    Task<PagedResult<BookDto>> SearchAsync(string keyword, string category, int page, int pageSize);
    Task<BookDto?> GetByIdAsync(int bookId);
    Task<List<string>> GetCategoriesAsync();

    // ===== 管理员 =====
    Task<int> AddAsync(Book book);
    Task UpdateAsync(Book book);
    Task RemoveAsync(int bookId);
    Task<PagedResult<BookDto>> GetAllAsync(int page, int pageSize);
}
```

### 7.4 借阅服务

```csharp
public interface IBorrowService
{
    // ===== 借书 =====
    Task<string> BorrowAsync(int userId, int bookId);

    // ===== 还书 =====
    Task ReturnAsync(int borrowId);

    // ===== 续借 =====
    Task<string> RenewAsync(int borrowId);

    // ===== 查询 =====
    Task<PagedResult<BorrowDto>> GetMyBorrowsAsync(int userId, string? statusFilter, int page, int pageSize);
    Task<PagedResult<BorrowDto>> GetAllBorrowsAsync(string? statusFilter, int page, int pageSize);
}
```

**实现要点 — 借书逻辑**：
```csharp
public async Task<string> BorrowAsync(int userId, int bookId)
{
    var user = await _db.Users.FindAsync(userId)
        ?? throw new Exception("用户不存在");
    var book = await _db.Books.FindAsync(bookId)
        ?? throw new Exception("图书不存在");

    // ① 用户状态检查
    if (!user.IsActive)
        throw new Exception("账户已停用，无法借书");

    // ② 借阅上限检查
    int currentBorrowCount = await _db.BorrowRecords
        .CountAsync(r => r.UserId == userId && r.Status == BorrowStatus.Borrowed);
    if (currentBorrowCount >= user.MaxBorrowCount)
        throw new Exception($"已达借阅上限（{user.MaxBorrowCount}本）");

    // ③ 库存检查
    if (book.AvailableCount <= 0)
        throw new Exception("该图书无可借副本，请预约");

    // ④ 逾期未还检查
    bool hasOverdue = await _db.BorrowRecords.AnyAsync(r =>
        r.UserId == userId && r.Status == BorrowStatus.Borrowed && r.DueDate < DateTime.Now);
    if (hasOverdue)
        throw new Exception("有逾期未还图书，请先归还");

    // ⑤ 创建借阅记录
    var record = new BorrowRecord
    {
        UserId = userId,
        BookId = bookId,
        BorrowDate = DateTime.Now,
        DueDate = DateTime.Now.AddDays(user.MaxBorrowDays),
        Status = BorrowStatus.Borrowed
    };
    _db.BorrowRecords.Add(record);

    // ⑥ 扣减库存
    book.AvailableCount--;

    await _db.SaveChangesAsync();
    return $"借阅成功！请于 {record.DueDate:yyyy-MM-dd} 前归还";
}
```

### 7.5 预约服务

```csharp
public interface IReservationService
{
    Task<string> ReserveAsync(int userId, int bookId);
    Task CancelAsync(int reservationId);
    Task<PagedResult<ReservationDto>> GetMyReservationsAsync(int userId, int page, int pageSize);

    // 还书时调用：检查是否有排队预约
    Task ProcessQueueAsync(int bookId);
}
```

### 7.6 盘点服务

```csharp
public interface IInventoryService
{
    /// <summary>单本盘点：输入实际数量，记录差异</summary>
    Task<string> CheckOneAsync(int bookId, int actualCount, int operatorId, string? notes);

    /// <summary>盘点历史</summary>
    Task<List<InventoryRecord>> GetHistoryAsync(int page, int pageSize);

    /// <summary>库存概览</summary>
    Task<DashboardDto> GetSummaryAsync();
}

// 盘点记录（不需要单独文件，放在 Models/Fine.cs 后面或新建一个）
public class InventoryRecord
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public Book? Book { get; set; }
    public DateTime CheckDate { get; set; }
    public int SystemCount { get; set; }
    public int ActualCount { get; set; }
    public int Difference => ActualCount - SystemCount;
    public int OperatorId { get; set; }
    public string? Notes { get; set; }
}
```

### 7.7 读者管理服务

```csharp
public interface IReaderService
{
    Task<PagedResult<ReaderDto>> GetAllAsync(string? keyword, int page, int pageSize);
    Task<User?> GetByIdAsync(int userId);
    Task<int> AddAsync(string username, string password, string realName,
                       string? studentId, string? phone);
    Task UpdateAsync(int userId, string realName, string? phone, string? email,
                     int maxBorrowCount, int maxBorrowDays);
    Task SuspendAsync(int userId);
    Task ActivateAsync(int userId);
    Task ResetPasswordAsync(int userId);
}
```

### 7.8 统计服务

```csharp
public interface IStatsService
{
    Task<DashboardDto> GetDashboardAsync();
    Task<List<BorrowTrendDto>> GetBorrowTrendAsync(int days);
    Task<List<CategoryStatDto>> GetCategoryStatsAsync();
    Task<List<TopBookDto>> GetTopBooksAsync(int topN = 10);
}

public class BorrowTrendDto
{
    public string Date { get; set; } = "";
    public int BorrowCount { get; set; }
    public int ReturnCount { get; set; }
}

public class CategoryStatDto
{
    public string CategoryName { get; set; } = "";
    public int BookCount { get; set; }
    public double Percentage { get; set; }
}

public class TopBookDto
{
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public int BorrowCount { get; set; }
}
```

### 7.9 预留接口（v2 不实现，后期扩展）

```csharp
// ===== 通知服务（后期扩展）=====
public interface INotificationService
{
    Task SendAsync(int userId, string title, string content);
    Task<List<NotificationDto>> GetUnreadAsync(int userId);
    Task MarkAsReadAsync(int notificationId);
    Task<int> GetUnreadCountAsync(int userId);
}

public class NotificationDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ===== 罚款服务（后期扩展）=====
public interface IFineService
{
    Task<List<FineDto>> GetMyFinesAsync(int userId);
    Task PayAsync(int fineId);
    Task WaiveAsync(int fineId, string reason);      // 管理员免除
    Task<decimal> GetUnpaidTotalAsync(int userId);
    Task<bool> HasUnpaidAsync(int userId);
}

public class FineDto
{
    public int Id { get; set; }
    public string BookTitle { get; set; } = "";
    public string Reason { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
```

---

## 8. 功能模块设计

### 8.1 登录模块

| 项目 | 说明 |
|------|------|
| **ViewModel** | LoginViewModel |
| **输入** | 用户名 + 密码 |
| **逻辑** | 调用 `IAuthService.LoginAsync()` → 判断 Role → 切换主界面 |
| **安全** | BCrypt 验证，账户停用检查 |

### 8.2 图书检索与查询

| 项目 | 说明 |
|------|------|
| **ViewModel** | BookSearchViewModel |
| **搜索** | 关键词（匹配书名/作者/ISBN） + 分类下拉筛选 |
| **展示** | DataGrid 列表 + 分页按钮 |
| **操作** | 点击行 → 跳转图书详情 |

### 8.3 借阅模块（核心）

| 操作 | 触发方 | 业务规则 |
|------|--------|---------|
| **借书** | 学生详情页 / 管理员录入 | ① 账户正常 ② 未超上限 ③ 有库存 ④ 无逾期未还 |
| **还书** | 学生我的借阅 / 管理员 | ① 自动算逾期天数 ② 生成罚款记录 ③ 库存+1 ④ 检查预约队列 |
| **续借** | 学生我的借阅 | ① 续借次数<2 ② 未逾期 ③ DueDate += MaxBorrowDays |

**续借实现**：
```csharp
public async Task<string> RenewAsync(int borrowId)
{
    var record = await _db.BorrowRecords
        .Include(r => r.Book)
        .FirstOrDefaultAsync(r => r.Id == borrowId)
        ?? throw new Exception("借阅记录不存在");

    if (record.Status != BorrowStatus.Borrowed)
        throw new Exception("该记录已归还");

    if (record.IsOverdue)
        throw new Exception("已逾期，请先归还并缴纳罚款");

    if (record.RenewCount >= 2)
        throw new Exception("已达最大续借次数（2次）");

    // 检查是否有人预约
    bool hasWaiting = await _db.Reservations.AnyAsync(r =>
        r.BookId == record.BookId && r.Status == ReservationStatus.Waiting);
    if (hasWaiting)
        throw new Exception("该书有其他读者预约，无法续借");

    var user = await _db.Users.FindAsync(record.UserId);
    record.DueDate = record.DueDate.AddDays(user!.MaxBorrowDays);
    record.RenewCount++;
    await _db.SaveChangesAsync();

    return $"续借成功！新的归还日期：{record.DueDate:yyyy-MM-dd}";
}
```

### 8.4 预约模块（简化版）

| 项目 | 说明 |
|------|------|
| **触发条件** | 图书可借数量 = 0 |
| **排队** | 按预约时间排序，记录 QueuePosition |
| **还书触发** | 还书时调用 `ProcessQueueAsync()` → 首位标记 Available |
| **限制** | 每人最多预约 3 本 |
| **简化点** | 不做自动过期释放，管理员手动处理 |

### 8.5 个人中心

| 角色 | 功能 |
|------|------|
| **学生** | 查看/修改个人信息、修改密码 |
| **管理员** | 查看/修改个人信息、修改密码 |

### 8.6 图书资源管理（管理员）

| 功能 | 实现 |
|------|------|
| **列表** | DataGrid 分页展示所有图书 |
| **新增** | 表单录入（ISBN/书名/作者/出版社/分类/位置/数量） |
| **编辑** | 弹出编辑窗口修改信息 |
| **删除** | 软删除（Status = Removed），有借出不可删 |

### 8.7 盘点库存（管理员，简化版）

| 功能 | 实现 |
|------|------|
| **单本盘点** | 选择图书 → 输入实际数量 → 系统计算差异 → 保存记录 |
| **盘点历史** | DataGrid 展示历史记录 |

### 8.8 读者信息管理（管理员）

| 功能 | 实现 |
|------|------|
| **列表** | DataGrid + 搜索（姓名/学号） |
| **新增** | 表单录入（用户名/密码/姓名/学号/电话） |
| **编辑** | 修改信息 + 调整借阅额度 |
| **停用/启用** | 切换 Status |
| **重置密码** | 重置为默认密码 "123456" |

### 8.9 数据统计（管理员，P2 阶段）

| 统计项 | 展示 |
|--------|------|
| **仪表盘数字卡片** | 总藏书 / 总读者 / 当前借出 / 逾期数 / 今日借还 |
| **借阅趋势** | LiveCharts2 折线图（最近30天） |
| **分类分布** | LiveCharts2 饼图 |
| **热门图书** | LiveCharts2 柱状图 Top 10 |

---

## 9. 页面与视图设计

### 9.1 页面导航结构

```
App
│
├── LoginView                           ← 登录
│
├── MainWindow（主窗口 Shell）
│   │
│   ├── [学生侧边栏]
│   │   ├── BookSearchView              ← 🔍 图书检索
│   │   ├── BookDetailView              ← 📖 图书详情
│   │   ├── MyBorrowsView               ← 📚 我的借阅
│   │   ├── MyReservationsView          ← 📋 我的预约
│   │   └── MyProfileView               ← 👤 个人中心
│   │
│   └── [管理员侧边栏]
│       ├── AdminDashboardView          ← 📊 仪表盘（复用 StatsView 简化）
│       ├── BookManageView              ← 📚 图书管理
│       ├── ReaderManageView            ← 👥 读者管理
│       ├── BorrowManageView            ← 📖 借阅管理
│       ├── InventoryView               ← 📦 库存盘点
│       ├── StatsView                   ← 📈 数据统计
│       └── AdminProfileView            ← 👤 个人中心
```

### 9.2 导航方案（简化版）

**不用 ContentControl + DataTemplate 的复杂绑定**，改用更直观的 **Visibility 切换**：

```xml
<!-- MainWindow.xaml — 主窗口结构 -->
<Window>
    <DockPanel>
        <!-- 顶部栏 -->
        <Border DockPanel.Dock="Top" Background="#2196F3" Padding="10">
            <Grid>
                <TextBlock Text="图书管理系统" Foreground="White" FontSize="18"/>
                <StackPanel Orientation="Horizontal" HorizontalAlignment="Right">
                    <TextBlock Text="{Binding CurrentUserName}" Foreground="White"/>
                    <Button Content="退出" Command="{Binding LogoutCommand}"/>
                </StackPanel>
            </Grid>
        </Border>

        <!-- 侧边栏 -->
        <StackPanel DockPanel.Dock="Left" Width="180" Background="#F5F5F5">
            <Button Content="图书检索" Command="{Binding NavigateCommand}"
                    CommandParameter="BookSearch"
                    Visibility="{Binding IsStudent, Converter={StaticResource Bool2Vis}}"/>
            <Button Content="我的借阅" Command="{Binding NavigateCommand}"
                    CommandParameter="MyBorrows"
                    Visibility="{Binding IsStudent, Converter={StaticResource Bool2Vis}}"/>
            <!-- ... 其他导航按钮 ... -->
        </StackPanel>

        <!-- 内容区域：各 View 叠放，通过 Visibility 切换 -->
        <Grid>
            <views:BookSearchView   Visibility="{Binding ShowBookSearch, Converter={...}}"/>
            <views:MyBorrowsView    Visibility="{Binding ShowMyBorrows, Converter={...}}"/>
            <!-- ... 其他视图 ... -->
        </Grid>
    </DockPanel>
</Window>
```

**MainViewModel 导航逻辑**：
```csharp
public partial class MainViewModel : ViewModelBase
{
    // 当前显示哪个页面（用一个枚举或字符串控制）
    [ObservableProperty] private string _currentPage = "BookSearch";

    // 角色判断
    public bool IsStudent => _auth.CurrentUser?.IsStudent == true;
    public bool IsAdmin => _auth.CurrentUser?.IsAdmin == true;
    public string CurrentUserName => _auth.CurrentUser?.RealName ?? "";

    // 导航命令
    [RelayCommand]
    private void Navigate(string page)
    {
        CurrentPage = page;
        // 触发对应 ViewModel 的初始化
    }

    // 页面可见性绑定
    public bool ShowBookSearch => CurrentPage == "BookSearch";
    public bool ShowMyBorrows => CurrentPage == "MyBorrows";
    // ... 其他页面
}
```

> **为什么简化**：ContentControl + DataTemplate 需要理解 ViewModel-First 导航、DataTemplate 自动匹配等概念，对小白不直观。Visibility 切换虽然"不优雅"，但**一看就懂，改起来也简单**。后期可以替换为 ContentControl 方案。

### 9.3 主窗口布局

```
┌──────────────────────────────────────────────────────────┐
│  📚 图书管理系统                   张三（学生）  [退出登录] │
├──────────┬───────────────────────────────────────────────┤
│          │                                               │
│ 🔍 检索   │  ┌─ 搜索条件 ────────────────────────────┐   │
│ 📚 借阅   │  │ 关键词：[___________]  分类：[全部 ▼]  │   │
│ 📋 预约   │  │                          [搜索]       │   │
│ 👤 我的   │  └───────────────────────────────────────┘   │
│          │                                               │
│          │  ┌─ 搜索结果 ────────────────────────────┐   │
│          │  │ ISBN │ 书名 │ 作者 │ 分类 │ 可借 │ 操作│   │
│          │  │──────┼──────┼──────┼──────┼──────┼────│   │
│          │  │ ...  │ ...  │ ...  │ ...  │ ...  │详情│   │
│          │  │ ...  │ ...  │ ...  │ ...  │ ...  │详情│   │
│          │  └───────────────────────────────────────┘   │
│          │                                               │
│          │  [< 上一页]  第 1/5 页  [下一页 >]            │
├──────────┴───────────────────────────────────────────────┤
│  © 2026 Library Management System                        │
└──────────────────────────────────────────────────────────┘
```

---

## 10. 业务流程

### 10.1 借书流程

```
用户点击"借书"
    │
    ▼
① 用户状态正常？── 否 ──→ ❌ "账户已停用"
    │ 是
    ▼
② 未超借阅上限？── 否 ──→ ❌ "已达上限(N本)"
    │ 是
    ▼
③ 图书可借数量>0？── 否 ──→ ❌ "无可借副本，请预约"
    │ 是
    ▼
④ 无逾期未还？── 否 ──→ ❌ "有逾期图书，请先归还"
    │ 是
    ▼
创建借阅记录（BorrowDate=今天, DueDate=今天+MaxBorrowDays）
    │
    ▼
图书 AvailableCount - 1
    │
    ▼
✅ "借阅成功！请于 yyyy-MM-dd 前归还"
```

### 10.2 还书流程

```
用户点击"归还"
    │
    ▼
查找借阅记录（Status = Borrowed）
    │
    ▼
① ReturnDate = 今天
   Status = Returned
    │
    ▼
② 是否逾期？
   │ 是 → 创建罚款记录（Fine.Amount = 逾期天数 × 0.1元）
   │ 否 → 跳过
    │
    ▼
③ 图书 AvailableCount + 1
    │
    ▼
④ 该书有预约排队？
   │ 是 → 首位预约 Status = Available
   │ 否 → 跳过
    │
    ▼
✅ "归还成功" （如有罚款则追加提示："已逾期N天，罚款X元"）
```

### 10.3 续借流程

```
用户点击"续借"
    │
    ▼
① RenewCount < 2？── 否 ──→ ❌ "已达最大续借次数"
    │ 是
    ▼
② 未逾期？── 否 ──→ ❌ "已逾期，请先归还"
    │ 是
    ▼
③ 该书无人预约？── 否 ──→ ❌ "有其他读者预约，无法续借"
    │ 是
    ▼
DueDate += MaxBorrowDays
RenewCount += 1
    │
    ▼
✅ "续借成功！新归还日期：yyyy-MM-dd"
```

### 10.4 预约流程

```
用户点击"预约"
    │
    ▼
① 图书可借数量 = 0？── 否 ──→ ❌ "有可借副本，请直接借阅"
    │ 是
    ▼
② 我的预约数 < 3？── 否 ──→ ❌ "预约数量达上限"
    │ 是
    ▼
③ 没有重复预约？── 否 ──→ ❌ "您已预约该书"
    │ 是
    ▼
创建预约记录（Status = Waiting, QueuePosition = 当前排队数+1）
    │
    ▼
✅ "预约成功！当前排队位置：第N位"

──────────────────────────────────────
[触发时机：图书归还时]
    │
    ▼
调用 ProcessQueueAsync(bookId)
    │
    ▼
找到该书排队首位（Status=Waiting, 按 ReserveDate 排序）
    │
    ▼
标记 Status = Available
    │
    ▼
（v2 简化：不做自动过期，由管理员手动处理超时未取的预约）
```

---

## 11. 依赖注入配置

```csharp
// App.xaml.cs
public partial class App : Application
{
    private IServiceProvider _sp = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _sp = services.BuildServiceProvider();

        // 初始化数据库
        using (var scope = _sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            await DbInitializer.InitializeAsync(db);
        }

        // 显示主窗口
        var mainWindow = _sp.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // ===== 数据库 =====
        services.AddDbContext<LibraryDbContext>(opt =>
            opt.UseSqlite("Data Source=library.db"));

        // ===== Service（保留接口，后期可替换实现）=====
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IBorrowService, BorrowService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IReaderService, ReaderService>();
        services.AddScoped<IStatsService, StatsService>();

        // ===== ViewModel =====
        services.AddTransient<MainViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<BookSearchViewModel>();
        services.AddTransient<BookDetailViewModel>();
        services.AddTransient<MyBorrowsViewModel>();
        services.AddTransient<MyReservationsViewModel>();
        services.AddTransient<MyProfileViewModel>();
        services.AddTransient<BookManageViewModel>();
        services.AddTransient<ReaderManageViewModel>();
        services.AddTransient<BorrowManageViewModel>();
        services.AddTransient<InventoryViewModel>();
        services.AddTransient<StatsViewModel>();
        services.AddTransient<AdminProfileViewModel>();

        // ===== View =====
        services.AddTransient<MainWindow>();
    }
}
```

---

## 12. 编码规范

### 12.1 命名约定

| 类型 | 规范 | 示例 |
|------|------|------|
| 类名/接口 | PascalCase | `BookService`, `IBookService` |
| 公共方法 | PascalCase + Async 后缀 | `SearchAsync()` |
| 私有字段 | _camelCase | `_bookService` |
| ViewModel 属性 | PascalCase | `SearchKeyword` |
| 命令 | 动词 + Command | `[RelayCommand] Search()` → 自动生成 `SearchCommand` |
| DTO | 实体名 + Dto | `BookDto` |

### 12.2 关键规则

| 规则 | 说明 |
|------|------|
| **async 规范** | 所有数据库操作用 `async/await`，方法名加 `Async` 后缀 |
| **错误处理** | Service 抛 `Exception(中文消息)` → ViewModel 用 `ExecuteAsync()` 捕获 → View 显示 `ErrorMessage` |
| **防重复点击** | `ExecuteAsync()` 检查 `IsBusy`，为 true 时直接 return |
| **DataContext** | View 的 DataContext 在 DI 中设置，不要在 View.xaml.cs 中 new |

### 12.3 错误处理流程

```
用户点击按钮
    → [RelayCommand] 调用 ViewModel 方法
        → ExecuteAsync(async () => { ... })
            → 调用 Service 方法
                → Service 校验失败: throw new Exception("已达借阅上限")
            → catch: ErrorMessage = "已达借阅上限"
        → View 绑定 ErrorMessage 显示红色提示文字
```

### 12.4 业务规则汇总表

| 规则 | 值 | 代码位置 |
|------|-----|---------|
| 学生最大借阅数 | 5 本 | `User.MaxBorrowCount` |
| 管理员最大借阅数 | 20 本 | 种子数据设置 |
| 学生借阅天数 | 30 天 | `User.MaxBorrowDays` |
| 管理员借阅天数 | 60 天 | 种子数据设置 |
| 最大续借次数 | 2 次 | `BorrowRecord.CanRenew` |
| 续借延长天数 | 同 MaxBorrowDays | `BorrowService.RenewAsync()` |
| 续借条件 | 未逾期 + 无人预约 | `BorrowService.RenewAsync()` |
| 预约上限 | 3 本 | `ReservationService.ReserveAsync()` |
| 逾期罚款 | 0.1 元/天 | `BorrowService.ReturnAsync()` |
| 借书前置条件 | 无逾期未还 | `BorrowService.BorrowAsync()` |

---

## 13. 迭代开发计划

### 迭代 1（第 1~7 天）—— 能跑起来

| 天 | 任务 | 交付物 |
|:--:|------|--------|
| 1 | 创建项目、安装 NuGet 包、配置 DI | 项目能编译运行 |
| 2 | 编写 Models（6 个实体） | 数据模型完成 |
| 3 | 编写 DbContext + DbInitializer + 首次 Migration | 数据库能创建 |
| 4 | 编写 IAuthService + AuthService | 登录逻辑完成 |
| 5 | 编写 LoginViewModel + LoginView | 登录页面完成 |
| 6 | 编写 MainViewModel + MainWindow（导航框架） | 登录后能看到主界面 |
| 7 | 联调：启动 → 建库 → 登录 → 主界面 | **里程碑：能登录** ✅ |

```
验收标准：
  ✅ 启动程序自动创建 SQLite 数据库
  ✅ 用 admin/admin123 登录成功
  ✅ 看到管理员主界面框架（侧边栏 + 内容区）
  ✅ 用 student01/123456 登录成功
  ✅ 看到学生主界面框架
  ✅ 退出登录回到登录页
```

### 迭代 2（第 8~15 天）—— 核心功能

| 天 | 任务 | 交付物 |
|:--:|------|--------|
| 8-9 | IBookService + BookSearchViewModel + View | 图书搜索 |
| 10-11 | BookDetailViewModel + View | 图书详情 |
| 12-13 | IBorrowService（借+还+续借）| 借书还书续借 |
| 14 | MyBorrowsViewModel + View | 我的借阅列表 |
| 15 | 联调 + Bug 修复 | **里程碑：学生能借还书** ✅ |

```
验收标准：
  ✅ 搜索图书（关键词+分类筛选）
  ✅ 查看图书详情（显示可借数量）
  ✅ 学生借书（各种校验生效）
  ✅ 学生归还（正常还 + 逾期罚款记录）
  ✅ 学生续借（次数限制+逾期限制）
  ✅ 我的借阅列表（显示所有借阅记录）
```

### 迭代 3（第 16~22 天）—— 管理功能 + 预约

| 天 | 任务 | 交付物 |
|:--:|------|--------|
| 16-17 | IReservationService + 预约功能 | 预约 + 队列 |
| 18-19 | BookManageViewModel + View（增删改） | 图书管理 |
| 20 | ReaderManageViewModel + View | 读者管理 |
| 21 | BorrowManageViewModel + View | 借阅管理 |
| 22 | MyProfileViewModel + AdminProfileViewModel | 个人中心 |

```
验收标准：
  ✅ 图书无可借时可预约
  ✅ 还书后预约队列推进
  ✅ 管理员增删改图书
  ✅ 管理员管理读者（增/改/停用/重置密码）
  ✅ 管理员查看所有借阅记录
  ✅ 个人中心修改信息+改密码
```

### 迭代 4（第 23~30 天）—— 锦上添花

| 天 | 任务 | 交付物 |
|:--:|------|--------|
| 23-24 | IInventoryService + 盘点功能 | 库存盘点 |
| 25-26 | IStatsService + StatsView + LiveCharts2 | 数据统计图表 |
| 27-28 | UI 美化（统一样式、配色、间距） | 界面美化 |
| 29 | 全面测试 + Bug 修复 | 质量保障 |
| 30 | 写文档 + 打包发布 | **交付** 🎉 |

---

## 14. 扩展预留清单

以下是 v2 中**已定义接口但未实现**的功能，后期扩展时只需实现 Service 并注册 DI：

### 14.1 通知系统

```
当前状态：接口已定义（INotificationService），无实体，无页面
扩展步骤：
  1. 新增 Notification 实体
  2. 实现 NotificationService
  3. 新增通知页面（铃铛图标 + 未读数）
  4. 在还书/预约触发时调用 SendAsync()
  5. （进阶）定时器检查预约过期
```

### 14.2 罚款缴纳

```
当前状态：接口已定义（IFineService），Fine 实体已存在
扩展步骤：
  1. 实现 FineService
  2. 新增罚款页面（我的罚款列表 + 缴纳按钮）
  3. 管理员端新增罚款管理（免除/查看）
  4. 在借书校验中加入"无未缴罚款"检查
```

### 14.3 批量盘点

```
当前状态：接口只定义了单本盘点
扩展步骤：
  1. IInventoryService 增加 BatchCheckAsync()
  2. 新增批量盘点 View（DataGrid 逐行输入）
  3. 支持 CSV 导入盘点数据
```

### 14.4 图书分类层级

```
当前状态：BookCategory 自引用已配置，但只用了一层
扩展步骤：
  1. 分类管理页面（树形展示）
  2. 搜索时支持子分类筛选
```

### 14.5 其他可预留扩展点

| 扩展方向 | 预留位置 | 说明 |
|---------|---------|------|
| 多数据库支持 | DI 注册 DbContext | 改连接字符串即可切换 SQL Server/MySQL |
| 日志系统 | Service 构造函数 | 注入 ILogger<T> 即可 |
| 数据导出 | StatsService | 增加 ExportToExcelAsync() |
| 图书封面上传 | BookService | CoverImage 改为文件路径 |
| 邮件/短信通知 | NotificationService 实现 | 替换站内通知为外部通知 |
| ISBN 自动填充 | BookService.AddAsync | 调用外部 ISBN API |

---

## 附录：v1 审查问题修复对照表

| v1 问题 | v2 修复方式 |
|--------|-----------|
| 🔴 通知系统缺失 | 预留 INotificationService 接口，v2 不实现 |
| 🔴 种子数据 BCrypt 不稳定 | 改为 DbInitializer 运行时插入 |
| 🔴 罚款检查无实现 | 预留 IFineService，v2 借书不检查罚款 |
| 🟡 IInitializable 未定义 | 去掉，改用简单字符串导航 |
| 🟡 Overdue 状态混乱 | 去掉 Overdue 状态，改为运行时计算 IsOverdue |
| 🟡 QueuePosition 不更新 | ProcessQueueAsync 中重排 |
| 🟡 管理员缺个人中心 | 补充 AdminProfileViewModel + View |
| 🟢 DTO 未定义 | 补充 6 个核心 DTO 完整字段 |
| 🟢 预约有效期混淆 | 简化：去掉过期机制，管理员手动处理 |
| 🟢 共享视图角色区分 | Visibility 绑定 IsStudent/IsAdmin |
