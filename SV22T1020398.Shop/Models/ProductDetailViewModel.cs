namespace SV22T1020398.Shop.Models
{
    public class ProductDetailViewModel
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string ProductDescription { get; set; } = "";
        public string Photo { get; set; } = "noproduct.png";
        public decimal Price { get; set; }
        public string Unit { get; set; } = ""; // Đơn vị tính (Cái, Thùng,...)

        // Tên loại hàng và Tên nhà cung cấp để hiển thị thêm cho đẹp
        public string CategoryName { get; set; } = "";
        public string SupplierName { get; set; } = "";
    }
}