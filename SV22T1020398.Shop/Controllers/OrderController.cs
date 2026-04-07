using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SV22T1020398.Shop.Models;
using System.Security.Claims;

namespace SV22T1020398.Shop.Controllers
{
    [Authorize] // Phải đăng nhập mới xem được đơn hàng của mình
    public class OrderController : Controller
    {
        private readonly string _connectionString = "Server=.;Database=LiteCommerceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        [HttpGet]

        public async Task<IActionResult> History()
        {
            // Lấy ID người dùng đang đăng nhập
            string customerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var model = new List<OrderHistoryViewModel>();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Câu lệnh SQL lấy danh sách đơn hàng và tính tổng tiền từ bảng OrderDetails
                string sql = @"
                    SELECT o.OrderID, o.OrderTime, o.Status,
                           ISNULL(SUM(d.Quantity * d.SalePrice), 0) AS TotalAmount
                    FROM Orders o
                    LEFT JOIN OrderDetails d ON o.OrderID = d.OrderID
                    WHERE o.CustomerID = @CustomerID
                    GROUP BY o.OrderID, o.OrderTime, o.Status
                    ORDER BY o.OrderTime DESC"; // Đơn hàng mới nhất lên đầu

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@CustomerID", customerId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            model.Add(new OrderHistoryViewModel
                            {
                                OrderID = Convert.ToInt32(reader["OrderID"]),
                                OrderTime = Convert.ToDateTime(reader["OrderTime"]),
                                Status = Convert.ToInt32(reader["Status"]),
                                TotalAmount = Convert.ToDecimal(reader["TotalAmount"])
                            });
                        }
                    }
                }
            }

            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            if (id <= 0)
                return RedirectToAction("History");

            var model = new OrderDetailHistoryViewModel();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // 1. Lấy ĐẦY ĐỦ thông tin của đơn hàng (JOIN với bảng Customers, Employees, Shippers)
                string sqlOrder = @"
            SELECT o.OrderID, o.OrderTime, o.Status,
                   c.CustomerName, c.Phone, c.Address,
                   e.FullName AS EmployeeName,
                   s.ShipperName
            FROM Orders o
            LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
            LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
            LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
            WHERE o.OrderID = @OrderID";

                using (var cmdOrder = new SqlCommand(sqlOrder, connection))
                {
                    cmdOrder.Parameters.AddWithValue("@OrderID", id);
                    using (var reader = await cmdOrder.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            model.OrderID = Convert.ToInt32(reader["OrderID"]);
                            model.OrderTime = Convert.ToDateTime(reader["OrderTime"]);
                            model.Status = Convert.ToInt32(reader["Status"]);

                            // Gán dữ liệu bổ sung
                            model.CustomerName = reader["CustomerName"]?.ToString() ?? "Không rõ";
                            model.Phone = reader["Phone"]?.ToString() ?? "Không rõ";
                            model.Address = reader["Address"]?.ToString() ?? "Không rõ";
                            model.EmployeeName = reader["EmployeeName"]?.ToString() ?? "Đang chờ phân công";
                            model.ShipperName = reader["ShipperName"]?.ToString() ?? "Đang chờ phân công";
                        }
                        else
                        {
                            return RedirectToAction("History");
                        }
                    }
                }

                // 2. Lấy danh sách sản phẩm (Giữ nguyên như cũ)
                string sqlItems = @"
            SELECT od.ProductID, p.ProductName, p.Photo, od.Quantity, od.SalePrice
            FROM OrderDetails od
            INNER JOIN Products p ON od.ProductID = p.ProductID
            WHERE od.OrderID = @OrderID";

                using (var cmdItems = new SqlCommand(sqlItems, connection))
                {
                    cmdItems.Parameters.AddWithValue("@OrderID", id);
                    using (var reader = await cmdItems.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            model.Items.Add(new OrderItemViewModel
                            {
                                ProductID = Convert.ToInt32(reader["ProductID"]),
                                ProductName = reader["ProductName"].ToString() ?? "",
                                Photo = reader["Photo"].ToString() ?? "noproduct.png",
                                Quantity = Convert.ToInt32(reader["Quantity"]),
                                SalePrice = Convert.ToDecimal(reader["SalePrice"])
                            });
                        }
                    }
                }
            }

            return View(model);
        }
        // Chức năng: Hủy đơn hàng (Chỉ cho phép khi đơn đang ở trạng thái Chờ duyệt = 1)
        [HttpGet]
        public async Task<IActionResult> Cancel(int id)
        {
            if (id <= 0)
                return RedirectToAction("History");

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // 1. Kiểm tra xem đơn hàng đó có đúng là đang ở trạng thái 1 hay không
                string sqlCheck = "SELECT Status FROM Orders WHERE OrderID = @OrderID";
                int currentStatus = 0;

                using (var cmdCheck = new SqlCommand(sqlCheck, connection))
                {
                    cmdCheck.Parameters.AddWithValue("@OrderID", id);
                    var result = await cmdCheck.ExecuteScalarAsync();
                    if (result != null)
                    {
                        currentStatus = Convert.ToInt32(result);
                    }
                }

                // 2. Nếu trạng thái là 1 thì mới tiến hành cập nhật thành -1 (Đã hủy)
                if (currentStatus == 1)
                {
                    string sqlUpdate = "UPDATE Orders SET Status = -1 WHERE OrderID = @OrderID";
                    using (var cmdUpdate = new SqlCommand(sqlUpdate, connection))
                    {
                        cmdUpdate.Parameters.AddWithValue("@OrderID", id);
                        await cmdUpdate.ExecuteNonQueryAsync();
                    }
                    TempData["SuccessMessage"] = $"Đã hủy thành công đơn hàng #{id}!";
                }
                else
                {
                    TempData["SuccessMessage"] = "Không thể hủy đơn hàng này vì đơn đã được xử lý hoặc đã hoàn tất!";
                }
            }

            // Sau khi xử lý xong, quay lại trang lịch sử đơn hàng
            return RedirectToAction("History");
        }
    }
}