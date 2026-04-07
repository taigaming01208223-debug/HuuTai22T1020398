using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SV22T1020398.Shop.Models;

namespace SV22T1020398.Shop.Controllers
{
    public class ProductController : Controller
    {
        private readonly string _connectionString = "Server=.;Database=LiteCommerceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public async Task<IActionResult> Index(string searchValue = "", int categoryId = 0, decimal minPrice = 0, decimal maxPrice = 0)
        {
            var model = new ProductSearchViewModel()
            {
                SearchValue = searchValue,
                CategoryID = categoryId,
                MinPrice = minPrice,
                MaxPrice = maxPrice
            };

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // 1. Lấy danh sách Loại hàng để đổ vào Dropdown
                string sqlCategories = "SELECT CategoryID, CategoryName FROM Categories";
                using (var cmdCat = new SqlCommand(sqlCategories, connection))
                {
                    using (var reader = await cmdCat.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            model.Categories.Add(new CategoryItem
                            {
                                CategoryID = Convert.ToInt32(reader["CategoryID"]),
                                CategoryName = reader["CategoryName"].ToString() ?? ""
                            });
                        }
                    }
                }

                // 2. Xây dựng câu lệnh SQL tìm kiếm động cho Sản phẩm
                string sqlProducts = @"SELECT ProductID, ProductName, Photo, Price 
                                       FROM Products 
                                       WHERE 1=1";

                if (!string.IsNullOrEmpty(searchValue))
                    sqlProducts += " AND ProductName LIKE @SearchValue";

                if (categoryId > 0)
                    sqlProducts += " AND CategoryID = @CategoryID";

                if (maxPrice > 0)
                    sqlProducts += " AND Price BETWEEN @MinPrice AND @MaxPrice";

                using (var cmdPro = new SqlCommand(sqlProducts, connection))
                {
                    // Nạp tham số tránh SQL Injection
                    if (!string.IsNullOrEmpty(searchValue))
                        cmdPro.Parameters.AddWithValue("@SearchValue", "%" + searchValue + "%");

                    if (categoryId > 0)
                        cmdPro.Parameters.AddWithValue("@CategoryID", categoryId);

                    if (maxPrice > 0)
                    {
                        cmdPro.Parameters.AddWithValue("@MinPrice", minPrice);
                        cmdPro.Parameters.AddWithValue("@MaxPrice", maxPrice);
                    }

                    using (var reader = await cmdPro.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            model.Products.Add(new ProductItem
                            {
                                ProductID = Convert.ToInt32(reader["ProductID"]),
                                ProductName = reader["ProductName"].ToString() ?? "",
                                Photo = reader["Photo"].ToString() ?? "noproduct.png",
                                Price = Convert.ToDecimal(reader["Price"])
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
                return RedirectToAction("Index");

            var model = new ProductDetailViewModel();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Câu lệnh SQL kết nối 3 bảng để lấy đầy đủ thông tin chi tiết
                string sql = @"SELECT p.ProductID, p.ProductName, p.ProductDescription, p.Photo, p.Price, p.Unit,
                              c.CategoryName, s.SupplierName
                       FROM Products p
                       LEFT JOIN Categories c ON p.CategoryID = c.CategoryID
                       LEFT JOIN Suppliers s ON p.SupplierID = s.SupplierID
                       WHERE p.ProductID = @ProductID";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ProductID", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            model.ProductID = Convert.ToInt32(reader["ProductID"]);
                            model.ProductName = reader["ProductName"]?.ToString() ?? "";
                            model.ProductDescription = reader["ProductDescription"]?.ToString() ?? "Đang cập nhật...";
                            model.Photo = reader["Photo"]?.ToString() ?? "noproduct.png";
                            model.Price = Convert.ToDecimal(reader["Price"]);
                            model.Unit = reader["Unit"]?.ToString() ?? "";
                            model.CategoryName = reader["CategoryName"]?.ToString() ?? "Khác";
                            model.SupplierName = reader["SupplierName"]?.ToString() ?? "Không rõ";
                        }
                        else
                        {
                            // Nếu không tìm thấy sản phẩm có ID này thì quay về trang danh sách
                            return RedirectToAction("Index");
                        }
                    }
                }
            }

            return View(model);
        }
    }
}