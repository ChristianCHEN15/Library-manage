using Library_manage.Mvvm;
using Library_manage.Services;

namespace Library_manage.ViewModels
{
    // 主窗口的 ViewModel:侧边菜单导航、显示当前用户、登出
    // 导航是 VM 发事件,View 订阅了之后调 Frame.Navigate 去切页面
    public class MainViewModel : ViewModelBase
    {
        private readonly AuthService _auth;
        public string CurrentUserName
        {
            get
            {

                return _auth.CurrentUserName;
            }
        }
        public bool IsAdmin
        {
            get
            {
                return _auth.IsAdmin;
            }
        }
        public bool IsStudent
        {
            get
            {
                return _auth.IsStudent;
            }
        }

        private string _currentPage = "dashboard";
        // 当前是哪个页面:dashboard / books / borrowings / users
        public string CurrentPage
        {
            get
            {
                return _currentPage;
            }
            set
            {
                Set(ref _currentPage, value);
            }
        }

        public RelayCommand NavigateCommand
        {
            get;
        }
        public RelayCommand LogoutCommand
        {
            get;
        }

        // 导航请求事件:View 订阅后调 Frame.Navigate
        public event Action<string>? NavigateRequested;
        // 登出请求事件:View 订阅后关主窗、重新开登录窗
        public event Action? LogoutRequested;

        public MainViewModel(AuthService auth)
        {
            _auth = auth;
            NavigateCommand = new RelayCommand(p => Navigate((string)(p ?? "dashboard")));
            LogoutCommand = new RelayCommand(Logout);
        }

        private void Navigate(string page)
        {
            CurrentPage = page;
            if (NavigateRequested != null)
            {
                NavigateRequested(page);
            }
        }

        private void Logout()
        {
            _auth.Logout();
            if (LogoutRequested != null)
            {
                LogoutRequested();
            }
        }
    }
}
