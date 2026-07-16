using Microsoft.EntityFrameworkCore;
using SinergyIT_Staj.BankAPI.Transaction;

namespace SinergyIT_Staj.DbContexts
{
    public class BankDbContext : DbContext
    {
        public BankDbContext(DbContextOptions<BankDbContext> options) : base(options) { }
        public DbSet<BankTransaction> BankTransactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // IdempotencyKey has to be unique so even if I screw up the BankService logic I won't get duplicate or overwritten transactions
            modelBuilder.Entity<BankTransaction>().HasIndex(x => x.IdempotencyKey).IsUnique();

            modelBuilder.Entity<BankTransaction>().Property(x => x.Amount).HasPrecision(18, 2);
        }
    }
}
