using Dapper;
using Library_manage.Exceptions;
using Library_manage.Models;
using Microsoft.Data.Sqlite;

namespace Library_manage.Data
{
    // 借阅记录的增删改查,还有借书那一整套事务逻辑
    
    public class BorrowingDao
    {
        public BorrowingRecord? GetById(int id)

        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.QueryFirstOrDefault<BorrowingRecord>(
                    "SELECT Id, UserId, BookId, BorrowDate, DueDate, ReturnDate, RenewCount, Status FROM BorrowingRecords WHERE Id = @Id",
                    new
                    {
                        Id = id
                    });
            }
        }

        // 某个用户的借阅记录(我的借阅那个页面用)
        public List<BorrowingRecord> GetByUser(int userId)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.Query<BorrowingRecord>(
                    "SELECT Id, UserId, BookId, BorrowDate, DueDate, ReturnDate, RenewCount, Status FROM BorrowingRecords WHERE UserId = @UserId ORDER BY Id DESC",
                    new
                    {
                        UserId = userId
                    }).AsList();
            }
        }

        // 全馆的借阅记录,管理员看。可以按状态筛一下
        public List<BorrowingRecord> GetAll(string? statusFilter = null)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                if (string.IsNullOrEmpty(statusFilter))
                {
                    return conn.Query<BorrowingRecord>(
                        "SELECT Id, UserId, BookId, BorrowDate, DueDate, ReturnDate, RenewCount, Status FROM BorrowingRecords ORDER BY Id DESC").AsList();
                }
                return conn.Query<BorrowingRecord>(
                    "SELECT Id, UserId, BookId, BorrowDate, DueDate, ReturnDate, RenewCount, Status FROM BorrowingRecords WHERE Status = @Status ORDER BY Id DESC",
                    new
                    {
                        Status = statusFilter
                    }).AsList();
            }
        }

        // 逾期的列表
        public List<BorrowingRecord> GetOverdue()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.Query<BorrowingRecord>(
                    "SELECT Id, UserId, BookId, BorrowDate, DueDate, ReturnDate, RenewCount, Status " +
                    "FROM BorrowingRecords " +
                    "WHERE Status = 'Borrowed' AND datetime(DueDate) < datetime('now') " +
                    "ORDER BY DueDate").AsList();
            }
        }

        // 借书。所有检查和扣库存都放在同一个事务里一起做
        // 检查不过就抛 BusinessRuleException,外面会显示给用户看
        public int CreateBorrowing(int userId, int bookId)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        // 第1步:看账号是不是正常的(在事务里查,避免查完到用之间被人改了)
                        string? status = conn.ExecuteScalar<string>(
                            "SELECT Status FROM Users WHERE Id = @UserId",
                            new
                             {
                                UserId = userId
                             }, tx);
                        if (status == null) 
                        throw new BusinessRuleException("用户不存在");
                        if (status != "Active") 
                        throw new BusinessRuleException("账户已停用,无法借书");

                        // 读这个用户的额度(借几本、借几天)
                        int maxBorrowCount = conn.ExecuteScalar<int>(
                            "SELECT MaxBorrowCount FROM Users WHERE Id = @UserId",
                            new 
                            { 
                                UserId = userId 
                            }, tx);
                        int maxBorrowDays = conn.ExecuteScalar<int>(
                            "SELECT MaxBorrowDays FROM Users WHERE Id = @UserId",
                            new 
                            { 
                                UserId = userId 
                            }, tx);

                        // 第2步:看借没借满(在事务里数一下,防止两个人同时借超了)
                        int currentBorrowCount = conn.ExecuteScalar<int>(
                            "SELECT COUNT(*) FROM BorrowingRecords WHERE UserId = @UserId AND Status = 'Borrowed'",
                            new 
                            { 
                                UserId = userId 
                            }, tx);
                        if (currentBorrowCount >= maxBorrowCount)
                        {
                            throw new BusinessRuleException("已达借阅上限(" + maxBorrowCount + "本)");
                        }

                        // 第3步:有没有逾期没还的
                        bool hasOverdue = conn.ExecuteScalar<bool>(
                            "SELECT EXISTS(SELECT 1 FROM BorrowingRecords WHERE UserId = @UserId AND Status = 'Borrowed' AND datetime(DueDate) < datetime('now'))",
                            new 
                            { 
                                UserId = userId 
                            }, tx);
                        if (hasOverdue) 
                        throw new BusinessRuleException("有逾期未还图书,请先归还");

                        // 第4步:扣库存(带了 AvailableCount > 0 的条件,如果库存是0就一行都改不了)
                        int affected = conn.Execute(
                            "UPDATE Books SET AvailableCount = AvailableCount - 1 WHERE Id = @BookId AND AvailableCount > 0",
                            new
                            { 
                                BookId = bookId 
                            }, tx);
                        if (affected == 0) 
                        throw new BusinessRuleException("库存不足");

                        // 插一条借阅记录。应还日期 = 今天 + 借阅天数
                        DateTime borrowDate = DateTime.Now;
                        DateTime dueDate = borrowDate.AddDays(maxBorrowDays);
                        int id = conn.QuerySingle<int>(
                            "INSERT INTO BorrowingRecords (UserId, BookId, BorrowDate, DueDate, Status) " +
                            "VALUES (@UserId, @BookId, @BorrowDate, @DueDate, 'Borrowed'); " +
                            "SELECT last_insert_rowid();",
                            new 
                            { 
                                UserId = userId, BookId = bookId, BorrowDate = borrowDate, DueDate = dueDate
                            }, tx);

                        tx.Commit();
                        return id;
                    }
                    catch
                    {
                        // 出错了就回滚,前面扣的库存、插的记录都撤销
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        // 还书:把状态改成已还、写上归还日期、库存加回去。也用事务
        public bool Return(int borrowId)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var record = conn.QueryFirstOrDefault<BorrowingRecord>(
                            "SELECT Id, UserId, BookId, BorrowDate, DueDate, ReturnDate, RenewCount, Status FROM BorrowingRecords WHERE Id = @Id",
                            new 
                            { 
                                Id = borrowId 
                            }, tx);
                        if (record == null) 
                        throw new BusinessRuleException("借阅记录不存在");
                        if (record.Status != BorrowStatus.Borrowed) 
                        throw new BusinessRuleException("该记录已归还");

                        conn.Execute(
                            "UPDATE BorrowingRecords SET ReturnDate = @Now, Status = 'Returned' WHERE Id = @Id",
                            new
                             {
                                 Now = DateTime.Now, Id = borrowId 
                             }, tx);
                        conn.Execute(
                            "UPDATE Books SET AvailableCount = AvailableCount + 1 WHERE Id = @BookId",
                            new
                            {
                                BookId = record.BookId
                            }, tx);

                        tx.Commit();
                        return true;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        // 续借:没续满2次、而且没逾期才能续。应还日期往后加借阅天数
        public bool Renew(int borrowId)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var record = conn.QueryFirstOrDefault<BorrowingRecord>(
                            "SELECT Id, UserId, BookId, BorrowDate, DueDate, ReturnDate, RenewCount, Status FROM BorrowingRecords WHERE Id = @Id",
                            new
                            { 
                                Id = borrowId 
                            }, tx);
                        if (record == null) throw new BusinessRuleException("借阅记录不存在");
                        if (record.Status != BorrowStatus.Borrowed) throw new BusinessRuleException("该记录已归还");

                        // 在事务里重新查一遍是不是逾期了
                        bool overdue = conn.ExecuteScalar<bool>(
                            "SELECT EXISTS(SELECT 1 FROM BorrowingRecords WHERE Id = @Id AND datetime(DueDate) < datetime('now'))",
                            new 
                            {
                                Id = borrowId
                            }, tx);
                        if (overdue) throw new BusinessRuleException("已逾期,请先归还");

                        if (record.RenewCount >= 2)
                        {
                            throw new BusinessRuleException("已达最大续借次数(2次)");
                        }

                        int maxBorrowDays = conn.ExecuteScalar<int>(
                            "SELECT MaxBorrowDays FROM Users WHERE Id = @UserId",
                            new
                            { 
                                UserId = record.UserId 
                            }, tx);

                        conn.Execute(
                            "UPDATE BorrowingRecords SET DueDate = @NewDueDate, RenewCount = RenewCount + 1 WHERE Id = @Id",
                            new 
                            { 
                                NewDueDate = record.DueDate.AddDays(maxBorrowDays), Id = borrowId 
                            }, tx);

                        tx.Commit();
                        return true;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        // 管理员标记成丢失
        public bool MarkLost(int borrowId)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                int affected = conn.Execute(
                    "UPDATE BorrowingRecords SET Status = 'Lost' WHERE Id = @Id AND Status = 'Borrowed'",
                    new
                    {
                        Id = borrowId
                    });
                return affected > 0;
            }
        }

        // 管理员删记录,只能删已经还了或者丢失的,免得把还在借的删了导致库存对不上
        public bool Delete(int borrowId)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                int affected = conn.Execute(
                    "DELETE FROM BorrowingRecords WHERE Id = @Id AND Status IN ('Returned', 'Lost')",
                    new
                    {
                        Id = borrowId
                    });
                return affected > 0;
            }
        }

        public int CountActiveBorrowing()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.ExecuteScalar<int>("SELECT COUNT(*) FROM BorrowingRecords WHERE Status = 'Borrowed'");
            }
        }

        public int CountOverdue()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.ExecuteScalar<int>(
                    "SELECT COUNT(*) FROM BorrowingRecords WHERE Status = 'Borrowed' AND datetime(DueDate) < datetime('now')");
            }
        }

        // 今天借出去几本
        public int CountTodayBorrows()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.ExecuteScalar<int>(
                    "SELECT COUNT(*) FROM BorrowingRecords WHERE date(BorrowDate) = date('now')");
            }
        }

        public int CountTodayReturns()
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.ExecuteScalar<int>(
                    "SELECT COUNT(*) FROM BorrowingRecords WHERE date(ReturnDate) = date('now')");
            }
        }

        // 这本书有没有还在借的记录,BookService 软删除前要查这个
        public bool HasActiveBorrowing(int bookId)
        {
            using (var conn = DatabaseHelper.CreateConnection())
            {
                return conn.ExecuteScalar<bool>(
                    "SELECT EXISTS(SELECT 1 FROM BorrowingRecords WHERE BookId = @BookId AND Status = 'Borrowed')",
                    new
                    {
                        BookId = bookId
                    });
            }
        }
    }
}
