using System.Windows;
using Library_manage.Data;
using Library_manage.Services;

namespace Library_manage
{
    // 程序入口。这里手动把要用到的对象组合起来(没上依赖注入容器,直接 new)
    // 启动流程:建表 -> 插种子数据 -> 显示登录窗
    // 还挂了个全局异常处理,出错会把堆栈写日志,界面只弹个友好提示
    public partial class App : Application
    {
        // 全局共享的登录服务,登录状态就放在它里面
        public static AuthService Auth { get; } = new AuthService();

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 全局异常处理:UI 线程上没被处理的异常都会到这里
            DispatcherUnhandledException += App_DispatcherUnhandledException;

            // 第一次跑就建表、插种子数据
            DatabaseHelper.InitializeDatabase();
            DatabaseHelper.SeedData();

            // 弹出登录窗(App.xaml 里没设 StartupUri,这里手动控制)
            LoginWindow login = new LoginWindow();
            login.Show();
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            // 完整的堆栈写到文件里方便查问题,界面只弹个简单提示
            try
            {
                string logPath = System.IO.Path.Combine(AppContext.BaseDirectory, "app-error.log");
                System.IO.File.AppendAllText(logPath, "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + e.Exception + "\n\n");
            }
            catch
            {
            }
            System.Diagnostics.Debug.WriteLine("[全局异常] " + e.Exception);

            // 业务异常就直接显示它的消息,其它的就给个笼统提示
            string msg;
            if (e.Exception is Library_manage.Exceptions.BusinessRuleException)
            {
                msg = e.Exception.Message;
            }
            else
            {
                msg = "系统异常,请联系管理员";
            }
            MessageBox.Show(msg, "提示", MessageBoxButton.OK, MessageBoxImage.Warning);

            e.Handled = true;
        }
    }
}
