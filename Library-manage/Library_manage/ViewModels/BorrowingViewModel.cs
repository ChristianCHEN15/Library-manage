using Library_manage.Data;
using Library_manage.Mvvm;
using Library_manage.Models;
using Library_manage.Services;

namespace Library_manage.ViewModels
{
    // 借阅列表,还有借书、还书、续借这些操作
    // 借书时候的那些检查都在 BorrowingDao.CreateBorrowing 里,这里只是调一下、把错误显示出来
    // 学生看自己的,管理员看全馆的
    public class BorrowingViewModel : ViewModelBase
    {
        private readonly BorrowingDao _borrowDao = new BorrowingDao();
        private readonly BookDao _bookDao = new BookDao();
        private readonly AuthService _auth;

        // 管理员=显示"代借用户ID"，学生隐藏,默认借给自己
        public System.Windows.Visibility IsAdminVisibility
        {
            get
            {
                if (_auth.IsAdmin)
                {
                    return System.Windows.Visibility.Visible;
                }
                return System.Windows.Visibility.Collapsed;
            }
        }

        private List<BorrowingRecord> _records = new List<BorrowingRecord>();
        public List<BorrowingRecord> Records
        {
            get { return _records; }
            private set { Set(ref _records, value); }
        }

        private BorrowingRecord? _selectedRecord;
        public BorrowingRecord? SelectedRecord
        {
            get { return _selectedRecord; }
            set { Set(ref _selectedRecord, value); }
        }

        // 借书表单:选哪本书、借给谁(管理员代借的时候选用户,学生就是自己)
        private int _borrowBookId;
        public int BorrowBookId
        {
            get { return _borrowBookId; }
            set { Set(ref _borrowBookId, value); }
        }
        private int _borrowUserId;
        public int BorrowUserId
        {
            get { return _borrowUserId; }
            set { Set(ref _borrowUserId, value); }
        }

        public RelayCommand RefreshCommand
        {
            get;
        }
        public RelayCommand BorrowCommand
        {
            get;
        }
        public RelayCommand ReturnCommand
        {
            get;
        }
        public RelayCommand RenewCommand
        {
            get;
        }
        public RelayCommand DeleteCommand
        {
            get;
        }   // 管理员删记录

        public BorrowingViewModel(AuthService auth)
        {
            _auth = auth;
            RefreshCommand = new RelayCommand(Refresh, () => !IsBusy);
            BorrowCommand = new RelayCommand(Borrow, () => !IsBusy);
            ReturnCommand = new RelayCommand(Return, () => !IsBusy);
            RenewCommand = new RelayCommand(Renew, () => !IsBusy);
            DeleteCommand = new RelayCommand(Delete, () => !IsBusy);

            // 默认借书人是当前登录的人(学生自己借自己)
            if (_auth.Current != null)
            {
                _borrowUserId = _auth.Current.Id;
            }
        }

        internal async void Refresh()
        {
            await RunAsync(() =>
            {
                if (_auth.IsAdmin)
                {
                    Records = _borrowDao.GetAll();
                }
                else
                {
                    int uid = 0;
                    if (_auth.Current != null) uid = _auth.Current.Id;
                    Records = _borrowDao.GetByUser(uid);
                }
            });
        }

        private async void Borrow()
        {
            if (BorrowBookId <= 0)
            {
                ErrorMessage = "请选择要借的图书";
                return;
            }
            int userId;
            if (_auth.IsAdmin)
            {
                userId = BorrowUserId;
            }
            else
            {
                userId = (_auth.Current != null) ? _auth.Current.Id : 0;
            }
            if (userId <= 0)
            {
                ErrorMessage = "请选择借书用户";
                return;
            }

            await RunAsync(() =>
            {
                _borrowDao.CreateBorrowing(userId, BorrowBookId);   // 检查都在这个方法里
                SuccessMessage = "借阅成功";
                if (_auth.IsAdmin)
                {
                    Records = _borrowDao.GetAll();
                }
                else
                {
                    Records = _borrowDao.GetByUser(userId);
                }
            });
        }

        private async void Return()
        {
            if (SelectedRecord == null)
            {
                ErrorMessage = "请选择要归还的记录";
                return;
            }
            await RunAsync(() =>
            {
                _borrowDao.Return(SelectedRecord.Id);
                SuccessMessage = "归还成功";
                Refresh();
            });
        }

        private async void Renew()
        {
            if (SelectedRecord == null)
            {
                ErrorMessage = "请选择要续借的记录";
                return;
            }
            await RunAsync(() =>
            {
                _borrowDao.Renew(SelectedRecord.Id);
                SuccessMessage = "续借成功";
                Refresh();
            });
        }

        private async void Delete()
        {
            if (!_auth.IsAdmin)
            {
                ErrorMessage = "仅管理员可删除借阅记录";
                return;
            }
            if (SelectedRecord == null)
            {
                ErrorMessage = "请选择要删除的记录";
                return;
            }
            await RunAsync(() =>
            {
                _borrowDao.Delete(SelectedRecord.Id);   // 只能删已归还或丢失的
                SuccessMessage = "已删除";
                Refresh();
            });
        }
    }
}
