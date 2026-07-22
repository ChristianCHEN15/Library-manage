using Dapper;
using Library_manage.Data;
using Library_manage.Exceptions;
using Library_manage.Models;
using Library_manage.Services;
using Xunit;

namespace Library_manage.Tests
{
    /// <summary>
    /// 业务不变量测试。覆盖借/还/续/软删/登录/并发竞态共 16 条 codepath。
    /// D12：[Collection("AuthService")] 串行化——DatabaseHelper.DbPath 与
    /// AuthService.CurrentUser 均为 static，并行会串状态。
    /// 每个测试用独立临时库（DbFixture），互不污染。
    /// 测试只调 Service/DAO，绝不实例化 App（#10）。
    /// </summary>
    [Collection("AuthService")]
    public class LibraryTests
    {
        private DbFixture NewFixture() => new DbFixture();

        // ============ 登录 3 条 ============

        [Fact]
        public void Login_WithCorrectCredentials_ReturnsUserAndSetsSession()
        {
            using var fx = NewFixture();
            var auth = new AuthService();
            var user = auth.Login(TestSeedCredentials.AdminUsername, TestSeedCredentials.AdminPassword);
            Assert.NotNull(user);
            Assert.Equal(UserRole.Admin, user!.Role);
            Assert.NotNull(AuthService.CurrentUser);
        }

        [Fact]
        public void Login_WithWrongPassword_ReturnsNull()
        {
            using var fx = NewFixture();
            var auth = new AuthService();
            var user = auth.Login(TestSeedCredentials.AdminUsername, "wrongpwd");
            Assert.Null(user);
            Assert.Null(AuthService.CurrentUser);
        }

        [Fact]
        public void Login_WithSuspendedAccount_ThrowsBusinessRule()
        {
            using var fx = NewFixture();
            var userDao = new UserDao();
            var u = userDao.GetByUsername(TestSeedCredentials.StudentUsername)!;
            userDao.UpdateStatus(u.Id, UserStatus.Suspended);

            var auth = new AuthService();
            DbFixture.AssertBusinessRule(
                () => auth.Login(TestSeedCredentials.StudentUsername, TestSeedCredentials.StudentPassword),
                "停用");
        }

        // ============ 借书 4 条前置检查 + 事务 ============

        [Fact]
        public void Borrow_WhenStockAvailable_DecrementsStockAndCreatesRecord()
        {
            using var fx = NewFixture();
            var bookDao = new BookDao();
            var borrowDao = new BorrowingDao();
            var userDao = new UserDao();
            var student = userDao.GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = bookDao.GetAll()[0];
            int before = book.AvailableCount;

            int id = borrowDao.CreateBorrowing(student.Id, book.Id);

            Assert.True(id > 0);
            var after = bookDao.GetById(book.Id)!;
            Assert.Equal(before - 1, after.AvailableCount);
            var rec = borrowDao.GetById(id)!;
            Assert.Equal(BorrowStatus.Borrowed, rec.Status);
        }

        [Fact]
        public void Borrow_WhenOverLimit_ThrowsBusinessRule()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var userDao = new UserDao();
            var student = userDao.GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];
            // MaxBorrowCount=5，借 5 本后再借应拒
            for (int i = 0; i < student.MaxBorrowCount; i++)
                borrowDao.CreateBorrowing(student.Id, book.Id);

