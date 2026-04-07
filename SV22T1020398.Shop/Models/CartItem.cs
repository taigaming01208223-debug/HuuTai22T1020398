namespace SV22T1020398.Shop.Models
{
    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string Photo { get; set; } = "noproduct.png";
        public decimal Price { get; set; }
        public int Quantity { get; set; }

        // Thành tiền = Số lượng * Đơn giá
        public decimal TotalPrice => Quantity * Price;
    }
}