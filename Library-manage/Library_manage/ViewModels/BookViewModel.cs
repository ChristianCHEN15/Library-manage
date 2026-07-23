using Library_manage.Data;
using Library_manage.Mvvm;
using Library_manage.Models;
using Library_manage.Services;

namespace Library_manage.ViewModels
{
    // 图书的查询和管理。学生只能看,管理员能增删改
    // 删除走的是 BookService 的软删除(那边会查有没有在借记录)
    public class BookViewModel : ViewModelBase
    {
        private readonly BookDao _bookDao = new BookDao();
        private readonly BookService _bookService = new BookService();

        private List<Book> _books = new List<Book>();
        public List<Book> Books
        {
            get
            {
                return _books;
            }
            private set
            {
                Set(ref _books, value);
            }
        }

        private string _keyword = string.Empty;
        public string Keyword
        {
            get
            {
                return _keyword;
            }
            set
            {
                Set(ref _keyword, value);
            }
        }

        private Book? _selectedBook;
        public Book? SelectedBook
        {
            get
            {
                return _selectedBook;
            }
            set
            {
                if (Set(ref _selectedBook, value))
                {
                    // 在表格里点了一行,就把下面的表单填上这本书的信息,方便在它上面改
                    // 如果取消选中了(value 是 null),就把表单清空,回到"新增"那个状态
                    LoadSelectedIntoForm(value);
                }
            }
        }

        // 把选中的那本书填到编辑表单里(编辑模式),传 null 就清空(新增模式)
        private void LoadSelectedIntoForm(Book? book)
        {
            if (book == null)
            {
                EditIsbn = string.Empty;
                EditTitle = string.Empty;
                EditAuthor = string.Empty;
                EditPublisher = string.Empty;
                EditCategory = string.Empty;
                EditLocation = string.Empty;
                EditTotalCount = 0;
                EditAvailableCount = 0;
            }
            else
            {
                EditIsbn = book.ISBN ?? string.Empty;
                EditTitle = book.Title ?? string.Empty;
                EditAuthor = book.Author ?? string.Empty;
                EditPublisher = book.Publisher ?? string.Empty;
                EditCategory = book.CategoryName ?? string.Empty;
                EditLocation = book.Location ?? string.Empty;
                EditTotalCount = book.TotalCount;
                EditAvailableCount = book.AvailableCount;
            }
        }

        // 清空表单、取消选中,回到新增模式(保存成功之后调)
        private void ResetForm()
        {
            SelectedBook = null;   //顺带触发上面的清空
        }

        // 新增/编辑各个输入框绑的字段
        private string _editIsbn = string.Empty;
        //public string EditIsbn { get => _editIsbn; set => _editIsbn = value; }

        public string EditIsbn
        {
            get
            {
                return _editIsbn;
            }
            set
            {
                Set(ref _editIsbn, value);
            }
        }
        private string _editTitle = string.Empty;
        public string EditTitle
        {
            get
            {
                return _editTitle;
            }
            set
            {
                Set(ref _editTitle, value);
            }
        }
        private string _editAuthor = string.Empty;
        public string EditAuthor
        {
            get
            {
                return _editAuthor;
            }
            set
            {
                Set(ref _editAuthor, value);
            }
        }
        private string _editPublisher = string.Empty;
        public string EditPublisher
        {
            get
            {
                return _editPublisher;
            }
            set
            {
                Set(ref _editPublisher, value);
            }
        }

        private string _editCategory = string.Empty;
        public string EditCategory
        {
            get
            {
                return _editCategory;
            }
            set
            {
                Set(ref _editCategory, value);
            }
        }
        private string _editLocation = string.Empty;
        public string EditLocation
        {
            get
            {
                return _editLocation;
            }
            set
            {
                Set(ref _editLocation, value);
            }
        }
        private int _editTotalCount;
        public int EditTotalCount
        {
            get
            {
                return _editTotalCount;
            }
            set
            {
                Set(ref _editTotalCount, value);
            }
        }
        private int _editAvailableCount;
        public int EditAvailableCount
        {
            get
            {
                return _editAvailableCount;
            }
            set
            {
                Set(ref _editAvailableCount, value);
            }
        }

