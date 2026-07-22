using System.Diagnostics;
using System.IO;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.UIA3;
using Path = System.IO.Path;

namespace Library_manage.UITests;

/// <summary>
/// FlaUI UI 实测脚本：启动 app → 登录 → 导航各页 → 图书增删 → 借还。
/// 每步打印 PASS/FAIL + 失败时截图。最后汇总。
/// 用法：dotnet run --project Library_manage.UITests
/// </summary>
internal static class Program
{
    private static int _passed, _failed;
    private static readonly string ShotDir = Path.Combine(Path.GetTempPath(), "libui_shots");

    static int Main()
    {
        Directory.CreateDirectory(ShotDir);
        var exePath = FindExe();
        if (exePath == null)
        {
            Console.WriteLine("FATAL: 找不到 Library_manage.exe");
            return 2;
        }

        Console.WriteLine($"启动: {exePath}");
        var app = Application.Launch(exePath);
        using var automation = new UIA3Automation();
        app.WaitWhileMainHandleIsMissing(TimeSpan.FromSeconds(10));

        var steps = new (string Name, Action<Application, AutomationBase>[] Body)[]
        {
            ("登录窗出现",        new[] { Step_LoginWindowVisible }),
            ("输入凭据并登录",    new[] { Step_Login }),
            ("主窗出现",          new[] { Step_MainWindowVisible }),
            ("导航到图书管理",    new[] { Step_NavigateBooks }),
            ("新增图书",          new[] { Step_AddBook }),
            ("编辑图书",          new[] { Step_EditBook }),
            ("导航到借阅管理",    new[] { Step_NavigateBorrowings }),
            ("借书并归还",        new[] { Step_BorrowAndReturn }),
            ("导航到仪表盘",      new[] { Step_NavigateDashboard }),
            ("导航到读者管理",    new[] { Step_NavigateUsers }),
        };

        foreach (var (name, body) in steps)
        {
            try
            {
                foreach (var fn in body) fn(app, automation);
                Pass(name);
            }
            catch (Exception ex)
            {
                Fail(name, ex);
                // 关键步失败则终止
                if (name is "登录窗出现" or "输入凭据并登录" or "主窗出现")
                {
                    Console.WriteLine($"  关键步失败，终止后续测试。");
                    break;
                }
            }
        }

        try { app.Close(); } catch { }
        try { app.Dispose(); } catch { }
        Console.WriteLine($"\n==== 汇总: 通过 {_passed}, 失败 {_failed} ====");
        return _failed == 0 ? 0 : 1;
    }

    // ===== Steps =====

    private static void Step_LoginWindowVisible(Application app, AutomationBase auto)
    {
        var win = WaitForWindow(auto, w => w.Title == "登录", TimeSpan.FromSeconds(10));
        if (win == null) throw new Exception("10s 内未出现标题为「登录」的窗口");
    }

