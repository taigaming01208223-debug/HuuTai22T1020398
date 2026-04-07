using SV22T1020398.DataLayers.Interfaces;
using SV22T1020398.DataLayers.SQLServer;
using SV22T1020398.Models.Security;

namespace SV22T1020398.BusinessLayers
{
    /// <summary>
    /// Lớp cung cấp các chức năng tác nghiệp liên quan đến bảo mật và tài khoản
    /// </summary>
    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository employeeAccountDB;
        private static readonly IUserAccountRepository customerAccountDB;

        static SecurityDataService()
        {
            employeeAccountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
            customerAccountDB = new CustomerAccountRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Xác thực tài khoản nhân viên (đăng nhập)
        /// </summary>
        /// <param name="userName">Email đăng nhập</param>
        /// <param name="password">Mật khẩu</param>
        /// <returns>Thông tin UserAccount nếu hợp lệ, null nếu sai thông tin</returns>
        public static async Task<UserAccount?> AuthorizeEmployeeAsync(string userName, string password)
        {
            return await employeeAccountDB. AuthorizeAsync(userName, password);
        }

        /// <summary>
        /// Đổi mật khẩu cho nhân viên
        /// </summary>
        public static async Task<bool> ChangeEmployeePasswordAsync(string userName, string newPassword)
        {
            return await employeeAccountDB.ChangePasswordAsync(userName, newPassword);
        }

        /// <summary>
        /// Xác thực tài khoản khách hàng (đăng nhập)
        /// </summary>
        /// <param name="userName">Email đăng nhập</param>
        /// <param name="password">Mật khẩu</param>
        /// <returns>Thông tin UserAccount nếu hợp lệ, null nếu sai thông tin hoặc bị khóa</returns>
        public static async Task<UserAccount?> AuthorizeCustomerAsync(string userName, string password)
        {
            return await customerAccountDB.AuthorizeAsync(userName, password);
        }

        /// <summary>
        /// Đổi mật khẩu cho khách hàng
        /// </summary>
        public static async Task<bool> ChangeCustomerPasswordAsync(string userName, string newPassword)
        {
            return await customerAccountDB.ChangePasswordAsync(userName, newPassword);
        }
    }
}