using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SV22T1020398.Shop.Models;
using System.Security.Claims;
using System.Text.Json;


namespace SV22T1020398.Shop.Controllers
{
    public class CartController : Controller
    {
        private readonly string _connectionString;

        // Dùng DI (Dependency Injection) để lấy cấu hình từ appsettings.json
        public CartController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("LiteCommerceDB") ?? "";
        }

        // Hàm phụ trợ: Lấy giỏ hàng từ Session ra
        private List<CartItem> GetCartItems()
        {
            var sessionData = HttpContext.Session.GetString("ShoppingCart");
            if (string.IsNullOrEmpty(sessionData))
            {
                return new List<CartItem>();
            }
            return JsonSerializer.Deserialize<List<CartItem>>(sessionData) ?? new List<CartItem>();
        }

        // Hàm phụ trợ: Lưu giỏ hàng ngược lại vào Session
        private void SaveCartItems(List<CartItem> cart)
        {
            var sessionData = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString("ShoppingCart", sessionData);
        }

        // Chức năng: Thêm sản phẩm vào giỏ

        [HttpPost]
        public async Task<IActionResult> AddToCart(int productID, int quantity = 1)
        {
            var cart = GetCartItems();

            // Kiểm tra xem sản phẩm đã có trong giỏ chưa
            var item = cart.FirstOrDefault(c => c.ProductID == productID);

            if (item != null)
            {
                // Nếu có rồi thì cộng dồn số lượng
                item.Quantity += quantity;
            }
            else
            {
                // Nếu chưa có, kết nối DB bốc thông tin sản phẩm ra để nạp vào giỏ
                using (var connection = new SqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string sql = "SELECT ProductName, Photo, Price FROM Products WHERE ProductID = @ProductID";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ProductID", productID);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                cart.Add(new CartItem
                                {
                                    ProductID = productID,
                                    ProductName = reader["ProductName"].ToString() ?? "",
                                    Photo = reader["Photo"].ToString() ?? "noproduct.png",
                                    Price = Convert.ToDecimal(reader["Price"]),
                                    Quantity = quantity
                                });
                            }
                        }
                    }
                }
            }

            // Lưu lại giỏ hàng mới vào Session
            SaveCartItems(cart);

            TempData["SuccessMessage"] = "Đã thêm sản phẩm vào giỏ hàng!";

            // Thêm xong thì quay lại trang danh sách sản phẩm
            return RedirectToAction("Index", "Product");
        }
        // Chức năng: Xem danh sách giỏ hàng
        [Authorize]
        [HttpGet]
        public IActionResult Index()
        {
            // Lấy giỏ hàng từ Session ra
            var cart = GetCartItems();

            // Truyền thẳng danh sách giỏ hàng ra View để hiển thị
            return View(cart);
        }
        // Chức năng: Xóa một sản phẩm khỏi giỏ hàng
        [HttpGet]
        public IActionResult RemoveFromCart(int id)
        {
            var cart = GetCartItems();

            // Tìm sản phẩm trong giỏ và xóa đi
            var item = cart.FirstOrDefault(c => c.ProductID == id);
            if (item != null)
            {
                cart.Remove(item);
                SaveCartItems(cart);
                TempData["SuccessMessage"] = "Đã xóa sản phẩm khỏi giỏ hàng!";
            }

            return RedirectToAction("Index");
        }

        // Chức năng: Cập nhật số lượng sản phẩm trong giỏ
        [HttpPost]
        public IActionResult UpdateQuantity(int productID, int quantity)
        {
            if (quantity <= 0)
            {
                // Nếu số lượng giảm về 0 hoặc nhỏ hơn, tiến hành xóa sản phẩm
                return RedirectToAction("RemoveFromCart", new { id = productID });
            }

            var cart = GetCartItems();
            var item = cart.FirstOrDefault(c => c.ProductID == productID);

            if (item != null)
            {
                item.Quantity = quantity;
                SaveCartItems(cart);
                TempData["SuccessMessage"] = "Đã cập nhật số lượng thành công!";
            }

            return RedirectToAction("Index");
        }
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCartItems();
            if (cart.Count == 0)
            {
                TempData["SuccessMessage"] = "Giỏ hàng trống, không thể đặt hàng!";
                return RedirectToAction("Index");
            }

            // Tự động bốc thông tin tài khoản đang đăng nhập đổ vào form cho khách đỡ phải gõ lại
            string customerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            string customerName = "";
            string phone = "";
            string address = "";

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT CustomerName, Phone, Address FROM Customers WHERE CustomerID = @CustomerID";
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerId);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            customerName = reader["CustomerName"]?.ToString() ?? "";
                            phone = reader["Phone"]?.ToString() ?? "";
                            address = reader["Address"]?.ToString() ?? "";
                        }
                    }
                }
            }

            ViewBag.CustomerName = customerName;
            ViewBag.Phone = phone;
            ViewBag.Address = address;

            return View(cart); // Truyền giỏ hàng sang để hiển thị tóm tắt đơn hàng
        }

        // 2. POST: Xử lý lưu đơn hàng sau khi khách điền thông tin xong và bấm Xác nhận
        [Authorize]
