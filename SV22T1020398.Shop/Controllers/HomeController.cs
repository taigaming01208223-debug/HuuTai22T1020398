using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SV22T1020398.Shop.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SV22T1020398.Shop.Controllers
{
    public class HomeController : Controller
    {
        // Nhớ đổi lại chuỗi kết nối DB cho đúng với máy của bạn nhé!
        private readonly string _connectionString = "Server=.;Database=LiteCommerceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new List<HomeProductViewModel>();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Câu lệnh SQL lấy ra 12 sản phẩm mới nhất để trưng bày ở trang chủ
                string sql = @"SELECT TOP 12 ProductID, ProductName, Photo, Price 
                               FROM Products 
                               ORDER BY ProductID DESC";

                using (var command = new SqlCommand(sql, connection))
                {
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            model.Add(new HomeProductViewModel
                            {
                                ProductID = Convert.ToInt32(reader["ProductID"]),
                                ProductName = reader["ProductName"]?.ToString() ?? "",
                                Photo = reader["Photo"]?.ToString() ?? "noproduct.png",
                                Price = Convert.ToDecimal(reader["Price"])
                            });
                        }
                    }
                }
            }

            return View(model); // Truyền danh sách sản phẩm sang giao diện
        }
    }
}