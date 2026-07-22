using Library_manage.Data;
using Library_manage.Exceptions;
using Library_manage.Services;
using Xunit;
using System.IO;

namespace Library_manage.Tests
{
    /// <summary>
    /// 测试夹具：每个测试用独立临时库文件，不污染开发库。
    /// 每个测试建表+种子后跑。DatabaseHelper.DbPath 是 static，故 D12 用 [Collection] 串行化。
    /// </summary>
    public class DbFixture : IDisposable
    {
        private static int _counter;
        private readonly string _tempDbPath;

        public DbFixture()
        {
            _tempDbPath = Path.Combine(Path.GetTempPath(),
                $"libtest_{Interlocked.Increment(ref _counter)}_{Guid.NewGuid():N}.db");
            DatabaseHelper.SetDbPath(_tempDbPath);
            DatabaseHelper.InitializeDatabase();
            DatabaseHelper.SeedData();
        }

        public void Dispose()
        {
            try { if (File.Exists(_tempDbPath)) File.Delete(_tempDbPath); } catch { }
            // 清空 static 会话，隔离测试间状态
            AuthService.LogoutForTests();
            GC.SuppressFinalize(this);
        }

        /// <summary>断言抛 BusinessRuleException 且消息含关键词。</summary>
        public static void AssertBusinessRule(Action act, string messageFragment)
        {
            var ex = Assert.ThrowsAny<BusinessRuleException>(act);
            Assert.Contains(messageFragment, ex.Message);
        }
    }
}
