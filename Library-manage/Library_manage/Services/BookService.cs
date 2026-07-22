using Library_manage.Data;
using Library_manage.Exceptions;
using Library_manage.Models;

namespace Library_manage.Services
{
    // 图书相关的业务规则。只有"软删除"这种需要跨表查的才放这里,
    // 普通的增改直接在 BookViewModel 里调 BookDao 就行了
    public class BookService
    {
        private readonly BookDao _bookDao;
        private readonly BorrowingDao _borrowingDao;

        public BookService(BookDao? bookDao = null, BorrowingDao? borrowingDao = null)
        {
            if (bookDao != null)
            {
                _bookDao = bookDao;
            }
            else
            {
                _bookDao = new BookDao();
            }

            if (borrowingDao != null)
            {
                _borrowingDao = borrowingDao;
            }
            else
            {
                _borrowingDao = new BorrowingDao();
            }
        }

        // 软删除图书:先查这本书有没有人还没还,有的话就不让删
        // 因为强行删了会导致借阅历史和库存对不上
        public bool SoftDelete(int bookId)
        {
            if (_borrowingDao.HasActiveBorrowing(bookId))
            {
                throw new BusinessRuleException("该图书有未归还的借阅记录,无法删除");
            }

            return _bookDao.SoftDelete(bookId);
        }
    }
}