    private static void Step_Login(Application app, AutomationBase auto)
    {
        var win = WaitForWindow(auto, w => w.Title == "登录", TimeSpan.FromSeconds(5))
                  ?? throw new Exception("登录窗未找到");
        var boxes = win.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit));
        if (boxes.Length < 2) throw new Exception($"登录窗 TextBox 不足（{boxes.Length}），期望≥2");
        var uBox = boxes[0].AsTextBox();
        var pBox = boxes[1].AsTextBox();
        // 直接赋 .Text + 点击下一个控件触发 LostFocus，确保 WPF 绑定更新源
        // （程序化赋 .Text 不触发 PropertyChanged 绑定，需 LostFocus 兜底）
        uBox.Text = "admin";
        pBox.Text = "admin123";
        Wait.UntilInputIsProcessed();
        pBox.Click();   // focus 密码框 → 用户名框 LostFocus → 绑定更新
        Wait.UntilInputIsProcessed();
        var btn = win.FindFirstDescendant(cf => cf.ByName("登录"))?.AsButton()
                  ?? throw new Exception("找不到「登录」按钮");
        btn.Click();
        Wait.UntilInputIsProcessed();
        var gone = WaitFor(() => auto.GetDesktop().FindFirstChild(cf => cf.ByName("登录")) == null, TimeSpan.FromSeconds(8));
        if (!gone) throw new Exception("点击登录后 8s 内登录窗仍在（可能登录失败）");
    }

    private static void Step_MainWindowVisible(Application app, AutomationBase auto)
    {
        var win = WaitForWindow(auto, w => w.Title == "图书管理系统", TimeSpan.FromSeconds(10));
        if (win == null) throw new Exception("10s 内未出现主窗「图书管理系统」");
    }

    private static void Step_NavigateBooks(Application app, AutomationBase auto)
    {
        ClickNavButton(auto, "图书管理");
    }

    private static void Step_AddBook(Application app, AutomationBase auto)
    {
        var win = GetMain(auto);
        var edits = win.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit));
        if (edits.Length < 4) throw new Exception($"图书页 TextBox 不足（{edits.Length}），期望≥4（含搜索框+表单）");
        // 顺序：搜索框(0), ISBN(1), 书名(2), 作者(3), 出版社(4), 分类(5), 位置(6), 总数(7), 可借(8)
        // 设 .Text 后点下一个控件触发 LostFocus，确保 WPF 绑定更新源（PropertyChanged 不响应程序化赋值）
        void SetAndAdvance(int idx, string val)
        {
            edits[idx].AsTextBox().Text = val;
            Wait.UntilInputIsProcessed();
            edits[idx + 1].AsTextBox().Click();   // focus 下一个 → 上一个 LostFocus → 绑定更新
            Wait.UntilInputIsProcessed();
        }
        SetAndAdvance(1, "978-TEST-001");   // ISBN
        SetAndAdvance(2, "FlaUI测试书");      // 书名
        SetAndAdvance(3, "测试作者");         // 作者
        edits[7].AsTextBox().Text = "3";     // 总数
        Wait.UntilInputIsProcessed();
        edits[8].AsTextBox().Text = "3";     // 可借
        Wait.UntilInputIsProcessed();
        var save = win.FindFirstDescendant(cf => cf.ByName("保存"))?.AsButton()
                   ?? throw new Exception("找不到「保存」按钮");
        save.Click();
        Wait.UntilInputIsProcessed();
        System.Threading.Thread.Sleep(1200);
        // 验证：成功提示出现（最可靠信号）
        var ok = WaitFor(() =>
        {
            var labels = win.FindAllDescendants(cf => cf.ByControlType(ControlType.Text));
            return labels.Any(l => (l.AsLabel().Text ?? "").Contains("新增成功"));
        }, TimeSpan.FromSeconds(6));
        if (!ok) throw new Exception("保存后未出现「新增成功」提示（保存可能失败）");
    }

    private static void Step_EditBook(Application app, AutomationBase auto)
    {
        // 编辑流程：选中表格第一行图书 → 表单自动填充该书信息 → 改作者字段 → 保存 → 验证
        var win = GetMain(auto);
        var grid = win.FindFirstDescendant(cf => cf.ByControlType(ControlType.DataGrid))?.AsDataGridView()
                   ?? throw new Exception("图书管理页找不到图书表格");

        if (grid.Rows.Length == 0) throw new Exception("图书表格为空，无法编辑");
        // 点击第一行首个单元格触发选中（DataGrid SelectedItem → VM.SelectedBook → 表单自动填充）
        var firstRow = grid.Rows[0];
        if (firstRow.Cells.Length > 0) firstRow.Cells[0].Click();
        else firstRow.Click();
        Wait.UntilInputIsProcessed();
        System.Threading.Thread.Sleep(700);

        // 验证表单已自动填充：ISBN 框应非空（说明 SelectedBook→EditXxx 联动生效）
        var edits = win.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit));
        if (edits.Length < 4) throw new Exception($"图书页 TextBox 不足（{edits.Length}）");
        // 顺序：搜索框(0), ISBN(1), 书名(2), 作者(3), 出版社(4), 分类(5), 位置(6), 总数(7), 可借(8)
        string isbnBefore = edits[1].AsTextBox().Text ?? "";
        if (string.IsNullOrWhiteSpace(isbnBefore))
            throw new Exception("选中图书后 ISBN 框未自动填充（表单联动失效）");

        // 改作者字段：填新值 → 点下一个控件触发 LostFocus 绑定更新
        const string newAuthor = "编辑后作者";
        edits[3].AsTextBox().Text = newAuthor;
        Wait.UntilInputIsProcessed();
        edits[4].AsTextBox().Click();
        Wait.UntilInputIsProcessed();

        var save = win.FindFirstDescendant(cf => cf.ByName("保存"))?.AsButton()
                   ?? throw new Exception("找不到「保存」按钮");
        save.Click();
        Wait.UntilInputIsProcessed();
        System.Threading.Thread.Sleep(1200);

        // 验证：出现「修改成功」提示（保存分支走对 + 不再被枚举存储问题吞掉）
        var ok = WaitFor(() =>
        {
            var labels = win.FindAllDescendants(cf => cf.ByControlType(ControlType.Text));
            return labels.Any(l => (l.AsLabel().Text ?? "").Contains("修改成功"));
        }, TimeSpan.FromSeconds(6));
        if (!ok) throw new Exception("保存后未出现「修改成功」提示（编辑保存失败或表单未联动）");

        // 重新读取表格确认行数据确实更新（作者列出现新值）
        // 重新选中第一行触发刷新（列表已 Save 后重载）
        System.Threading.Thread.Sleep(500);
        var reGrid = win.FindFirstDescendant(cf => cf.ByControlType(ControlType.DataGrid))?.AsDataGridView();
        if (reGrid != null && reGrid.Rows.Length > 0)
        {
            reGrid.Rows[0].Cells[0].Click();
            Wait.UntilInputIsProcessed();
            System.Threading.Thread.Sleep(700);
            var editsAfter = win.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit));
            string authorAfter = editsAfter[3].AsTextBox().Text ?? "";
            if (!authorAfter.Contains(newAuthor))
                throw new Exception($"保存后重新选中，作者框为「{authorAfter}」，未反映修改值「{newAuthor}」");
        }
    }

    private static void Step_NavigateBorrowings(Application app, AutomationBase auto)
    {
        ClickNavButton(auto, "借阅管理");
        var win = GetMain(auto);
        var borrowBtn = win.FindFirstDescendant(cf => cf.ByName("借书"));
        if (borrowBtn == null) throw new Exception("借阅页找不到「借书」按钮");
    }

    private static void Step_BorrowAndReturn(Application app, AutomationBase auto)
    {
        // 管理员登录后，借阅页有"图书ID"和"用户ID"输入框 + 借书/归还/续借按钮
        var win = GetMain(auto);
        var edits = win.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit));
        if (edits.Length < 2) throw new Exception($"借阅页 TextBox 不足（{edits.Length}）");
        // 取一本存在的图书 ID：导航到图书管理读 DataGrid 第一行，或直接用种子书的 ID。
        // 种子书 ID 从 1 开始（admin=1, student01=2, C#高级编程=1, 算法导论=2）。
        // 但管理员代借需指定用户ID。用 student01 的 ID=2。
        // edits[0]=图书ID, edits[1]=用户ID（管理员可见）
        edits[0].AsTextBox().Text = "1";   // 图书 ID=1 (C# 高级编程)
        edits[1].AsTextBox().Click();
        Wait.UntilInputIsProcessed();
        edits[1].AsTextBox().Text = "2";   // 用户 ID=2 (student01)
        Wait.UntilInputIsProcessed();

        var borrowBtn = win.FindFirstDescendant(cf => cf.ByName("借书"))?.AsButton()
                        ?? throw new Exception("找不到「借书」按钮");
        borrowBtn.Click();
        Wait.UntilInputIsProcessed();
        System.Threading.Thread.Sleep(1200);

        // 验证借阅成功提示
        var borrowed = WaitFor(() =>
            win.FindAllDescendants(cf => cf.ByControlType(ControlType.Text))
               .Any(l => (l.AsLabel().Text ?? "").Contains("借阅成功")), TimeSpan.FromSeconds(5));
        if (!borrowed) throw new Exception("借书后未出现「借阅成功」提示");

        // 选第一行记录并归还（点击行的首个单元格触发 DataGrid 选中）
        var grid = win.FindFirstDescendant(cf => cf.ByControlType(ControlType.DataGrid))?.AsDataGridView();
        if (grid == null || grid.Rows.Length == 0) throw new Exception("借阅列表为空，无法归还");
        var row = grid.Rows[0];
        if (row.Cells.Length > 0)
        {
            row.Cells[0].Click();
        }
        else
        {
            row.Click();
        }
        Wait.UntilInputIsProcessed();
        System.Threading.Thread.Sleep(500);

        var returnBtn = win.FindFirstDescendant(cf => cf.ByName("归还"))?.AsButton()
                        ?? throw new Exception("找不到「归还」按钮");
        returnBtn.Click();
        Wait.UntilInputIsProcessed();
        System.Threading.Thread.Sleep(1500);

        var returned = WaitFor(() =>
            win.FindAllDescendants(cf => cf.ByControlType(ControlType.Text))
               .Any(l => (l.AsLabel().Text ?? "").Contains("归还成功")), TimeSpan.FromSeconds(5));
        if (!returned) throw new Exception("归还后未出现「归还成功」提示（可能未选中记录）");
    }

    private static void Step_NavigateDashboard(Application app, AutomationBase auto)
    {
        ClickNavButton(auto, "仪表盘");
        System.Threading.Thread.Sleep(600);
    }

    private static void Step_NavigateUsers(Application app, AutomationBase auto)
    {
        ClickNavButton(auto, "读者管理");
        System.Threading.Thread.Sleep(600);
        var win = GetMain(auto);
        var saveBtn = win.FindFirstDescendant(cf => cf.ByName("保存"));
        if (saveBtn == null) throw new Exception("读者页找不到「保存」按钮");
    }

    // ===== Helpers =====

    private static void ClickNavButton(AutomationBase auto, string label)
    {
        var win = GetMain(auto);
        var btn = win.FindFirstDescendant(cf => cf.ByName(label))?.AsButton()
                  ?? throw new Exception($"找不到导航按钮「{label}」");
        btn.Invoke();
        Wait.UntilInputIsProcessed();
        System.Threading.Thread.Sleep(800);
    }

    private static Window GetMain(AutomationBase auto)
    {
        return WaitForWindow(auto, w => w.Title == "图书管理系统", TimeSpan.FromSeconds(5))
               ?? throw new Exception("主窗未找到");
    }

    private static Window? WaitForWindow(AutomationBase auto, Func<Window, bool> pred, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            foreach (var w in auto.GetDesktop().FindAllChildren(cf => cf.ByControlType(ControlType.Window)).Select(x => x.AsWindow()))
            {
                if (w != null && pred(w)) return w;
            }
            System.Threading.Thread.Sleep(300);
        }
        return null;
    }

    private static bool WaitFor(Func<bool> cond, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (cond()) return true;
            System.Threading.Thread.Sleep(200);
        }
        return false;
    }

    private static string? FindExe()
    {
        var root = AppDomain.CurrentDomain.BaseDirectory;
        var probe = root;
        for (int i = 0; i < 6; i++)
        {
            var candidate = Path.Combine(probe, "Library_manage", "bin", "Debug", "net9.0-windows", "Library_manage.exe");
            if (File.Exists(candidate)) return candidate;
            probe = Path.GetFullPath(Path.Combine(probe, ".."));
        }
        return null;
    }

    private static void Pass(string name) { _passed++; Console.WriteLine($"[PASS] {name}"); }
    private static void Fail(string name, Exception ex)
    {
        _failed++;
        Console.WriteLine($"[FAIL] {name}: {ex.GetType().Name}: {ex.Message}");
        Console.WriteLine($"  {ex.StackTrace?.Split('\n').FirstOrDefault(s => s.Contains("Program.cs"))?.Trim()}");
    }
}
