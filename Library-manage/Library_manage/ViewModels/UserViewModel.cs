using Library_manage.Data;
using Library_manage.Mvvm;
using Library_manage.Models;
using Library_manage.Services;

namespace Library_manage.ViewModels
{
    // 读者管理,只有管理员能进。列表、新增、修改、停用启用、重置密码
    public class UserViewModel : ViewModelBase
    {
        private readonly UserDao _userDao = new UserDao();
        private readonly AuthService _auth;

        private List<User> _users = new List<User>();
        public List<User> Users
        {
            get { return _users; }
            private set { Set(ref _users, value); }
        }

        private string _keyword = string.Empty;
        public string Keyword
        {
            get { return _keyword; }
            set { Set(ref _keyword, value); }
        }

        private User? _selectedUser;
        public User? SelectedUser
        {
            get { return _selectedUser; }
            set { Set(ref _selectedUser, value); }
        }

        // 表单字段
        private string _editUsername = string.Empty;
        public string EditUsername
        {
            get { return _editUsername; }
            set { Set(ref _editUsername, value); }
        }
        private string _editPassword = string.Empty;
        public string EditPassword
        {
            get { return _editPassword; }
            set { Set(ref _editPassword, value); }
        }
        private string _editRealName = string.Empty;
        public string EditRealName
        {
            get { return _editRealName; }
            set { Set(ref _editRealName, value); }
        }
        private string _editStudentId = string.Empty;
        public string EditStudentId
        {
            get { return _editStudentId; }
            set { Set(ref _editStudentId, value); }
        }
        private string _editPhone = string.Empty;
        public string EditPhone
        {
            get { return _editPhone; }
            set { Set(ref _editPhone, value); }
        }
        private int _editMaxBorrowCount = 5;
        public int EditMaxBorrowCount
        {
            get { return _editMaxBorrowCount; }
            set { Set(ref _editMaxBorrowCount, value); }
        }
        private int _editMaxBorrowDays = 30;
        public int EditMaxBorrowDays
        {
            get { return _editMaxBorrowDays; }
            set { Set(ref _editMaxBorrowDays, value); }
        }

        public RelayCommand SearchCommand
        {
            get;
        }
        public RelayCommand SaveCommand
        {
            get;
        }
        public RelayCommand ToggleStatusCommand
        {
            get;
        }
        public RelayCommand ResetPasswordCommand
        {
            get;
        }

        public UserViewModel(AuthService auth)
        {
            _auth = auth;
            SearchCommand = new RelayCommand(Search, () => !IsBusy);
            SaveCommand = new RelayCommand(Save, () => !IsBusy);
            ToggleStatusCommand = new RelayCommand(ToggleStatus, () => !IsBusy);
            ResetPasswordCommand = new RelayCommand(ResetPassword, () => !IsBusy);
        }

        internal async void Search()
        {
            await RunAsync(() =>
            {
                if (string.IsNullOrWhiteSpace(Keyword))
                {
                    Users = _userDao.GetAll();
                }
                else
                {
                    Users = _userDao.Search(Keyword);
                }
            });
        }

        private async void Save()
        {
            if (string.IsNullOrWhiteSpace(EditUsername) || string.IsNullOrWhiteSpace(EditRealName))
            {
                ErrorMessage = "用户名和姓名必填";
                return;
            }
            await RunAsync(() =>
            {
                if (SelectedUser != null)
                {
                    // 编辑已有的
                    User u = SelectedUser;
                    u.RealName = EditRealName;
                    u.StudentId = string.IsNullOrWhiteSpace(EditStudentId) ? null : EditStudentId;
                    u.Phone = string.IsNullOrWhiteSpace(EditPhone) ? null : EditPhone;
                    u.MaxBorrowCount = EditMaxBorrowCount;
                    u.MaxBorrowDays = EditMaxBorrowDays;
                    _userDao.Update(u);
                    SuccessMessage = "修改成功";
                }
                else
                {
                    // 新增
                    if (string.IsNullOrWhiteSpace(EditPassword))
                    {
                        ErrorMessage = "新增用户须设密码";
                        return;
                    }
                    User u = new User();
                    u.Username = EditUsername;
                    u.PasswordHash = EditPassword;   // 明文
                    u.RealName = EditRealName;
                    u.Role = UserRole.Student;
                    u.Status = UserStatus.Active;
                    u.StudentId = string.IsNullOrWhiteSpace(EditStudentId) ? null : EditStudentId;
                    u.Phone = string.IsNullOrWhiteSpace(EditPhone) ? null : EditPhone;
                    u.MaxBorrowCount = EditMaxBorrowCount;
                    u.MaxBorrowDays = EditMaxBorrowDays;
                    _userDao.Create(u);
                    SuccessMessage = "新增成功";
                }
                Users = _userDao.GetAll();
            });
        }

        private async void ToggleStatus()
        {
            if (SelectedUser == null)
            {
                ErrorMessage = "请先选择读者";
                return;
            }
            await RunAsync(() =>
            {
                // 正常就停用,停用就启用
                UserStatus newStatus;
                if (SelectedUser.Status == UserStatus.Active)
                {
                    newStatus = UserStatus.Suspended;
                }
                else
                {
                    newStatus = UserStatus.Active;
                }
                _userDao.UpdateStatus(SelectedUser.Id, newStatus);
                SuccessMessage = (newStatus == UserStatus.Active) ? "已启用" : "已停用";
                Users = _userDao.GetAll();
            });
        }

        private async void ResetPassword()
        {
            if (SelectedUser == null)
            {
                ErrorMessage = "请先选择读者";
                return;
            }
            await RunAsync(() =>
            {
                _auth.ResetPassword(SelectedUser.Id);
                SuccessMessage = "密码已重置为 123456";
            });
        }
    }
}
