using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SV22T1020398.Shop.Models;
using System.Security.Claims;

namespace SV22T1020398.Shop.Controllers
{
    public class AccountController : Controller
    {
        // Chuỗi kết nối dùng chung cho toàn Controller
        private readonly string _connectionString = "Server=.;Database=LiteCommerceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        #region ĐĂNG NHẬP
        [HttpGet]
        public IActionResult Login(string returnUrl = "/")
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = "/")
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var accountDB = new SV22T1020398.DataLayers.SQLServer.CustomerAccountRepository(_connectionString);
                var account = await accountDB.AuthorizeAsync(model.Username, model.Password);

                if (account != null)
                {
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, account.UserId),
                        new Claim(ClaimTypes.Name, account.DisplayName),
                        new Claim(ClaimTypes.Role, "Customer")
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity)
                    );

                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không chính xác.");
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi hệ thống CSDL: " + ex.Message);
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }
        #endregion

        #region ĐĂNG KÝ
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // 1. Kiểm tra trùng số điện thoại
                    string sqlCheck = "SELECT COUNT(1) FROM Customers WHERE Phone = @Phone";
                    using (var cmdCheck = new SqlCommand(sqlCheck, connection))
                    {
                        cmdCheck.Parameters.AddWithValue("@Phone", model.Phone ?? "");
                        int count = Convert.ToInt32(await cmdCheck.ExecuteScalarAsync());
                        if (count > 0)
                        {
                            ModelState.AddModelError("", "Số điện thoại này đã được sử dụng!");
                            return View(model);
                        }
                    }

                    // 🌟 2. BƯỚC TÁCH TỈNH TỪ CHUỖI ĐỊA CHỈ GỘP (Nhận từ file Register.cshtml nãy)
                    string provinceName = "Hue"; // Giá trị mặc định nếu lỡ khách không chọn
                    if (!string.IsNullOrEmpty(model.Address) && model.Address.Contains(","))
                    {
                        var parts = model.Address.Split(',');
                        provinceName = parts[parts.Length - 1].Trim(); // Bốc chữ cuối cùng sau dấu phẩy làm Tỉnh
                    }

                    // 🌟 3. NẠP DỮ LIỆU ĐẦY ĐỦ VÀO SQL
                    string sql = @"INSERT INTO Customers (CustomerName, ContactName, Email, Phone, Address, Province, Password, IsLocked) 
                                   VALUES (@CustomerName, @ContactName, @Email, @Phone, @Address, @Province, @Password, @IsLocked)";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@CustomerName", model.CustomerName ?? "");
                        command.Parameters.AddWithValue("@ContactName", model.CustomerName ?? "Khách hàng");
                        command.Parameters.AddWithValue("@Email", model.Email ?? "");
                        command.Parameters.AddWithValue("@Phone", model.Phone ?? "");
                        command.Parameters.AddWithValue("@Address", model.Address ?? "");
                        command.Parameters.AddWithValue("@Province", provinceName); // Lưu tỉnh thực tế đã chọn!
                        command.Parameters.AddWithValue("@Password", model.Password ?? "123456");
                        command.Parameters.AddWithValue("@IsLocked", false);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            TempData["SuccessMessage"] = "Đăng ký thành công!";
                            return RedirectToAction("Login");
                        }
                    }
                }

                ModelState.AddModelError("", "Đăng ký thất bại.");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi CSDL: " + ex.Message);
            }

            return View(model);
        }
        #endregion

        #region THÔNG TIN CÁ NHÂN (PROFILE)
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            string customerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var model = new ProfileViewModel();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT CustomerName, ContactName, Phone, Address, Province FROM Customers WHERE CustomerID = @CustomerID";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@CustomerID", customerId);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            model.CustomerName = reader["CustomerName"]?.ToString() ?? "";
                            model.ContactName = reader["ContactName"]?.ToString() ?? "";
                            model.Phone = reader["Phone"]?.ToString() ?? "";
                            model.Address = reader["Address"]?.ToString() ?? "";
                            model.Province = reader["Province"]?.ToString() ?? "";
                        }
                    }
                }
            }
            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string customerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                if (!string.IsNullOrEmpty(model.NewPassword))
                {
                    string checkPassSql = "SELECT Password FROM Customers WHERE CustomerID = @CustomerID";
                    string currentPasswordInDb = "";

                    using (var checkCmd = new SqlCommand(checkPassSql, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@CustomerID", customerId);
                        currentPasswordInDb = (await checkCmd.ExecuteScalarAsync())?.ToString() ?? "";
                    }

                    if (currentPasswordInDb != model.OldPassword)
                    {
                        ModelState.AddModelError("OldPassword", "Mật khẩu cũ không chính xác.");
                        return View(model);
                    }

                    string updateSql = @"UPDATE Customers 
                                         SET CustomerName = @Name, ContactName = @Contact, Phone = @Phone, 
                                             Address = @Address, Province = @Province, Password = @Password
                                         WHERE CustomerID = @CustomerID";

                    using (var updateCmd = new SqlCommand(updateSql, connection))
                    {
                        updateCmd.Parameters.AddWithValue("@Name", model.CustomerName);
                        updateCmd.Parameters.AddWithValue("@Contact", model.ContactName ?? "");
                        updateCmd.Parameters.AddWithValue("@Phone", model.Phone ?? "");
                        updateCmd.Parameters.AddWithValue("@Address", model.Address ?? "");
                        updateCmd.Parameters.AddWithValue("@Province", model.Province ?? "");
                        updateCmd.Parameters.AddWithValue("@Password", model.NewPassword);
                        updateCmd.Parameters.AddWithValue("@CustomerID", customerId);

                        await updateCmd.ExecuteNonQueryAsync();
                    }
                }
                else
                {
                    string updateSql = @"UPDATE Customers 
                                         SET CustomerName = @Name, ContactName = @Contact, Phone = @Phone, 
                                             Address = @Address, Province = @Province
                                         WHERE CustomerID = @CustomerID";

                    using (var updateCmd = new SqlCommand(updateSql, connection))
                    {
                        updateCmd.Parameters.AddWithValue("@Name", model.CustomerName);
                        updateCmd.Parameters.AddWithValue("@Contact", model.ContactName ?? "");
                        updateCmd.Parameters.AddWithValue("@Phone", model.Phone ?? "");
                        updateCmd.Parameters.AddWithValue("@Address", model.Address ?? "");
                        updateCmd.Parameters.AddWithValue("@Province", model.Province ?? "");
                        updateCmd.Parameters.AddWithValue("@CustomerID", customerId);

                        await updateCmd.ExecuteNonQueryAsync();
                    }
                }
            }

            TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("Profile");
        }
        #endregion
    }
}