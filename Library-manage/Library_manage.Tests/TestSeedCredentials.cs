namespace Library_manage.Tests
{
    /// <summary>
    /// 测试用种子凭据常量（#5）。
    /// 所有测试引用常量而非字面量——密码哈希升级时只改一处，
    /// 避免 16 个测试散落明文字面量、升级即全崩。
    /// </summary>
    public static class TestSeedCredentials
    {
        public const string AdminUsername = "admin";
        public const string AdminPassword = "admin123";
        public const string StudentUsername = "student01";
        public const string StudentPassword = "123456";
        public const string DefaultResetPassword = "123456";
    }
}
