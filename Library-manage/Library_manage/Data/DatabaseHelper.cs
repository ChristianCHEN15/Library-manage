using Dapper;
using Microsoft.Data.Sqlite;
using System.IO;

namespace Library_manage.Data
{
    // 数据库的小帮手类,管连接、建表、种子数据
    // 全静态方法,没状态,直接 DatabaseHelper.Xxx() 这么调
    public static class DatabaseHelper
    {
        // 数据库文件路径,默认放在程序目录下叫 library.db
        public static string DbPath { get; private set; } =
            Path.Combine(AppContext.BaseDirectory, "library.db");

        // 测试用的:把数据库路径换到临时文件,别污染开发的库
        public static void SetDbPath(string path)
        {
            DbPath = path;
        }

        // 建一个连接,顺便把外键约束打开,再设一下忙等待超时
        // 这样几个地方同时写的时候会排队等,不会直接报 database is locked
        public static SqliteConnection CreateConnection()
        {
            SqliteConnection conn = new SqliteConnection("Data Source=" + DbPath + ";Default Timeout=5");
            conn.Open();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
                cmd.ExecuteNonQuery();
            }
            return conn;
        }

        // 第一次跑的时候建表,带了 IF NOT EXISTS 所以重复执行也没事
        public static void InitializeDatabase()
        {
            using (var conn = CreateConnection())
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText =
                        "CREATE TABLE IF NOT EXISTS Users (" +
                        "  Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                        "  Username TEXT NOT NULL UNIQUE, " +
                        "  PasswordHash TEXT NOT NULL, " +
                        "  RealName TEXT NOT NULL, " +
                        "  Role TEXT NOT NULL DEFAULT 'Student', " +
                        "  Status TEXT NOT NULL DEFAULT 'Active', " +
                        "  StudentId TEXT, " +
                        "  Phone TEXT, " +
                        "  Email TEXT, " +
                        "  MaxBorrowCount INTEGER NOT NULL DEFAULT 5, " +
                        "  MaxBorrowDays INTEGER NOT NULL DEFAULT 30, " +
                        "  CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))" +
                        "); " +
                        "CREATE TABLE IF NOT EXISTS Books (" +
                        "  Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                        "  ISBN TEXT NOT NULL, " +
                        "  Title TEXT NOT NULL, " +
                        "  Author TEXT NOT NULL, " +
                        "  Publisher TEXT, " +
                        "  CategoryName TEXT, " +
                        "  Location TEXT, " +
                        "  TotalCount INTEGER NOT NULL DEFAULT 0, " +
                        "  AvailableCount INTEGER NOT NULL DEFAULT 0, " +
                        "  Status TEXT NOT NULL DEFAULT 'Active', " +
                        "  CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))" +
                        "); " +
                        "CREATE TABLE IF NOT EXISTS BorrowingRecords (" +
                        "  Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                        "  UserId INTEGER NOT NULL, " +
                        "  BookId INTEGER NOT NULL, " +
                        "  BorrowDate TEXT NOT NULL, " +
                        "  DueDate TEXT NOT NULL, " +
                        "  ReturnDate TEXT, " +
                        "  RenewCount INTEGER NOT NULL DEFAULT 0, " +
                        "  Status TEXT NOT NULL DEFAULT 'Borrowed', " +
                        "  FOREIGN KEY (UserId) REFERENCES Users(Id), " +
                        "  FOREIGN KEY (BookId) REFERENCES Books(Id)" +
                        "); " +
                        "CREATE INDEX IF NOT EXISTS IX_Books_Title ON Books(Title); " +
                        "CREATE INDEX IF NOT EXISTS IX_Books_ISBN ON Books(ISBN); " +
                        "CREATE INDEX IF NOT EXISTS IX_Borrowing_UserId ON BorrowingRecords(UserId); " +
                        "CREATE INDEX IF NOT EXISTS IX_Borrowing_BookId ON BorrowingRecords(BookId); " +
                        "CREATE INDEX IF NOT EXISTS IX_Borrowing_Status ON BorrowingRecords(Status);";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // 种子数据:只有 Users 表是空的时候才插,免得每次都重复插
        public static void SeedData()
        {
            using (var conn = CreateConnection())
            {
                // 先看看有没有用户,有的话就跳过
                int userCount = conn.ExecuteScalar<int>("SELECT COUNT(*) FROM Users");
                if (userCount > 0)
                {
                    return;
                }

                // 默认管理员 admin / admin123(明文存的)
                conn.Execute(
                    "INSERT INTO Users (Username, PasswordHash, RealName, Role, Status, MaxBorrowCount, MaxBorrowDays) " +
                    "VALUES ('admin', 'admin123', '系统管理员', 'Admin', 'Active', 20, 60);");

                // 测试学生 student01 / 123456(明文)
                conn.Execute(
                    "INSERT INTO Users (Username, PasswordHash, RealName, Role, Status, StudentId, Phone, MaxBorrowCount, MaxBorrowDays) " +
                    "VALUES ('student01', '123456', '张三', 'Student', 'Active', '2024001', '13800000001', 5, 30);");

                // 几本测试书
                conn.Execute(
                    "INSERT INTO Books (ISBN, Title, Author, Publisher, CategoryName, Location, TotalCount, AvailableCount, Status) VALUES " +
                    "('978-7-111-69782-3', 'C# 高级编程', 'Christian Nagel', '清华大学出版社', '计算机科学', 'A-03-01', 5, 5, 'Active'), " +
                    "('978-7-115-54608-9', '算法导论', 'Thomas H. Cormen', '机械工业出版社', '计算机科学', 'A-03-02', 3, 3, 'Active');");
            }
        }
    }
}
