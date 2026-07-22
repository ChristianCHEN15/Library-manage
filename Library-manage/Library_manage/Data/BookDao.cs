using Dapper;
using Library_manage.Models;
using Microsoft.Data.Sqlite;

namespace Library_manage.Data
{
    // 图书表的增删改查,操作 Books 表
    public class BookDao
    {
        public Book? GetById(int id)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.QueryFirstOrDefault<Book>(
                    "SELECT Id, ISBN, Title, Author, Publisher, CategoryName, Location, TotalCount, AvailableCount, Status, CreatedAt FROM Books WHERE Id = @Id",
                    new
                    { Id = id 
                    });
            }
        }

        public List<Book> GetAll()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.Query<Book>(
                    "SELECT Id, ISBN, Title, Author, Publisher, CategoryName, Location, TotalCount, AvailableCount, Status, CreatedAt FROM Books WHERE Status = 'Active' ORDER BY Id").AsList();
            }
        }

        // 搜索:书名、作者、ISBN 任一匹配
        public List<Book> Search(string keyword)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                string like = "%" + keyword + "%";
                return conn.Query<Book>(
                    "SELECT Id, ISBN, Title, Author, Publisher, CategoryName, Location, TotalCount, AvailableCount, Status, CreatedAt " +
                    "FROM Books " +
                    "WHERE Status = 'Active' AND (Title LIKE @Like OR Author LIKE @Like OR ISBN LIKE @Like) " +
                    "ORDER BY Id",
                    new
                    {
                        Like = like
                    }).AsList();
            }
        }

        public int Create(Book book)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.QuerySingle<int>(
                    "INSERT INTO Books (ISBN, Title, Author, Publisher, CategoryName, Location, TotalCount, AvailableCount, Status) " +
                    "VALUES (@ISBN, @Title, @Author, @Publisher, @CategoryName, @Location, @TotalCount, @AvailableCount, @Status); " +
                    "SELECT last_insert_rowid();",
                    new
                    {
                        book.ISBN,
                        book.Title,
                        book.Author,
                        Publisher = book.Publisher,
                        CategoryName = book.CategoryName,
                        Location = book.Location,
                        book.TotalCount,
                        book.AvailableCount,
                        Status = book.Status.ToString()   // 枚举按字符串存,跟建表、查询里的写法对上
                    });
            }
        }

        public bool Update(Book book)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                int affected = conn.Execute(
                    "UPDATE Books SET ISBN = @ISBN, Title = @Title, Author = @Author, Publisher = @Publisher, " +
                    "CategoryName = @CategoryName, Location = @Location, TotalCount = @TotalCount, AvailableCount = @AvailableCount, Status = @Status " +
                    "WHERE Id = @Id",
                    new
                    {
                        book.Id,
                        book.ISBN,
                        book.Title,
                        book.Author,
                        Publisher = book.Publisher,
                        CategoryName = book.CategoryName,
                        Location = book.Location,
                        book.TotalCount,
                        book.AvailableCount,
                        Status = book.Status.ToString()
                    });
                return affected > 0;
            }
        }

        // 软删除:只是把 Status 改成 Removed,记录还留着
        // 能不能删这个判断不在这做,由 BookService 查有没有在借记录来决定
        public bool SoftDelete(int id)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                int affected = conn.Execute(
                    "UPDATE Books SET Status = 'Removed' WHERE Id = @Id",
                    new
                    {
                        Id = id
                    });
                return affected > 0;
            }
        }

        // 借书的时候库存减一。带了 AvailableCount > 0 这个条件,所以不会扣成负数
        // 事务里调的话就传 conn 和 tx 进来
        public int DecrementAvailable(int id, SqliteConnection? txConn = null, SqliteTransaction? tx = null)
        {
            if (txConn != null && tx != null)
            {
                return txConn.Execute(
                    "UPDATE Books SET AvailableCount = AvailableCount - 1 WHERE Id = @Id AND AvailableCount > 0",
                    new
                    {
                        Id = id
                    }, tx);
            }
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.Execute(
                    "UPDATE Books SET AvailableCount = AvailableCount - 1 WHERE Id = @Id AND AvailableCount > 0",
                    new
                    {
                        Id = id
                    });
            }
        }

        // 还书的时候库存加一
        public int IncrementAvailable(int id, SqliteConnection? txConn = null, SqliteTransaction? tx = null)
        {
            if (txConn != null && tx != null)
            {
                return txConn.Execute(
                    "UPDATE Books SET AvailableCount = AvailableCount + 1 WHERE Id = @Id",
                    new
                    {
                        Id = id
                    }, tx);
            }
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.Execute(
                    "UPDATE Books SET AvailableCount = AvailableCount + 1 WHERE Id = @Id",
                    new
                    {
                        Id = id
                    });
            }
        }

        public int CountBooks()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.ExecuteScalar<int>("SELECT COUNT(*) FROM Books WHERE Status = 'Active'");
            }
        }

        public int CountAvailable()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.ExecuteScalar<int>("SELECT COALESCE(SUM(AvailableCount), 0) FROM Books WHERE Status = 'Active'");
            }
        }
    }
}
