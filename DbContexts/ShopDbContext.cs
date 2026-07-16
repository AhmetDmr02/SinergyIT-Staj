using Microsoft.EntityFrameworkCore;
using SinergyIT_Staj.BankAPI.Transaction;
using SinergyIT_Staj.ShopAPI;

namespace SinergyIT_Staj.DbContexts
{
    public class ShopDbContext : DbContext
    {
        public ShopDbContext(DbContextOptions<ShopDbContext> options) : base(options) { }
        public DbSet<Product> Products { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>().HasKey(x => x.Id);

            modelBuilder.Entity<Product>().Property(x => x.Price).HasPrecision(18, 2);

            modelBuilder.Entity<Product>().Property(x => x.ProductName).IsRequired().HasMaxLength(150);

            modelBuilder.Entity<Product>().Property(x => x.Condition).HasConversion<string>();
        }
    }
}
