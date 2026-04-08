using SV22T1020114.BusinessLayers;
using SV22T1020114.DataLayers.Interfaces;
using SV22T1020114.DataLayers.SQLServer;
using SV22T1020114.Models.Security;

namespace SV22T1020114.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xử lý liên quan đến bảo mật và xác thực tài khoản,
    /// bao gồm đăng nhập (xác thực) và thay đổi mật khẩu.
    /// </summary>
    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository accountDB;

        private static readonly IUserAccountRepository employeeDB;
        /// <summary>
        /// Khởi tạo đối tượng truy cập dữ liệu tài khoản người dùng,employee 
        static SecurityDataService()
        {
            accountDB = new CustomerAccountRepository(Configuration.ConnectionString);
            employeeDB = new EmployeeAccountRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Xác thực thông tin đăng nhập của khách hàng
        /// </summary>
        /// <param name="username">Tên đăng nhập (email)</param>
        /// <param name="password">Mật khẩu đã được mã hóa</param>
        /// <returns></returns>
        public static async Task<UserAccount?> AuthenticateCustomerAsync(string username, string password)
        {
            return await accountDB.AuthenticateAsync(username, password);
        }

        /// <summary>
        /// Thay đổi mật khẩu của khách hàng
        /// </summary>
        /// <param name="username">Tên đăng nhập (email)</param>
        /// <param name="password">Mật khẩu mới đã được mã hóa</param>
        /// <returns></returns>
        public static async Task<bool> ChangePasswordAsync(string username, string password)
        {
            return await accountDB.ChangePassword(username, password);
        }

        /// <summary>
        /// Xác thực thông tin đăng nhập của nhân viên
        /// </summary>
        /// <param name="username">Tên đăng nhập (email)</param>
        /// <param name="password">Mật khẩu đã được mã hóa</param>
        /// <returns></returns>
        public static async Task<UserAccount?> AuthenticateEmployeeAsync(string userName, string password)
        {
            return await employeeDB.AuthenticateAsync(userName, password);
        }

        /// <summary>
        /// Thay đổi mật khẩu của nhân viên
        /// </summary>
        /// <param name="username">Tên đăng nhập (email)</param>
        /// <param name="password">Mật khẩu mới đã được mã hóa</param>
        /// <returns></returns>
        public static async Task<bool> ChangeEmployeePasswordAsync(string userName, string newPassword)
        {
            return await employeeDB.ChangePassword(userName, newPassword);
        }
    }
}

