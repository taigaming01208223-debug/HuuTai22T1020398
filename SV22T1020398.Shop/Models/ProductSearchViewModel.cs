namespace SV22T1020398.Shop.Models
{
    public class ProductSearchViewModel
    {
        // Từ khóa tìm kiếm tên hàng
        public string SearchValue { get; set; } = "";

        // Mã loại hàng để lọc
        public int CategoryID { get; set; } = 0;

        // Khoảng giá
        public decimal MinPrice { get; set; } = 0;
        public decimal MaxPrice { get; set; } = 0;

        // Danh sách sản phẩm sau khi lọc để hiển thị ra View
        public List<ProductItem> Products { get; set; } = new List<ProductItem>();

        // Danh sách loại hàng để đổ vào DropdownList
        public List<CategoryItem> Categories { get; set; } = new List<CategoryItem>();
    }

    // Class phụ để chứa thông tin gọn nhẹ của Sản phẩm
    public class ProductItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string Photo { get; set; } = "";
        public decimal Price { get; set; }
    }

    // Class phụ để chứa thông tin Loại hàng
    public class CategoryItem
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = "";
    }
}