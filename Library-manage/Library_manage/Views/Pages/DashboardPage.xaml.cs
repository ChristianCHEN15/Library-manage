using System.Windows.Controls;
using Library_manage.ViewModels;

namespace Library_manage.Views.Pages
{
    // DashboardPage.xaml 对应的后台代码,DataContext 指向 DashBoardViewModel
    public partial class DashboardPage : Page
    {
        private readonly DashBoardViewModel _vm;

        public DashboardPage()
        {
            _vm = new DashBoardViewModel(App.Auth);
            DataContext = _vm;
            InitializeComponent();
            _vm.Load();
        }
    }
}
