namespace Library_manage.Models
{
    // 图书表对应这个实体类
    public class Book
    {
        private string _isbn=string.Empty;
        private string _title=string.Empty;     
        private string _author=string.Empty;
        private BookStatus _starus = BookStatus.Active;
        private DateTime _createAt=DateTime.Now;
        public int Id { get; set; }
        public string ISBN { get; set; }
        public string Title { get; set; } 
        public string Author { get; set; }
        public string? Publisher { get; set; }
        public string? CategoryName { get; set; }   // 课设里分类就用个字符串,没单独建表
        public string? Location { get; set; }     // 在馆里的存放位置
        public int TotalCount { get; set; }        // 一共多少本
        public int AvailableCount { get; set; }    // 还能借多少本
        public BookStatus Status { get; set; } 
        public DateTime CreatedAt { get; set; } 

        // 这个不算数据库字段,是程序里用来判断能不能借的
        // 有库存而且没下架,才允许借
        public bool CanBorrow
        {
            get
            {
                return AvailableCount > 0 && Status == BookStatus.Active;
            }
        }
    }

    // 图书状态:Active 正常,Removed 已删除(软删除)
    public enum BookStatus
    {
        Active,
        Removed
    }
}
