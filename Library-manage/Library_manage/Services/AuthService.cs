using Library_manage.Data;
using Library_manage.Exceptions;
using Library_manage.Models;

namespace Library_manage.Services
{
    // 登录、登出、改密码那一套,还管当前登录的是谁
    // CurrentUser 用了 static,所有地方看到的都是同一个登录用户
    public class AuthService
    {
        private readonly UserDao _userDao;

        // 当前登录的用户(全局的,static 保证所有实例看到的是同一个)
        public static User? CurrentUser
        {
            get;
            private set;
        }

        // 实例方法里也能拿到当前用户
        public User? Current
        {
            get
            {
                return CurrentUser;
            }
        }

        public bool IsAdmin
        {
            get
            {
                if (CurrentUser == null)
                    return false;
                return CurrentUser.IsAdmin;
            }
        }

        public bool IsStudent
        {
            get
            {
                if (CurrentUser == null)
                    return false;
                return CurrentUser.IsStudent;
            }
        }

        public string CurrentUserName
        {
            get
            {
                if (CurrentUser == null)
                    return string.Empty;
                return CurrentUser.RealName;
            }
        }


        public AuthService(UserDao? userDao = null)
        {
            if (userDao != null)
            {
                _userDao = userDao;
            }
            else
            {
                _userDao = new UserDao();
            }
        }

        // 登录,成功就把当前用户设上并返回,失败返回 null
        public User? Login(string username, string password)
        {
            User? user = _userDao.GetByUsername(username);
            if (user == null)
                return null;

            // 课设里直接明文比一下
            if (user.PasswordHash != password)
                return null;

            if (!user.IsActive)
            {
                throw new BusinessRuleException("账户已被停用,请联系管理员");
            }

            CurrentUser = user;
            return user;
        }

        // 登出,把当前用户清掉
        public void Logout()
        {
            CurrentUser = null;
        }

        // 测试用的:清掉 static 的当前用户,防止测试之间互相影响
        public static void LogoutForTests()
        {
            CurrentUser = null;
        }

        // 学生改密码,要先输对旧密码
        public bool ChangePassword(int userId, string oldPassword, string newPassword)
        {
            User? user = _userDao.GetById(userId);
            if (user == null || user.PasswordHash != oldPassword)
            {
                return false;
            }
            _userDao.UpdatePassword(userId, newPassword);   // 明文存新密码

            // 如果改的是当前登录这个人的密码,把缓存里的当前用户也刷新一下
            if (CurrentUser != null && CurrentUser.Id == userId)
            {
                CurrentUser = _userDao.GetById(userId);
            }
            return true;
        }

        // 管理员重置密码,不用旧密码,直接重置成默认的 123456
        public void ResetPassword(int userId)
        {
            _userDao.UpdatePassword(userId, "123456");
        }

        // 改个人资料
        public bool UpdateProfile(int userId, string realName, string? phone, string? email)
        {
            User? user = _userDao.GetById(userId);
            if (user == null) return false;

            user.RealName = realName;
            user.Phone = phone;
            user.Email = email;
            bool ok = _userDao.Update(user);

            if (ok && CurrentUser != null && CurrentUser.Id == userId)
            {
                CurrentUser = _userDao.GetById(userId);
            }
            return ok;
        }
    }
}
