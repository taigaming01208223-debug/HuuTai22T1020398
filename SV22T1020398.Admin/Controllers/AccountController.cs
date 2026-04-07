using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020398.Models.Security;
using System.Threading.Tasks;

namespace SV22T1020398.Admin.Controllers
{
    /// <summary>
    /// các chức năng liên quan đến tài khoản
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
      
        /// <summary>
        /// Giao diện Đăng nhập
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        /// <summary>
        /// Xử lí đăng nhập
        /// </summary>
        /// <param name="username"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Nhập đủ tên và mật khẩu");
                return View();
            }

            password = CryptHelper.HashMD5(password);

            // Lấy dữ liệu thật từ DB thay vì giả lập
            var userAccount = await SV22T1020398.BusinessLayers.SecurityDataService.AuthorizeEmployeeAsync(username, password);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Đăng nhập thất bại");
                return View();
            }

            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames.Split(',').ToList()
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                userData.CreatePrincipal()
            );

            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Đăng xuất
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }
        /// <summary>
        /// Đổi mật khẩu
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError("oldPassword", "Vui lòng nhập mật khẩu cũ");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");

            if (newPassword != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
                return View();

            // Lấy thông tin user đang đăng nhập từ cookie
            var userData = User.GetUserData();
            if (userData == null)
                return RedirectToAction("Login");

            // Kiểm tra mật khẩu cũ có đúng không
            var account = await SV22T1020398.BusinessLayers.SecurityDataService
                .AuthorizeEmployeeAsync(userData.Email, CryptHelper.HashMD5(oldPassword));

            if (account == null)
            {
                ModelState.AddModelError("oldPassword", "Mật khẩu cũ không đúng");
                return View();
            }

            // Lưu mật khẩu mới đã hash MD5
            bool result = await SV22T1020398.BusinessLayers.SecurityDataService
                .ChangeEmployeePasswordAsync(userData.Email, CryptHelper.HashMD5(newPassword));

            if (!result)
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại, vui lòng thử lại");
                return View();
            }

            // Đăng xuất để đăng nhập lại với mật khẩu mới
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync();
            TempData["SuccessMessage"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại!";
            return RedirectToAction("Login");
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
