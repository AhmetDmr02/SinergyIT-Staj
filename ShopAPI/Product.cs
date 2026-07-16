namespace SinergyIT_Staj.ShopAPI
{
    public class Product
    {
        public int Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockCount { get; set; }
        public ProductCondition Condition { get; set; }
    }

    public enum ProductCondition
    {
        New,
        Used
    }
}