[HttpPost]
public async Task<IActionResult> PlaceOrder(string receiverName, string receiverPhone, string receiverAddress)
{
    var cart = GetCartItems();
    if (cart.Count == 0) return RedirectToAction("Index");

    string customerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    using (var connection = new SqlConnection(_connectionString))
    {
        await connection.OpenAsync();
        using (var transaction = connection.BeginTransaction())
        {
            try
            {
                // KHÔNG UPDATE bảng Customers nữa để giữ nguyên thông tin gốc của họ!

                // BƯỚC A: TẠO ĐƠN HÀNG
                // Ta gộp 3 thông tin khách vừa gõ vào 1 chuỗi, cách nhau bởi dấu gạch đứng |
                string fullDeliveryInfo = $"{receiverName} | {receiverPhone} | {receiverAddress}";

                        // Giả sử bảng Orders của bạn có cột Description để lưu chuỗi này
                        // (Nếu tên cột chuỗi trong DB của bạn là tên khác, hãy đổi chữ Description thành tên đó)
                        string sqlOrder = @"
    DECLARE @EmpID int = (SELECT TOP 1 EmployeeID FROM Employees);

    INSERT INTO Orders (CustomerID, OrderTime, DeliveryAddress, EmployeeID, Status) 
    VALUES (@CustomerID, @OrderTime, @DeliveryAddress, @EmpID, 1);
    SELECT SCOPE_IDENTITY();";

                        int orderId = 0;
                        using (var cmdOrder = new SqlCommand(sqlOrder, connection, transaction))
                        {
                            cmdOrder.Parameters.AddWithValue("@CustomerID", customerId);
                            cmdOrder.Parameters.AddWithValue("@OrderTime", DateTime.Now);
                            cmdOrder.Parameters.AddWithValue("@DeliveryAddress", receiverAddress);

                            orderId = Convert.ToInt32(await cmdOrder.ExecuteScalarAsync());
                        }

                        // BƯỚC B: TẠO CHI TIẾT ĐƠN HÀNG (Giữ nguyên)
                        string sqlDetail = @"INSERT INTO OrderDetails (OrderID, ProductID, Quantity, SalePrice) 
                                     VALUES (@OrderID, @ProductID, @Quantity, @SalePrice)";

                foreach (var item in cart)
                {
                    using (var cmdDetail = new SqlCommand(sqlDetail, connection, transaction))
                    {
                        cmdDetail.Parameters.AddWithValue("@OrderID", orderId);
                        cmdDetail.Parameters.AddWithValue("@ProductID", item.ProductID);
                        cmdDetail.Parameters.AddWithValue("@Quantity", item.Quantity);
                        cmdDetail.Parameters.AddWithValue("@SalePrice", item.Price);
                        await cmdDetail.ExecuteNonQueryAsync();
                    }
                }

                transaction.Commit();
                HttpContext.Session.Remove("ShoppingCart");

                TempData["SuccessMessage"] = "Chúc mừng! Đơn hàng của bạn đã được tiếp nhận.";
                return RedirectToAction("History", "Order");
            }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        // Đổi SuccessMessage thành ErrorMessage để bên giao diện dễ bắt màu đỏ
                        TempData["ErrorMessage"] = "Lỗi đặt hàng: " + ex.Message;

                        // Đang ở trang điền đơn thì nạp lại trang điền đơn chứ đừng đẩy họ về lại Giỏ hàng trống
                        return RedirectToAction("Checkout");
                    }
                }
             }
        }
    }
}