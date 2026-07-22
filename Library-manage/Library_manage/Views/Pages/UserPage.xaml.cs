using System.Windows.Controls;
using Library_manage.ViewModels;

namespace Library_manage.Views.Pages
{
    // UserPage.xaml 对应的后台代码,DataContext 指向 UserViewModel
    public partial class UserPage : Page
    {
        private readonly UserViewModel _vm;

        public UserPage()
        {
            _vm = new UserViewModel(App.Auth);
            DataContext = _vm;
            InitializeComponent();
            _vm.Search();
        }
    }
}
