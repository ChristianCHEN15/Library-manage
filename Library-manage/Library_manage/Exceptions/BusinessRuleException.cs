namespace Library_manage.Exceptions
{
    // 业务规则出错就用这个,比如借满了、逾期没还、库存不够、账号被停用
    // 这些错误用户改一下还能再试,所以单独拎出来
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message)
            : base(message)
        {
        }
    }
}
