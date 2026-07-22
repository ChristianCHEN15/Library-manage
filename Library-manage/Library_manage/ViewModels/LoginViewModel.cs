using Library_manage.Mvvm;
using Library_manage.Models;
using Library_manage.Services;

namespace Library_manage.ViewModels
{
    // 登录页。登录成功了就发个事件通知 View 把窗口换过去
    // 数据库的调用用 RunAsync 扔到后台,LoginSucceeded 在 await 之后触发,
    // 这时候已经回到 UI 线程了,View 在这里开新窗口才不会崩
    public class LoginViewModel : ViewModelBase
    {
        private readonly AuthService _auth;

        private string _username = string.Empty;
        public string Username 
        { 
            get { return _username; } 
            set { Set(ref _username, value); }
        }

        private string _password = string.Empty;
        public string Password 
        {
            get { return _password; }
            set { Set(ref _password, value); }
        }

        public RelayCommand LoginCommand 
        { 
            get;
        }

        // 登录成功了告诉 View:关登录窗、开主窗
        public event Action<User>? LoginSucceeded;

        public LoginViewModel(AuthService auth)
        {
            _auth = auth;
            LoginCommand = new RelayCommand(Login, () => !IsBusy);
        }

        private async void Login()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "请输入用户名和密码";
                return;
            }

            User? user = null;
            await RunAsync(() =>
            {
                user = _auth.Login(Username, Password);
                if (user == null)
                {
                    ErrorMessage = "用户名或密码错误";
                }
            });

            // 回到 UI 线程之后再触发事件
            if (user != null)
            {
                if (LoginSucceeded != null)
                {
                    LoginSucceeded(user);
                }
            }
        }
    }
}
