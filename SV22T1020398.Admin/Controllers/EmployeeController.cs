using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SV22T1020398.BusinessLayers;
using SV22T1020398.Models.Common;
using SV22T1020398.Models.HR;


namespace SV22T1020398.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator}")]
    public class EmployeeController : Controller
    {
        private const string EMPLOYEE_SEARCH_INPUT = "EmployeeSearchInput";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(EMPLOYEE_SEARCH_INPUT);
            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }
            return View(input);
        }

        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            ApplicationContext.SetSessionData(EMPLOYEE_SEARCH_INPUT, input);
            var result = await HRDataService.ListEmployeesAsync(input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";

                //Kiểm tra dữ liệu đầu vào: FullName và Email là bắt buộc, Email chưa được sử dụng bởi nhân viên khác
                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi nhân viên khác");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                //Xử lý upload ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/employees", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                //Tiền xử lý dữ liệu trước khi lưu vào database
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";

                //Lưu dữ liệu vào database (bổ sung hoặc cập nhật)
                if (data.EmployeeID == 0)
                {
                    await HRDataService.AddEmployeeAsync(data);
                }
                else
                {
                    await HRDataService.UpdateEmployeeAsync(data);
                }
                return RedirectToAction("Index");
            }
            catch //(Exception ex)
            {
                //TODO: Ghi log lỗi căn cứ vào ex.Message và ex.StackTrace
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng kiểm tra dữ liệu hoặc thử lại sau");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa nhân viên
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            // 1. Khi người dùng bấm nút Xóa xác nhận trên Form (Submit bằng POST)
            if (Request.Method == "POST")
            {
                var emp = await HRDataService.GetEmployeeAsync(id);

                // Nếu không tìm thấy nhân viên hoặc nhân viên ĐANG LÀM VIỆC thì KHÔNG cho xóa
                if (emp == null || emp.IsWorking)
                {
                    return RedirectToAction("Index");
                }

                await HRDataService.DeleteEmployeeAsync(id);
                return RedirectToAction("Index");
            }

            // 2. Khi người dùng mới click vào nút Xóa từ màn hình danh sách (Load bằng GET)
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
            {
                return RedirectToAction("Index");
            }

            // Gọi đúng tên hàm IsUsedEmployeeAsync từ HRDataService của bạn
            ViewBag.AllowDelete = !await HRDataService.IsUsedEmployeeAsync(id);

            return View(model);
        }

        /// <summary>
        /// đổi mật khẩu của nhân viên
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");

            ViewBag.EmployeeId = id;
            ViewBag.EmployeeName = employee.FullName;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(int id, string oldPassword, string newPassword, string confirmPassword)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");

            ViewBag.EmployeeId = id;
            ViewBag.EmployeeName = employee.FullName;

            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError("oldPassword", "Vui lòng nhập mật khẩu cũ");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");

            if (newPassword != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
                return View();

            // Kiểm tra mật khẩu cũ có đúng không
            var account = await SecurityDataService.AuthorizeEmployeeAsync(employee.Email, CryptHelper.HashMD5(oldPassword));
            if (account == null)
            {
                ModelState.AddModelError("oldPassword", "Mật khẩu cũ không đúng");
                return View();
            }

            // Lưu mật khẩu mới
            bool result = await SecurityDataService.ChangeEmployeePasswordAsync(employee.Email, CryptHelper.HashMD5(newPassword));
            if (!result)
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại, vui lòng thử lại");
                return View();
            }

            TempData["SuccessMessage"] = "Đổi mật khẩu thành công";
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Phân quyền cho nhân viên
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ChangeRole(int id)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");

            employee.RoleNames = await HRDataService.GetEmployeeRoleNamesAsync(id) ?? "";
            return View(employee);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeRole(int id, string[] roles)
        {
            var roleNames = string.Join(",", roles);
            await HRDataService.SaveEmployeeRoleNamesAsync(id, roleNames);
            TempData["SuccessMessage"] = "Lưu phân quyền thành công. Nhân viên cần đăng xuất và đăng nhập lại để áp dụng quyền mới.";
            return RedirectToAction("Index");
        }
    }
}