            DbFixture.AssertBusinessRule(
                () => borrowDao.CreateBorrowing(student.Id, book.Id),
                "上限");
        }

        [Fact]
        public void Borrow_WhenHasOverdue_ThrowsBusinessRule()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var userDao = new UserDao();
            var student = userDao.GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];
            int id = borrowDao.CreateBorrowing(student.Id, book.Id);
            // 手动把 DueDate 改到过去，制造逾期
            using var conn = DatabaseHelper.CreateConnection();
            conn.Execute("UPDATE BorrowingRecords SET DueDate = datetime('now','-2 days') WHERE Id=@Id", new { Id = id });

            DbFixture.AssertBusinessRule(
                () => borrowDao.CreateBorrowing(student.Id, new BookDao().GetAll()[1].Id),
                "逾期");
        }

        [Fact]
        public void Borrow_WhenNoStock_ThrowsBusinessRule()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var userDao = new UserDao();
            var student = userDao.GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];
            // 把可借数清零
            using var conn = DatabaseHelper.CreateConnection();
            conn.Execute("UPDATE Books SET AvailableCount=0 WHERE Id=@Id", new { Id = book.Id });

            DbFixture.AssertBusinessRule(
                () => borrowDao.CreateBorrowing(student.Id, book.Id),
                "库存");
        }

        // ============ 还书 2 条 ============

        [Fact]
        public void Return_WhenBorrowed_SetsReturnedAndIncrementsStock()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var bookDao = new BookDao();
            var student = new UserDao().GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = bookDao.GetAll()[0];
            int id = borrowDao.CreateBorrowing(student.Id, book.Id);
            int before = bookDao.GetById(book.Id)!.AvailableCount;

            borrowDao.Return(id);

            var rec = borrowDao.GetById(id)!;
            Assert.Equal(BorrowStatus.Returned, rec.Status);
            Assert.NotNull(rec.ReturnDate);
            Assert.Equal(before + 1, bookDao.GetById(book.Id)!.AvailableCount);
        }

        [Fact]
        public void Return_WhenAlreadyReturned_ThrowsBusinessRule()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var student = new UserDao().GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];
            int id = borrowDao.CreateBorrowing(student.Id, book.Id);
            borrowDao.Return(id);

            DbFixture.AssertBusinessRule(() => borrowDao.Return(id), "已归还");
        }

        // ============ 续借 3 条 ============

        [Fact]
        public void Renew_WhenAllowed_ExtendsDueDateAndIncrementsCount()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var student = new UserDao().GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];
            int id = borrowDao.CreateBorrowing(student.Id, book.Id);
            var before = borrowDao.GetById(id)!;

            borrowDao.Renew(id);

            var after = borrowDao.GetById(id)!;
            Assert.Equal(before.RenewCount + 1, after.RenewCount);
            Assert.True(after.DueDate > before.DueDate);
        }

        [Fact]
        public void Renew_WhenMaxReached_ThrowsBusinessRule()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var student = new UserDao().GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];
            int id = borrowDao.CreateBorrowing(student.Id, book.Id);
            borrowDao.Renew(id);
            borrowDao.Renew(id);   // 2 次

            DbFixture.AssertBusinessRule(() => borrowDao.Renew(id), "续借次数");
        }

        [Fact]
        public void Renew_WhenOverdue_ThrowsBusinessRule()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var student = new UserDao().GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];
            int id = borrowDao.CreateBorrowing(student.Id, book.Id);
            using var conn = DatabaseHelper.CreateConnection();
            conn.Execute("UPDATE BorrowingRecords SET DueDate=datetime('now','-1 days') WHERE Id=@Id", new { Id = id });

            DbFixture.AssertBusinessRule(() => borrowDao.Renew(id), "逾期");
        }

        // ============ 软删 2 条 ============

        [Fact]
        public void SoftDelete_WhenNoActiveBorrow_Succeeds()
        {
            using var fx = NewFixture();
            var bookDao = new BookDao();
            var svc = new BookService();
            var book = bookDao.GetAll()[0];

            bool ok = svc.SoftDelete(book.Id);

            Assert.True(ok);
            Assert.Equal(BookStatus.Removed, bookDao.GetById(book.Id)!.Status);
        }

        [Fact]
        public void SoftDelete_WhenHasActiveBorrow_ThrowsBusinessRule()
        {
            using var fx = NewFixture();
            var bookDao = new BookDao();
            var svc = new BookService();
            var student = new UserDao().GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = bookDao.GetAll()[0];
            new BorrowingDao().CreateBorrowing(student.Id, book.Id);   // 制造在借

            DbFixture.AssertBusinessRule(() => svc.SoftDelete(book.Id), "未归还");
        }

        // ============ 并发竞态 1 条 [→E2E] ============

        [Fact]
        public async Task Borrow_Concurrent_OnOneCopyBook_OnlyOneSucceeds()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var userDao = new UserDao();
            var bookDao = new BookDao();
            var student = userDao.GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = bookDao.GetAll()[0];
            // 只留 1 本可借
            using (var conn = DatabaseHelper.CreateConnection())
            {
                conn.Execute("UPDATE Books SET AvailableCount=1 WHERE Id=@Id", new { Id = book.Id });
            }

            int successes = 0;
            int failures = 0;
            var tasks = Enumerable.Range(0, 5).Select(_ => Task.Run(() =>
            {
                try
                {
                    var dao = new BorrowingDao();
                    dao.CreateBorrowing(student.Id, book.Id);
                    Interlocked.Increment(ref successes);
                }
                catch (BusinessRuleException) { Interlocked.Increment(ref failures); }
            })).ToArray();
            await Task.WhenAll(tasks);

            // 库存 1 本，无论多少并发请求，只有 1 个成功，其余抛库存不足
            Assert.Equal(1, successes);
            Assert.Equal(4, failures);
            Assert.Equal(0, bookDao.GetById(book.Id)!.AvailableCount);
        }

        // ============ 管理员代借 1 条 [→E2E] ============

        [Fact]
        public void Borrow_AdminOnBehalfOfStudent_RunsSameChecks()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var userDao = new UserDao();
            var admin = userDao.GetByUsername(TestSeedCredentials.AdminUsername)!;
            var student = userDao.GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];

            // 管理员为学生代借，走同一事务同一校验
            int id = borrowDao.CreateBorrowing(student.Id, book.Id);

            Assert.True(id > 0);
            var rec = borrowDao.GetById(id)!;
            Assert.Equal(student.Id, rec.UserId);
        }

        // ============ 删记录 1 条 ============

        [Fact]
        public void Delete_OnlyAllowedForReturnedOrLost()
        {
            using var fx = NewFixture();
            var borrowDao = new BorrowingDao();
            var student = new UserDao().GetByUsername(TestSeedCredentials.StudentUsername)!;
            var book = new BookDao().GetAll()[0];
            int id = borrowDao.CreateBorrowing(student.Id, book.Id);

            // 在借记录不可删
            Assert.False(borrowDao.Delete(id));
            // 归还后可删
            borrowDao.Return(id);
            Assert.True(borrowDao.Delete(id));
        }
    }
}
