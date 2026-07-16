using System.ComponentModel.DataAnnotations;

namespace SinergyIT_Staj.ShopAPI
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockCount { get; set; }

        //This part will be mapped by AutoMapper I wanted to show that mapper can be used for string to enum conversion
        [EnumDataType(typeof(ProductCondition), ErrorMessage = "Invalid Product Condition use New or Used")]
        public string ProductCondition { get; set; }
    }
}
