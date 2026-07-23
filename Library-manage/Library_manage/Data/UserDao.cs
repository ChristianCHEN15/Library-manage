using Dapper;
using Library_manage.Models;
using Microsoft.Data.Sqlite;

namespace Library_manage.Data
{
    // 用户表的增删改查,操作 Users 表
    // 所有查询都用了参数化(@Id 这种),可以防 SQL 注入
    // 注意参数名要跟 SQL 里的占位符对上:@Id 对应 new { Id = ... }
    public class UserDao
    {
        public User? GetById(int id)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.QueryFirstOrDefault<User>(
                    "SELECT Id, Username, PasswordHash, RealName, Role, Status, StudentId, Phone, Email, MaxBorrowCount, MaxBorrowDays, CreatedAt FROM Users WHERE Id = @Id",
                    new
                    {
                        Id = id
                    });
            }
        }

        public User? GetByUsername(string username)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.QueryFirstOrDefault<User>(
                    "SELECT Id, Username, PasswordHash, RealName, Role, Status, StudentId, Phone, Email, MaxBorrowCount, MaxBorrowDays, CreatedAt FROM Users WHERE Username = @Username",
                    new
                    {
                        Username = username
                    });
            }
        }

        public List<User> GetAll()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.Query<User>(
                    "SELECT Id, Username, PasswordHash, RealName, Role, Status, StudentId, Phone, Email, MaxBorrowCount, MaxBorrowDays, CreatedAt FROM Users ORDER BY Id").AsList();
            }
        }

        // 按姓名或学号搜,管理员的读者列表用
        public List<User> Search(string keyword)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                string like = "%" + keyword + "%";
                return conn.Query<User>(
                    "SELECT Id, Username, PasswordHash, RealName, Role, Status, StudentId, Phone, Email, MaxBorrowCount, MaxBorrowDays, CreatedAt " +
                    "FROM Users " +
                    "WHERE RealName LIKE @Like OR StudentId LIKE @Like OR Username LIKE @Like " +
                    "ORDER BY Id",
                    new
                    {
                        Like = like
                    }).AsList();
            }
        }

        public int Create(User user)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.QuerySingle<int>(
                    "INSERT INTO Users (Username, PasswordHash, RealName, Role, Status, StudentId, Phone, Email, MaxBorrowCount, MaxBorrowDays) " +
                    "VALUES (@Username, @PasswordHash, @RealName, @Role, @Status, @StudentId, @Phone, @Email, @MaxBorrowCount, @MaxBorrowDays); " +
                    "SELECT last_insert_rowid();",
                    new
                    {
                        user.Username,
                        user.PasswordHash,
                        user.RealName,
                        Role = user.Role.ToString(),   // 枚举按字符串存,跟建表、查询对上
                        Status = user.Status.ToString(),
                        user.StudentId,
                        user.Phone,
                        user.Email,
                        user.MaxBorrowCount,
                        user.MaxBorrowDays
                    });
            }
        }

        public bool Update(User user)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                int affected = conn.Execute(
                    "UPDATE Users SET RealName = @RealName, Phone = @Phone, Email = @Email, " +
                    "MaxBorrowCount = @MaxBorrowCount, MaxBorrowDays = @MaxBorrowDays, Status = @Status " +
                    "WHERE Id = @Id",
                    new
                    {
                        user.Id,
                        user.RealName,
                        user.Phone,
                        user.Email,
                        user.MaxBorrowCount,
                        user.MaxBorrowDays,
                        Status = user.Status.ToString()
                    });
                return affected > 0;
            }
        }

        public bool UpdatePassword(int id, string passwordHash)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                int affected = conn.Execute(
                    "UPDATE Users SET PasswordHash = @PasswordHash WHERE Id = @Id",
                    new
                    {
                        Id = id,
                        PasswordHash = passwordHash
                    });
                return affected > 0;
            }
        }

        public bool UpdateStatus(int id, UserStatus status)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                int affected = conn.Execute(
                    "UPDATE Users SET Status = @Status WHERE Id = @Id",
                    new
                    {
                        Id = id,
                        Status = status.ToString()
                    });
                return affected > 0;
            }
        }

        // 当前在借几本,借书的时候要拿这个跟额度比
        public int CountActiveBorrowing(int userId)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.ExecuteScalar<int>(
                    "SELECT COUNT(*) FROM BorrowingRecords WHERE UserId = @UserId AND Status = 'Borrowed'",
                    new
                    {
                        UserId = userId
                    });
            }
        }

        // 有没有逾期没还的,借书前要检查。可以传一个事务连接进来复用
        public bool HasOverdue(int userId, SqliteConnection? txConn = null)
        {
            SqliteConnection conn;
            bool needDispose = false;
            if (txConn != null)
            {
                conn = txConn;
            }
            else
            {
                conn = DatabaseHelper.CreateConnection();
                needDispose = true;
            }
            try
            {
                return conn.ExecuteScalar<bool>(
                    "SELECT EXISTS(SELECT 1 FROM BorrowingRecords WHERE UserId = @UserId AND Status = 'Borrowed' AND datetime(DueDate) < datetime('now'))",
                    new
                    {
                        UserId = userId
                    });
            }
            finally
            {
                if (needDispose)
                {
                    conn.Dispose();
                }
            }
        }
    }
}
