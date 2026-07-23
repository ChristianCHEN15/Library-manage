using System.Windows.Controls;
using Library_manage.Models;
using Library_manage.ViewModels;

namespace Library_manage.Views.Pages
{
    // BookPage.xaml 对应的后台代码,DataContext 指向 BookViewModel
    public partial class BookPage : Page
    {
        private readonly BookViewModel _vm;

        public BookPage()
        {
            _vm = new BookViewModel();
            DataContext = _vm;
            InitializeComponent();
            _vm.LoadAll();
        }
    }
}
