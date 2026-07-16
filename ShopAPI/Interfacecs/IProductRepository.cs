namespace SinergyIT_Staj.ShopAPI.Interfacecs
{
    public interface IProductRepository
    {
        Task Add(Product product);
        void Update(Product product);
        void Delete(Product product);
        Task SaveChanges();
        Task<Product> GetById(int id);
        Task<IEnumerable<Product>> GetAll();
    }
}
