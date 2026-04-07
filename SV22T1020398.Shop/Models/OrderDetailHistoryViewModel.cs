using System;
using System.Collections.Generic;

namespace SV22T1020398.Shop.Models
{
    // Class chứa thông tin chung của Đơn hàng
    public class OrderDetailHistoryViewModel
    {
        public int OrderID { get; set; }
        public DateTime OrderTime { get; set; }
        public int Status { get; set; }

        public string CustomerName { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Address { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public string ShipperName { get; set; } = "";
        // Danh sách các sản phẩm nằm trong đơn hàng này
        public List<OrderItemViewModel> Items { get; set; } = new List<OrderItemViewModel>();
    }

    // Class chứa thông tin của từng sản phẩm trong đơn hàng
    public class OrderItemViewModel
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string Photo { get; set; } = "noproduct.png";
        public int Quantity { get; set; }
        public decimal SalePrice { get; set; }
        public decimal TotalPrice => Quantity * SalePrice;
    }
}