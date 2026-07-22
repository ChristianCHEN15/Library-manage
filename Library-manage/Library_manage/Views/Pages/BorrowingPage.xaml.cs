using System.Windows.Controls;
using Library_manage.ViewModels;

namespace Library_manage.Views.Pages
{
    // BorrowingPage.xaml 对应的后台代码,DataContext 指向 BorrowingViewModel
    public partial class BorrowingPage : Page
    {
        private readonly BorrowingViewModel _vm;

        public BorrowingPage()
        {
            _vm = new BorrowingViewModel(App.Auth);
            DataContext = _vm;
            InitializeComponent();
            _vm.Refresh();
        }
    }
}