        public RelayCommand SearchCommand
        {
            get;
        }
        public RelayCommand LoadAllCommand
        {
            get;
        }
        public RelayCommand SaveCommand
        {
            get;
        }     // 新增或编辑,看 SelectedBook 有没有值
        public RelayCommand DeleteCommand
        {
            get;
        }   // 管理员软删除
        
        //在图书管理界面判断是否是管理员身份
        // 用 backing field 存住,构造时读一次,这样 WPF 绑定能稳定拿到值并随通知刷新
        private bool _isAdmin;
        public bool IsAdmin
        {
            get 
            {
                return _isAdmin;
            }
            private set 
            {
                Set(ref _isAdmin, value);
            }
        }


        public BookViewModel()
        {
            // 构造时就把当前登录用户的角色读出来,管理员才 true
            User? current = AuthService.CurrentUser;
            _isAdmin = current != null && current.IsAdmin;

            SearchCommand = new RelayCommand(Search, () => !IsBusy);
            LoadAllCommand = new RelayCommand(LoadAll, () => !IsBusy);
            SaveCommand = new RelayCommand(Save, () => !IsBusy);
            DeleteCommand = new RelayCommand(Delete, () => !IsBusy);
        }

        private async void Search()
        {
            await RunAsync(() =>
            {
                // 没填关键词就全查,填了就按关键词搜
                if (string.IsNullOrWhiteSpace(Keyword))
                {
                    Books = _bookDao.GetAll();
                }
                else
                {
                    Books = _bookDao.Search(Keyword);
                }
            });
        }

        internal async void LoadAll()
        {
            await RunAsync(() =>
            {
                Books = _bookDao.GetAll();
            });
        }

        private async void Save()
        {
            //check下是否确认填下了书名和ISBN码，这个是必须要填写的
            if (string.IsNullOrWhiteSpace(EditTitle) || string.IsNullOrWhiteSpace(EditIsbn))
            {
                ErrorMessage = "书名和 ISBN 必填";
                return;
            }

            // 先把当前是新增还是编辑记下来,不然后台跑的时候 SelectedBook 万一被改了就乱了
            Book? editing = SelectedBook;
            int? editingId = null;
            if (editing != null)
            {
                editingId = editing.Id;
            }

            await RunAsync(() =>
            {
                Book book = new Book();
                book.ISBN = EditIsbn;
                book.Title = EditTitle;
                book.Author = EditAuthor;
                book.Publisher = string.IsNullOrWhiteSpace(EditPublisher) ? null : EditPublisher;
                book.CategoryName = string.IsNullOrWhiteSpace(EditCategory) ? null : EditCategory;
                book.Location = string.IsNullOrWhiteSpace(EditLocation) ? null : EditLocation;
                book.TotalCount = EditTotalCount;
                book.AvailableCount = EditAvailableCount;
                book.Status = BookStatus.Active;

                if (editingId.HasValue)
                {
                    book.Id = editingId.Value;
                    _bookDao.Update(book);
                    SuccessMessage = "修改成功";
                }
                else
                {
                    _bookDao.Create(book);
                    SuccessMessage = "新增成功";
                }
                Books = _bookDao.GetAll();
            });

            // 保存成功(没报错)才清空表单回到新增模式,免得把失败提示盖掉了
            if (string.IsNullOrEmpty(ErrorMessage))
            {
                ResetForm();
            }
        }

        private async void Delete()
        {
            if (SelectedBook == null)
            {
                ErrorMessage = "请先选择要删除的图书";
                return;
            }
            await RunAsync(() =>
            {
                // 走 Service,如果有人还没还这里会抛 BusinessRuleException
                _bookService.SoftDelete(SelectedBook.Id);
                SuccessMessage = "删除成功";
                Books = _bookDao.GetAll();
            });
        }
    }
}
