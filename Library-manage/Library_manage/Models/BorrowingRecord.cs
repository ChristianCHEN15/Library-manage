namespace Library_manage.Models
{
    // 借阅记录表对应的实体类
    public class BorrowingRecord
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int BookId { get; set; }
        public DateTime BorrowDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }   // null 表示还没还
        public int RenewCount { get; set; }        // 已经续借了几次

        public BorrowStatus Status { get; set; } = BorrowStatus.Borrowed;

        // 这几个属性只是给界面用的,比如按钮变灰、显示红字
        // 真正的判断逻辑在 BorrowingDao 里(借书、续借那几个方法)
        // 改这里记得那边也要改,不然两边会不一致

        // 是不是逾期了
        public bool IsOverdue
        {
            get
            {
                return Status == BorrowStatus.Borrowed && DateTime.Now > DueDate;
            }
        }

        // 是不是已经还过了
        public bool IsReturned
        {
            get 
            { 
                return ReturnDate != null;
            }
        }

        // 能不能续借:还在借中、续借没到2次、没逾期
        public bool CanRenew
        {
            get
            {
                return Status == BorrowStatus.Borrowed && RenewCount < 2 && !IsOverdue;
            }
        }

        // 逾期多少天,没逾期就是0
        public int OverdueDays
        {
            get
            {
                if (IsOverdue)
                {
                    return (int)(DateTime.Now - DueDate).TotalDays;
                }
                return 0;
            }
        }
    }

    // 借阅状态:在借 / 已还 / 丢失
    public enum BorrowStatus
    {
        Borrowed,
        Returned,
        Lost
    }
}
