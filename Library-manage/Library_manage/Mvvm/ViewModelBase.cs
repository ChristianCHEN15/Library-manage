using System.ComponentModel;
using System.Runtime.CompilerServices;
using Library_manage.Exceptions;

namespace Library_manage.Mvvm
{
    // 所有 ViewModel 的父类,实现了 INotifyPropertyChange
    // 1) 属性变了通知界面刷新
    // 2) 提供 IsBusy 和 RunAsync,把数据库操作扔到后台线程跑
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        // 触发属性变化通知。name 不传的话自动用调用它的方法名(靠 CallerMemberName)
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(name));
            }
        }

        // 设置属性值的通用写法:新值和旧值不一样才通知
        // 返回 true 表示值变了,false 表示没变
        protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return false;
            }
            field = value;
            OnPropertyChanged(name);
            return true;
        }

        private bool _isBusy;
        // 是不是正在加载中,界面可以拿这个绑加载动画、禁用按钮
        public bool IsBusy
        {
            get {return  _isBusy;}
            set { Set(ref _isBusy, value); }
        }

        private string _errorMessage = string.Empty;
        // 错误提示,绑界面上的红字。BusinessRuleException 就直接显示它的消息,其它错误给个笼统提示
        public string ErrorMessage
        {
            get { return _errorMessage; }
            set { Set(ref _errorMessage, value); }
        }

        private string _successMessage = string.Empty;
        // 成功提示,绑界面上的绿字
        public string SuccessMessage
        {
            get { return _successMessage; }
            set { Set(ref _successMessage, value); }
        }

        // 把一个同步的操作扔到后台线程去跑,顺带处理异常、回到 UI 线程
        // 用法:子类里 await RunAsync(() => { ... }) 这样调
        protected async Task RunAsync(Action action)
        {
            // 已经在忙就不重复点了,防连点
            if (IsBusy) return;
            IsBusy = true;
            ErrorMessage = string.Empty;
            SuccessMessage = string.Empty;
            try
            {
                await Task.Run(action);
            }
            catch (BusinessRuleException ex)
            {
                ErrorMessage = ex.Message;
            }
            catch (Exception ex)
            {
                // 业务异常之外的都算系统异常,给个笼统提示,具体堆栈写日志
                ErrorMessage = "系统异常,请联系管理员";
                try
                {
                    string logPath = System.IO.Path.Combine(AppContext.BaseDirectory, "app-error.log");
                    System.IO.File.AppendAllText(logPath, "[RunAsync " + DateTime.Now.ToString("HH:mm:ss") + "] " + ex + "\n\n");
                }
                catch
                {
                    // 日志写不进去就算了,别让程序崩
                }
                System.Diagnostics.Debug.WriteLine("[系统异常] " + ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        // 上面那个是没返回值的,这个版本带返回值
        protected async Task<T?> RunAsync<T>(Func<T> func)
        {
            if (IsBusy) return default;
            IsBusy = true;
            ErrorMessage = string.Empty;
            SuccessMessage = string.Empty;
            T? result = default;
            try
            {
                result = await Task.Run(func);
            }
            catch (BusinessRuleException ex)
            {
                ErrorMessage = ex.Message;
            }
            catch (Exception ex)
            {
                ErrorMessage = "系统异常,请联系管理员";
                try
                {
                    string logPath = System.IO.Path.Combine(AppContext.BaseDirectory, "app-error.log");
                    System.IO.File.AppendAllText(logPath, "[RunAsync<T> " + DateTime.Now.ToString("HH:mm:ss") + "] " + ex + "\n\n");
                }
                catch
                {
                }
                System.Diagnostics.Debug.WriteLine("[系统异常] " + ex);
            }
            finally
            {
                IsBusy = false;
            }
            return result;
        }
    }
}
