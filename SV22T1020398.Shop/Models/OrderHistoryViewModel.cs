using System;

namespace SV22T1020398.Shop.Models
{
    public class OrderHistoryViewModel
    {
        public int OrderID { get; set; }
        public DateTime OrderTime { get; set; }
        public int Status { get; set; } // Mã trạng thái (1, 2, 3, 4...)
        public decimal TotalAmount { get; set; } // Tổng tiền của đơn hàng

        // Hàm phụ trợ để hiển thị chữ tiếng Việt tương ứng với mã trạng thái
        public string StatusName
        {
            get
            {
                return Status switch
                {
                    1 => "Vừa đặt (Chờ duyệt)",
                    2 => "Đã duyệt",
                    3 => "Đang giao hàng",
                    4 => "Đã hoàn thành",
                    -1 => "Đã hủy",
                    _ => "Không xác định"
                };
            }
        }

        // Hàm phụ trợ để đổ màu sắc cho Badge trạng thái
        public string StatusBadgeClass
        {
            get
            {
                return Status switch
                {
                    1 => "bg-warning text-dark",
                    2 => "bg-primary",
                    3 => "bg-info text-dark",
                    4 => "bg-success",
                    -1 => "bg-danger",
                    _ => "bg-secondary"
                };
            }
        }
    }
}