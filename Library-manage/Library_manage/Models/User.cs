namespace Library_manage.Models
{
    // 用户表对应的实体类,登录和借书额度都看这里
    public class User
    {
        private int _id;
         public int Id { get => _id; set => _id = value; }
       // public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;  
        public string RealName { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Student;
        public UserStatus Status { get; set; } = UserStatus.Active;
        public string? StudentId { get; set; }   // 学号,只有学生才有
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public int MaxBorrowCount { get; set; } = 5;  // 最多借几本
        public int MaxBorrowDays { get; set; } = 30;  // 一次借几天
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // 下面这几个不存数据库,是程序里临时判断用的
        public bool IsActive
        {
            get { return Status == UserStatus.Active; }
        }

        public bool IsAdmin
        {
            get { return Role == UserRole.Admin; }
        }

        public bool IsStudent
        {
            get { return Role == UserRole.Student; }
        }

      
    }

    // 角色:学生 or 管理员
    public enum UserRole
    {
        Student,
        Admin
    }

    // 用户状态:正常 or 停用
    public enum UserStatus
    {
        Active,
        Suspended
    }
}
