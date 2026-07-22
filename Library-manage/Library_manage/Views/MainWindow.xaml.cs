using System.Windows;
using System.Windows.Controls;
using Library_manage.ViewModels;
using Library_manage.Views.Pages;

namespace Library_manage
{
    // 主窗口:左边菜单,右边 Frame 显示内容
    // 订阅了 MainViewModel 的导航事件,事件一触发就调 Frame.Navigate 切页面
    // 还订阅了登出事件,登出就关主窗、重新开登录窗
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm;

        public MainWindow()
        {
            _vm = new MainViewModel(App.Auth);
            DataContext = _vm;
            InitializeComponent();

            _vm.NavigateRequested += OnNavigate;
            _vm.LogoutRequested += OnLogout;

            // 一进来默认显示仪表盘
            OnNavigate("dashboard");
        }

        private void OnNavigate(string page)
        {
            // 根据传过来的名字,决定 Frame 里显示哪个页面
            Page target;
            if (page == "books")
            {
                target = new BookPage();
            }
            else if (page == "borrowings")
            {
                target = new BorrowingPage();
            }
            else if (page == "users")
            {
                target = new UserPage();
            }
            else
            {
                target = new DashboardPage();
            }
            MainFrame.Navigate(target);
        }

        private void OnLogout()
        {
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }
    }
}
