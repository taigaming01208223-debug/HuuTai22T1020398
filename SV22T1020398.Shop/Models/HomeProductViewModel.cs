using System.Collections.Generic;

namespace SV22T1020398.Shop.Models
{
    public class HomeProductViewModel
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string Photo { get; set; } = "noproduct.png";
        public decimal Price { get; set; }
    }
}