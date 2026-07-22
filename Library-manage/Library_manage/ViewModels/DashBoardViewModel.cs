using Library_manage.Data;
using Library_manage.Models;
using Library_manage.Mvvm;
using Library_manage.Services;

namespace Library_manage.ViewModels
{
    // 仪表盘的统计。学生看自己的(当前借了几本、有没有逾期),管理员看全馆的
    public class DashBoardViewModel : ViewModelBase
    {
        private readonly BookDao _bookDao = new BookDao();
        private readonly UserDao _userDao = new UserDao();
        private readonly BorrowingDao _borrowDao = new BorrowingDao();
        private readonly AuthService _auth;

        private int _totalBooks;
        public int TotalBooks
        {
            get { return _totalBooks; }
            set { Set(ref _totalBooks, value); }
        }

        private int _totalReaders;
        public int TotalReaders
        {
            get { return _totalReaders; }
            set { Set(ref _totalReaders, value); }
        }

        private int _currentBorrows;
        public int CurrentBorrows
        {
            get { return _currentBorrows; }
            set { Set(ref _currentBorrows, value); }
        }

        private int _overdueCount;
        public int OverdueCount
        {
            get { return _overdueCount; }
            set { Set(ref _overdueCount, value); }
        }

        private int _todayBorrows;
        public int TodayBorrows
        {
            get { return _todayBorrows; }
            set { Set(ref _todayBorrows, value); }
        }

        private int _todayReturns;
        public int TodayReturns
        {
            get { return _todayReturns; }
            set { Set(ref _todayReturns, value); }
        }

        public RelayCommand RefreshCommand
        { get; }

        public DashBoardViewModel(AuthService auth)
        {
            _auth = auth;
            RefreshCommand = new RelayCommand(Load, () => !IsBusy);
        }

        public async void Load()
        {
            await RunAsync(() =>
            {
                if (_auth.IsAdmin)
                {
                    // 管理员看全馆
                    TotalBooks = _bookDao.CountBooks();
                    TotalReaders = _userDao.GetAll().Count;
                    CurrentBorrows = _borrowDao.CountActiveBorrowing();
                    OverdueCount = _borrowDao.CountOverdue();
                    TodayBorrows = _borrowDao.CountTodayBorrows();
                    TodayReturns = _borrowDao.CountTodayReturns();
                }
                else
                {
                    // 学生只看自己的
                    int uid = 0;
                    if (_auth.Current != null)
                    {
                        uid = _auth.Current.Id;
                    }
                    else
                    {
                        uid = 0;
                    }
                    //int uid = (_auth.Current != null) ? _auth.Current.Id : 0;
                    TotalBooks = _bookDao.CountBooks();
                    TotalReaders = 0;   // 学生看不到全馆读者数
                    var mine = _borrowDao.GetByUser(uid);
                    //CurrentBorrows = mine.FindAll(r => r.Status == BorrowStatus.Borrowed).Count
                    foreach (var book in mine)
                    {
                        if (book.Status == BorrowStatus.Borrowed)
                        {
                            CurrentBorrows++;
                        }
                    }
                    foreach (var book in mine)
                    {
                        if(book.IsOverdue)
                        {
                            OverdueCount++;
                        }
                    }
                   // OverdueCount = mine.FindAll(r => r.IsOverdue).Count;
                    TodayBorrows = 0;
                    TodayReturns = 0;
                }
            });
        }
    }
}
