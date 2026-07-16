using Microsoft.EntityFrameworkCore;
using SinergyIT_Staj.DbContexts;
using SinergyIT_Staj.ShopAPI.Interfacecs;

namespace SinergyIT_Staj.ShopAPI
{
    public class ProductRepository : IProductRepository
    {
        private ShopDbContext _shopDbContext;

        public ProductRepository(ShopDbContext context)
        {
            _shopDbContext = context;
        }

        public async Task Add(Product product)
        {
            await _shopDbContext.Products.AddAsync(product);
        }

        public void Delete(Product product)
        {
            _shopDbContext.Products.Remove(product);
        }

        public async Task<IEnumerable<Product>> GetAll()
        {
            return await _shopDbContext.Products.ToListAsync();
        }

        public async Task<Product> GetById(int id)
        {
            return await _shopDbContext.Products.FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task SaveChanges()
        {
            await _shopDbContext.SaveChangesAsync();
        }

        public void Update(Product product)
        {
             _shopDbContext.Products.Update(product);
        }
    }
}