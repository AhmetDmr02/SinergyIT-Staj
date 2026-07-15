using Microsoft.EntityFrameworkCore;
using SinergyIT_Staj.BankAPI.Interfaces;
using SinergyIT_Staj.DbContexts;
using SinergyIT_Staj.Transaction;
using System.Threading.Tasks;

namespace SinergyIT_Staj.BankAPI.Database
{
    public class BankDBService : IBankDatabaseWrapper
    {
        private BankDbContext _dbContext;

        public BankDBService(BankDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task AddAsync(BankTransaction transaction)
        {
            await _dbContext.BankTransactions.AddAsync(transaction);
        }

        public void ClearChangeTracker()
        {
            _dbContext.ChangeTracker.Clear();
        }

        public async Task<BankTransaction> GetByIdempotencyKey(string idempotencyKey)
        {
            return await _dbContext.BankTransactions.AsNoTracking().FirstOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey);
        }

        public async Task SaveChangesAsync()
        {
            await _dbContext.SaveChangesAsync();
        }
    }
}
