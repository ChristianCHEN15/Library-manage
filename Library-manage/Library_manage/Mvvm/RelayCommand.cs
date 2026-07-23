using System.Windows.Input;

namespace Library_manage.Mvvm
{
    // 这个类实现 ICommand,就是把一个普通方法包一下,让 xaml 里的按钮能绑定
    // 按钮绑上去之后,点一下就执行包进来的那个方法
    public class RelayCommand : ICommand
    {
        private readonly Action<object?>? _executeWithParam;
        private readonly Action? _execute;
        private readonly Func<bool>? _canExecute;

        // 不带参数的命令
        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        // 带参数的命令,xaml 里传 CommandParameter 的时候用
        public RelayCommand(Action<object?> execute, Func<bool>? canExecute = null)
        {
            _executeWithParam = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter)
        {
            if (_canExecute != null)
            {
                return _canExecute();
            }
            return true;
        }

        public void Execute(object? parameter)
        {
            if (_executeWithParam != null)
            {
                _executeWithParam(parameter);
            }
            else
            {
                if (_execute != null)
                {
                    _execute();
                }
            }
        }

        // 这块是让 WPF 在界面变化时自动重新判断按钮能不能点
        public event EventHandler? CanExecuteChanged
        {
            add
            {
                CommandManager.RequerySuggested += value;
            }
            remove
            {
                CommandManager.RequerySuggested -= value;
            }
        }
    }
}
