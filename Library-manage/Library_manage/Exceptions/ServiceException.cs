namespace Library_manage.Exceptions
{
    // 系统出错用这个,比如连不上数据库、事务崩了、文件读写失败
    // 这种用户没法自己解决,只能提示"系统异常,联系管理员"
    public class ServiceException : Exception
    {
        public ServiceException(string message)
            : base(message)
        {
        }

        public ServiceException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
