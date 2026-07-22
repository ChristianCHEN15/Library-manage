using System.Windows;
using Library_manage.ViewModels;

namespace Library_manage
{
    // 登录窗口,绑的是 LoginViewModel
    // 登录成功事件触发后:关掉登录窗,打开主窗
    public partial class LoginWindow : Window
    {
        private readonly LoginViewModel _vm;

        public LoginWindow()
        {
            _vm = new LoginViewModel(App.Auth);
            DataContext = _vm;
            InitializeComponent();

            _vm.LoginSucceeded += OnLoginSucceeded;
        }

        private void OnLoginSucceeded(Models.User user)
        {
            MainWindow main = new MainWindow();
            main.Show();
            this.Close();
        }
    }
}
